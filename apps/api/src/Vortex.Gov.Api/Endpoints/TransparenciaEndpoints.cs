using System.Text;
using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;
using Vortex.Gov.SharedKernel.Validation;

namespace Vortex.Gov.Api.Endpoints;

/// <summary>
/// Endpoints públicos de Transparência Ativa (Lei 12.527/2011, LC 131/2009 e Decreto 7.185/2010).
/// Acesso livre e gratuito sem autenticação (TR 4.10.1 e 4.10.8), com mascaramento LGPD de CPFs (TR 4.3.3.4).
/// </summary>
public static class TransparenciaEndpoints
{
    public static IEndpointRouteBuilder MapTransparenciaEndpoints(this IEndpointRouteBuilder app)
    {
        var pub = app.MapGroup("/api/transparencia")
            .WithTags("Portal da Transparência (Público)")
            .AllowAnonymous();

        pub.MapGet("/resumo", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);

            var dotacoes = await db.DotacoesOrcamentarias.AsNoTracking()
                .Where(d => d.Exercicio == exercicio)
                .ToListAsync(ct);

            var empenhos = await db.Empenhos.AsNoTracking()
                .Where(e => e.Exercicio == exercicio)
                .ToListAsync(ct);

            var receitas = await db.PrevisoesReceita.AsNoTracking()
                .Where(r => r.Exercicio == exercicio)
                .ToListAsync(ct);

            return Results.Ok(new
            {
                entidade = entidade?.NomeFantasia ?? "Prefeitura do Município Exemplo/CE",
                cnpj = entidade?.Cnpj ?? "00000001000136",
                municipio = entidade?.Municipio ?? "Município Exemplo",
                uf = entidade?.Uf ?? "CE",
                exercicio,
                atualizadoEm = DateTimeOffset.UtcNow,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                orcamentoAutorizado = dotacoes.Sum(d => d.ValorInicial + d.ValorSuplementado - d.ValorAnulado),
                totalEmpenhado = empenhos.Sum(e => e.ValorOriginal - e.ValorAnulado),
                totalLiquidado = empenhos.Sum(e => e.ValorLiquidado),
                totalPago = empenhos.Sum(e => e.ValorPago),
                receitaPrevista = receitas.Sum(r => r.ValorPrevisto),
                receitaArrecadada = receitas.Sum(r => r.ValorArrecadado),
                qtdLicitacoes = await db.ProcessosLicitatorios.CountAsync(p => p.Exercicio == exercicio, ct),
                qtdContratos = await db.Contratos.CountAsync(c => c.Exercicio == exercicio, ct)
            });
        });

        pub.MapGet("/despesas", async (GovDbContext db, int exercicio = 2026, string? busca = null, CancellationToken ct = default) =>
        {
            var query = db.Empenhos
                .AsNoTracking()
                .Where(e => e.Exercicio == exercicio)
                .Include(e => e.Credor)
                .Include(e => e.Dotacao).ThenInclude(d => d!.UnidadeOrcamentaria)
                .Include(e => e.Dotacao).ThenInclude(d => d!.ClassificacaoFuncional)
                .Include(e => e.Dotacao).ThenInclude(d => d!.NaturezaDespesa)
                .Include(e => e.Dotacao).ThenInclude(d => d!.FonteRecurso)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                query = query.Where(e =>
                    EF.Functions.ILike(e.Historico, $"%{busca}%") ||
                    EF.Functions.ILike(e.Credor!.RazaoSocial, $"%{busca}%") ||
                    (e.NumeroProcessoLicitatorio != null && EF.Functions.ILike(e.NumeroProcessoLicitatorio, $"%{busca}%")));
            }

            var raw = await query.OrderByDescending(e => e.DataEmpenho).ThenByDescending(e => e.Numero).ToListAsync(ct);

            var list = raw.Select(e => new
            {
                e.Id,
                numeroEmpenho = e.NumeroFormatado,
                e.DataEmpenho,
                tipo = e.Tipo.ToString(),
                status = e.Status.ToString(),
                credor = e.Credor!.RazaoSocial,
                // Conformidade LGPD (TR 4.3.3.4): mascara CPF de pessoa física; CNPJ permanece público
                documentoCredor = e.Credor.TipoPessoa == TipoPessoa.Fisica
                    ? DocumentoValidator.MascararCpfLgpd(e.Credor.Documento)
                    : e.Credor.Documento,
                unidadeOrcamentaria = e.Dotacao!.UnidadeOrcamentaria!.Codigo + " - " + e.Dotacao.UnidadeOrcamentaria.Nome,
                funcaoSubfuncao = e.Dotacao.ClassificacaoFuncional!.FuncaoCodigo + "." + e.Dotacao.ClassificacaoFuncional.SubfuncaoCodigo,
                naturezaDespesa = e.Dotacao.NaturezaDespesa!.Codigo + " - " + e.Dotacao.NaturezaDespesa.Descricao,
                fonteRecurso = e.Dotacao.FonteRecurso!.Codigo + " - " + e.Dotacao.FonteRecurso.Descricao,
                processoLicitatorio = e.NumeroProcessoLicitatorio ?? "Dispensa / Direta",
                modalidade = e.ModalidadeLicitacao ?? "Não aplicável",
                valorEmpenhado = e.ValorLiquido,
                e.ValorLiquidado,
                e.ValorPago,
                e.Historico
            }).ToList();

            return Results.Ok(list);
        });

        pub.MapGet("/receitas", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.PrevisoesReceita
                .AsNoTracking()
                .Where(r => r.Exercicio == exercicio)
                .Include(r => r.NaturezaReceita)
                .Include(r => r.FonteRecurso)
                .OrderBy(r => r.NaturezaReceita!.Codigo)
                .Select(r => new
                {
                    r.Id,
                    r.Exercicio,
                    codigoNatureza = r.NaturezaReceita!.Codigo,
                    descricaoNatureza = r.NaturezaReceita.Descricao,
                    fonteRecurso = r.FonteRecurso!.Codigo + " - " + r.FonteRecurso.Descricao,
                    r.ValorPrevisto,
                    r.ValorArrecadado,
                    percentualRealizado = r.ValorPrevisto > 0 ? Math.Round(r.ValorArrecadado / r.ValorPrevisto * 100m, 2) : 0m
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        pub.MapGet("/licitacoes", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.ProcessosLicitatorios
                .AsNoTracking()
                .Where(p => p.Exercicio == exercicio)
                .Include(p => p.VencedorCredor)
                .OrderByDescending(p => p.DataAbertura)
                .Select(p => new
                {
                    p.Id,
                    p.NumeroProcesso,
                    modalidade = p.Modalidade.ToString(),
                    status = p.Status.ToString(),
                    p.DataAbertura,
                    p.DataHomologacao,
                    p.Objeto,
                    p.ValorEstimadoTotal,
                    p.ValorHomologadoTotal,
                    vencedor = p.VencedorCredor != null ? p.VencedorCredor.RazaoSocial : "Em andamento"
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        pub.MapGet("/contratos", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.Contratos
                .AsNoTracking()
                .Where(c => c.Exercicio == exercicio)
                .Include(c => c.Processo)
                .Include(c => c.Credor)
                .OrderByDescending(c => c.DataAssinatura)
                .Select(c => new
                {
                    c.Id,
                    c.NumeroContrato,
                    processo = c.Processo!.NumeroProcesso,
                    credor = c.Credor!.RazaoSocial,
                    documentoCredor = c.Credor.Documento,
                    c.Objeto,
                    c.DataAssinatura,
                    c.VigenciaInicio,
                    c.VigenciaFim,
                    c.FiscalNome,
                    status = c.Status.ToString(),
                    valorAtualizado = c.ValorOriginal + c.ValorAditivos,
                    c.ValorEmpenhado
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        // Dados Abertos em CSV ou JSON (TR 4.3.3.2)
        pub.MapGet("/dados-abertos/{dataset}", async (
            string dataset,
            GovDbContext db,
            string formato = "csv",
            int exercicio = 2026,
            CancellationToken ct = default) =>
        {
            var ds = dataset.Trim().ToLowerInvariant();
            var fmt = formato.Trim().ToLowerInvariant();

            if (ds == "despesas")
            {
                var raw = await db.Empenhos.AsNoTracking()
                    .Where(e => e.Exercicio == exercicio)
                    .Include(e => e.Credor)
                    .Include(e => e.Dotacao).ThenInclude(d => d!.NaturezaDespesa)
                    .OrderByDescending(e => e.Numero)
                    .ToListAsync(ct);

                var rows = raw.Select(e => new
                {
                    Empenho = e.NumeroFormatado,
                    Data = e.DataEmpenho.ToString("yyyy-MM-dd"),
                    Credor = e.Credor!.RazaoSocial,
                    Documento = e.Credor.TipoPessoa == TipoPessoa.Fisica
                        ? DocumentoValidator.MascararCpfLgpd(e.Credor.Documento)
                        : e.Credor.Documento,
                    Natureza = e.Dotacao!.NaturezaDespesa!.Codigo,
                    Empenhado = e.ValorLiquido,
                    Liquidado = e.ValorLiquidado,
                    Pago = e.ValorPago,
                    Historico = e.Historico
                }).ToList();

                if (fmt == "json")
                    return Results.Json(rows);

                var sb = new StringBuilder();
                sb.AppendLine("Empenho;Data;Credor;Documento;Natureza;Empenhado;Liquidado;Pago;Historico");
                foreach (var r in rows)
                    sb.AppendLine($"{r.Empenho};{r.Data};\"{r.Credor}\";{r.Documento};{r.Natureza};{r.Empenhado};{r.Liquidado};{r.Pago};\"{r.Historico.Replace("\"", "'")}\"");

                return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"transparencia-despesas-{exercicio}.csv");
            }

            if (ds == "receitas")
            {
                var rows = await db.PrevisoesReceita.AsNoTracking()
                    .Where(r => r.Exercicio == exercicio)
                    .Include(r => r.NaturezaReceita)
                    .Include(r => r.FonteRecurso)
                    .Select(r => new
                    {
                        Codigo = r.NaturezaReceita!.Codigo,
                        Descricao = r.NaturezaReceita.Descricao,
                        Fonte = r.FonteRecurso!.Codigo,
                        Previsto = r.ValorPrevisto,
                        Arrecadado = r.ValorArrecadado
                    }).ToListAsync(ct);

                if (fmt == "json") return Results.Json(rows);

                var sb = new StringBuilder();
                sb.AppendLine("Codigo;Descricao;Fonte;Previsto;Arrecadado");
                foreach (var r in rows)
                    sb.AppendLine($"{r.Codigo};\"{r.Descricao}\";{r.Fonte};{r.Previsto};{r.Arrecadado}");

                return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"transparencia-receitas-{exercicio}.csv");
            }

            return Results.BadRequest(new { error = "Dataset suportado: despesas ou receitas." });
        });

        return app;
    }
}
