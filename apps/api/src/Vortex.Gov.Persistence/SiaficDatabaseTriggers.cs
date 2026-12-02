using Microsoft.EntityFrameworkCore;

namespace Vortex.Gov.Persistence;

/// <summary>
/// Garante no nível do banco de dados (PostgreSQL) a imutabilidade de lançamentos contábeis
/// exigida pelo SIAFIC (Decreto 10.540/2020, art. 4º §1º e art. 14 §2º - TR 4.3.2.11 e 4.3.4.12).
/// </summary>
public static class SiaficDatabaseTriggers
{
    public static async Task EnsureSiaficTriggersAsync(GovDbContext db, CancellationToken ct = default)
    {
        const string sql = """
            CREATE OR REPLACE FUNCTION fn_siafic_bloquear_alteracao()
            RETURNS trigger AS $$
            BEGIN
                RAISE EXCEPTION 'SIAFIC (Decreto 10.540/2020): lançamentos contábeis são imutáveis. Utilize a rotina de estorno.';
            END;
            $$ LANGUAGE plpgsql;

            DROP TRIGGER IF EXISTS trg_siafic_lancamento_imutavel ON cont_lancamentos;
            CREATE TRIGGER trg_siafic_lancamento_imutavel
            BEFORE UPDATE OR DELETE ON cont_lancamentos
            FOR EACH ROW EXECUTE FUNCTION fn_siafic_bloquear_alteracao();

            DROP TRIGGER IF EXISTS trg_siafic_partida_imutavel ON cont_partidas;
            CREATE TRIGGER trg_siafic_partida_imutavel
            BEFORE UPDATE OR DELETE ON cont_partidas
            FOR EACH ROW EXECUTE FUNCTION fn_siafic_bloquear_alteracao();
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
