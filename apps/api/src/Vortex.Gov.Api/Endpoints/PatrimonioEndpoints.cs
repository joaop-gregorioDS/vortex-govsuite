using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Patrimonio.Domain;
using Vortex.Gov.Patrimonio.Services;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;

namespace Vortex.Gov.Api.Endpoints;

public static class PatrimonioEndpoints
{
    public sealed record TombarBemRequest(
        string NumeroTombamento,
        string Descricao,
        TipoBemPatrimonial Tipo,
        string GrupoClasse,
        string SetorLocalizacao,
        string ResponsavelNome,
        DateOnly DataAquisicao,
        decimal ValorAquisicao,
        decimal ValorResidual,
        int VidaUtilMeses,
        bool SofreDepreciacao,
        string? NumeroNotaFiscal);

    public sealed record TransferirBemRequest(string NovoSetor, string NovoResponsavel, DateOnly DataTransferencia, string Motivo);
    public sealed record BaixarBemRequest(DateOnly DataBaixa, string Motivo);
    public sealed record ExecutarDepreciacaoRequest(DateOnly DataCompetencia);

    public static IEndpointRouteBuilder MapPatrimonioEndpoints(this IEndpointRouteBuilder app)
    {
        var pat = app.MapGroup("/api/patrimonio")
            .WithTags("Patrimônio")
            .RequireAuthorization();

        pat.MapGet("/bens", async (GovDbContext db, CancellationToken ct) =>
        {
            var list = await db.BensPatrimoniais
                .AsNoTracking()
                .OrderBy(b => b.NumeroTombamento)
                .Select(b => new
                {
                    b.Id,
                    b.NumeroTombamento,
                    b.Descricao,
                    Tipo = b.Tipo.ToString(),
                    b.GrupoClasse,
                    b.SetorLocalizacao,
                    b.ResponsavelNome,
                    b.EstadoConservacao,
                    Status = b.Status.ToString(),
                    b.DataAquisicao,
                    b.ValorAquisicao,
                    b.ValorResidual,
                    b.VidaUtilMeses,
                    b.SofreDepreciacao,
                    b.DepreciacaoAcumulada,
                    b.ImpairmentAcumulado,
                    ValorLiquidoContabil = b.ValorAquisicao - b.DepreciacaoAcumulada - b.ImpairmentAcumulado,
                    b.UltimaDepreciacaoEm,
                    b.NumeroNotaFiscal
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        pat.MapPost("/bens", async (
            TombarBemRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.ValorAquisicao <= 0) return Results.BadRequest(new { error = "Valor de aquisição deve ser positivo." });
            if (await db.BensPatrimoniais.AnyAsync(b => b.NumeroTombamento == req.NumeroTombamento.Trim(), ct))
                return Results.Conflict(new { error = "Número de tombamento já cadastrado." });

            // Integração contábil automática (TR 4.8.45): D Bens Móveis / C Fornecedores
            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataAquisicao,
                "PAT_INCORPORACAO",
                $"Tombamento patrimonial {req.NumeroTombamento}: {req.Descricao}",
                req.NumeroNotaFiscal ?? req.NumeroTombamento,
                [
                    ("1.2.3.1.1.01.00", NaturezaPartida.Debito, req.ValorAquisicao),
                    ("2.1.3.1.1.01.00", NaturezaPartida.Credito, req.ValorAquisicao)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            var bem = new BemPatrimonial
            {
                NumeroTombamento = req.NumeroTombamento.Trim(),
                Descricao = req.Descricao.Trim(),
                Tipo = req.Tipo,
                GrupoClasse = req.GrupoClasse.Trim(),
                SetorLocalizacao = req.SetorLocalizacao.Trim(),
                ResponsavelNome = req.ResponsavelNome.Trim(),
                DataAquisicao = req.DataAquisicao,
                ValorAquisicao = req.ValorAquisicao,
                ValorResidual = req.ValorResidual,
                VidaUtilMeses = req.VidaUtilMeses,
                SofreDepreciacao = req.SofreDepreciacao,
                NumeroNotaFiscal = req.NumeroNotaFiscal?.Trim()
            };
            bem.Historico.Add(new MovimentacaoPatrimonial
            {
                Tipo = "TOMBAMENTO",
                DataMovimentacao = req.DataAquisicao,
                Destino = $"{bem.SetorLocalizacao} ({bem.ResponsavelNome})",
                Valor = bem.ValorAquisicao,
                Descricao = $"Incorporação patrimonial — NF {bem.NumeroNotaFiscal ?? "S/N"}"
            });

            db.BensPatrimoniais.Add(bem);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/patrimonio/bens/{bem.Id}", new
            {
                bem.Id,
                bem.NumeroTombamento,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Patrimonio));

        pat.MapPost("/bens/{id:guid}/transferir", async (
            Guid id,
            TransferirBemRequest req,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var bem = await db.BensPatrimoniais.FirstOrDefaultAsync(b => b.Id == id, ct);
            if (bem is null) return Results.NotFound();

            var origem = $"{bem.SetorLocalizacao} ({bem.ResponsavelNome})";
            bem.SetorLocalizacao = req.NovoSetor.Trim();
            bem.ResponsavelNome = req.NovoResponsavel.Trim();

            db.MovimentacoesPatrimoniais.Add(new MovimentacaoPatrimonial
            {
                BemPatrimonialId = bem.Id,
                Tipo = "TRANSFERENCIA",
                DataMovimentacao = req.DataTransferencia,
                Origem = origem,
                Destino = $"{bem.SetorLocalizacao} ({bem.ResponsavelNome})",
                Valor = bem.ValorLiquidoContabil,
                Descricao = req.Motivo.Trim()
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "Bem transferido e histórico registrado." });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Patrimonio));

        pat.MapPost("/bens/{id:guid}/baixar", async (
            Guid id,
            BaixarBemRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var bem = await db.BensPatrimoniais.FirstOrDefaultAsync(b => b.Id == id, ct);
            if (bem is null) return Results.NotFound();
            if (bem.Status == StatusBemPatrimonial.Baixado)
                return Results.BadRequest(new { error = "Bem já se encontra baixado." });

            var valorBaixa = bem.ValorLiquidoContabil;
            if (valorBaixa > 0)
            {
                var (_, erro) = await motor.RegistrarLancamentoAsync(
                    req.DataBaixa,
                    "PAT_BAIXA",
                    $"Baixa patrimonial {bem.NumeroTombamento} ({bem.Descricao}): {req.Motivo}",
                    bem.NumeroTombamento,
                    [
                        ("3.3.3.1.1.01.00", NaturezaPartida.Debito, valorBaixa),
                        ("1.2.3.1.1.01.00", NaturezaPartida.Credito, valorBaixa)
                    ],
                    ct: ct);
                if (erro is not null) return Results.BadRequest(new { error = erro });
            }

            bem.Status = StatusBemPatrimonial.Baixado;
            db.MovimentacoesPatrimoniais.Add(new MovimentacaoPatrimonial
            {
                BemPatrimonialId = bem.Id,
                Tipo = "BAIXA",
                DataMovimentacao = req.DataBaixa,
                Origem = bem.SetorLocalizacao,
                Valor = valorBaixa,
                Descricao = req.Motivo.Trim()
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = $"Bem {bem.NumeroTombamento} baixado e contabilizado." });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Patrimonio));

        // Depreciação Mensal Automática + Contabilização SIAFIC (TR 4.8.29 e 4.8.45)
        pat.MapPost("/depreciacao/executar", async (
            ExecutarDepreciacaoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var bens = await db.BensPatrimoniais
                .Where(b => b.SofreDepreciacao && b.Status != StatusBemPatrimonial.Baixado)
                .ToListAsync(ct);

            decimal totalDepreciado = 0m;
            int qtdProcessados = 0;

            foreach (var bem in bens)
            {
                if (bem.UltimaDepreciacaoEm.HasValue &&
                    bem.UltimaDepreciacaoEm.Value.Year == req.DataCompetencia.Year &&
                    bem.UltimaDepreciacaoEm.Value.Month == req.DataCompetencia.Month)
                    continue;

                var quota = PatrimonioRulesService.CalcularQuotaDepreciacaoMensal(bem);
                if (quota <= 0) continue;

                bem.DepreciacaoAcumulada += quota;
                bem.UltimaDepreciacaoEm = req.DataCompetencia;
                totalDepreciado += quota;
                qtdProcessados++;

                db.MovimentacoesPatrimoniais.Add(new MovimentacaoPatrimonial
                {
                    BemPatrimonialId = bem.Id,
                    Tipo = "DEPRECIACAO",
                    DataMovimentacao = req.DataCompetencia,
                    Valor = quota,
                    Descricao = $"Depreciação mensal competência {req.DataCompetencia:MM/yyyy}"
                });
            }

            if (totalDepreciado <= 0)
                return Results.Ok(new { qtdProcessados = 0, totalDepreciado = 0m, message = "Nenhum bem elegível para depreciação nesta competência." });

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataCompetencia,
                "PAT_DEPRECIACAO",
                $"Depreciação mensal automática ({qtdProcessados} bens) — competência {req.DataCompetencia:MM/yyyy}",
                $"DEP-{req.DataCompetencia:yyyyMM}",
                [
                    ("3.3.3.1.1.01.00", NaturezaPartida.Debito, totalDepreciado),
                    ("1.2.3.8.1.01.00", NaturezaPartida.Credito, totalDepreciado)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                qtdProcessados,
                totalDepreciado,
                numeroControleContabil = lanc!.NumeroControle,
                message = $"Depreciação mensal executada para {qtdProcessados} bens (R$ {totalDepreciado:N2}) e contabilizada automaticamente."
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Patrimonio, GovRoles.Contador));

        pat.MapGet("/bens/{id:guid}/termo-responsabilidade", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
            var bem = await db.BensPatrimoniais.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
            if (bem is null) return Results.NotFound();

            return Results.Ok(new
            {
                titulo = "TERMO DE GUARDA E RESPONSABILIDADE PATRIMONIAL",
                entidade = entidade?.RazaoSocial ?? "PREFEITURA MUNICIPAL DE PACAJUS",
                cnpj = entidade?.Cnpj ?? "07384407000109",
                emitidoEm = DateTimeOffset.UtcNow,
                tombamento = bem.NumeroTombamento,
                descricao = bem.Descricao,
                grupoClasse = bem.GrupoClasse,
                setorLocalizacao = bem.SetorLocalizacao,
                responsavel = bem.ResponsavelNome,
                estadoConservacao = bem.EstadoConservacao,
                valorAquisicao = bem.ValorAquisicao,
                valorLiquidoContabil = bem.ValorLiquidoContabil,
                textoCompromisso = $"Declaro, para os devidos fins, que recebi sob minha guarda e responsabilidade o bem patrimonial acima identificado, comprometendo-me a zelar por sua conservação e comunicar qualquer alteração ou sinistro ao Setor de Patrimônio.",
                rodapeSiafic = SistemaInfo.RodapeSiafic
            });
        });

        return app;
    }
}
