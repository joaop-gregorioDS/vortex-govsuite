using Microsoft.AspNetCore.Identity;

namespace Vortex.Gov.Identity.Domain;

/// <summary>
/// Usuário do SIAFIC (Decreto 10.540/2020, art. 11 §1º - TR 4.3.4.6):
/// acesso somente por usuário previamente cadastrado com CPF intransferível.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public required string Cpf { get; set; }
    public required string NomeCompleto { get; set; }
    public string? Cargo { get; set; }
    public string? Matricula { get; set; }
    public string? Secretaria { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAt { get; set; }
}

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public string? Descricao { get; set; }
}

/// <summary>
/// Controle de concessão e revogação de acessos/senhas (SIAFIC art. 11 §4º e §5º - TR 4.3.4.7 / 4.3.4.8).
/// </summary>
public sealed class AccessHistory
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TargetUserId { get; set; }
    public required string TargetUserCpf { get; set; }
    public required string Action { get; set; } // GRANTED, REVOKED, ROLE_ASSIGNED, ROLE_REMOVED, PASSWORD_RESET
    public string? Details { get; set; }
    public required string PerformedByCpf { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Perfis com segregação de funções (SIAFIC art. 11 caput - TR 4.3.4.5).
/// </summary>
public static class GovRoles
{
    public const string Admin = "Admin";
    public const string Contador = "Contador";
    public const string OrdenadorDespesa = "OrdenadorDespesa";
    public const string Pregoeiro = "Pregoeiro";
    public const string Almoxarife = "Almoxarife";
    public const string Patrimonio = "Patrimonio";
    public const string ControleInterno = "ControleInterno";

    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        [Admin] = "Administrador do sistema e gestão de acessos",
        [Contador] = "Escrituração contábil, empenho, liquidação e relatórios fiscais",
        [OrdenadorDespesa] = "Autorização de despesas, pagamentos e assinatura de contratos",
        [Pregoeiro] = "Condução de processos licitatórios, atas de RP e contratos",
        [Almoxarife] = "Gestão de estoque, entradas, requisições e inventário de materiais",
        [Patrimonio] = "Tombamento, movimentação, depreciação e inventário patrimonial",
        [ControleInterno] = "Auditoria, consulta de logs SIAFIC e fiscalização (somente leitura)"
    };
}
