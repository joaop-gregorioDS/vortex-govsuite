using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;
using Vortex.Gov.SharedKernel.Validation;

namespace Vortex.Gov.Api.Endpoints;

public static class PrestacaoContasEndpoints
{
    public sealed record ImportarFolhaCsvRequest(string ConteudoCsv, string Competencia);

    public static IEndpointRouteBuilder MapPrestacaoContasEndpoints(this IEndpointRouteBuilder app)
    {
        var pc = app.MapGroup("/api/prestacao-contas")
            .WithTags("Prestação de Contas (TCE/CE, SICONFI, MSC XBRL)")
            .RequireAuthorization();

        // RREO + Limites Constitucionais Saúde (15%) e Educação (25%) — TR 4.4.2, 4.4.37.1-2, 4.4.40-41
        pc.MapGet("/rreo", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var dotacoes = await db.DotacoesOrcamentarias.AsNoTracking()
                .Where(d => d.Exercicio == exercicio)
                .Include(d => d.FonteRecurso)
                .ToListAsync(ct);

            var empenhos = await db.Empenhos.AsNoTracking()
                .Where(e => e.Exercicio == exercicio)
                .Include(e => e.Dotacao).ThenInclude(d => d!.FonteRecurso)
                .ToListAsync(ct);

            var receitas = await db.PrevisoesReceita.AsNoTracking()
                .Where(r => r.Exercicio == exercicio)
                .Include(r => r.NaturezaReceita)
                .ToListAsync(ct);

            var recPrevista = receitas.Sum(r => r.ValorPrevisto);
            var recArrecadada = receitas.Sum(r => r.ValorArrecadado);
            var baseImpostos = recArrecadada > 0 ? recArrecadada : 1m;

            var despAutorizada = dotacoes.Sum(d => d.ValorInicial + d.ValorSuplementado - d.ValorAnulado);
            var despEmpenhada = empenhos.Sum(e => e.ValorOriginal - e.ValorAnulado);
            var despLiquidada = empenhos.Sum(e => e.ValorLiquidado);
            var despPaga = empenhos.Sum(e => e.ValorPago);

            var gastoEducacao = empenhos
                .Where(e => e.Dotacao!.FonteRecurso!.VinculadoEducacao)
                .Sum(e => e.ValorLiquidado);
            var gastoSaude = empenhos
                .Where(e => e.Dotacao!.FonteRecurso!.VinculadoSaude)
                .Sum(e => e.ValorLiquidado);

            var dotacaoEducacao = dotacoes.Where(d => d.FonteRecurso!.VinculadoEducacao).Sum(d => d.ValorAtualizado);
            var dotacaoSaude = dotacoes.Where(d => d.FonteRecurso!.VinculadoSaude).Sum(d => d.ValorAtualizado);

            return Results.Ok(new
            {
                exercicio,
                geradoEm = DateTimeOffset.UtcNow,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                balancoOrcamentario = new
                {
                    receitaPrevista = recPrevista,
                    receitaArrecadada = recArrecadada,
                    despesaAutorizada = despAutorizada,
                    despesaEmpenhada = despEmpenhada,
                    despesaLiquidada = despLiquidada,
                    despesaPaga = despPaga,
                    resultadoOrcamentario = recArrecadada - despEmpenhada
                },
                limitesConstitucionais = new
                {
                    baseReceitaImpostos = recArrecadada,
                    educacao = new
                    {
                        minimoLegalPercentual = 25.0m,
                        dotacaoPrevista = dotacaoEducacao,
                        aplicadoLiquidado = gastoEducacao,
                        percentualAplicado = Math.Round(gastoEducacao / baseImpostos * 100m, 2)
                    },
                    saude = new
                    {
                        minimoLegalPercentual = 15.0m,
                        dotacaoPrevista = dotacaoSaude,
                        aplicadoLiquidado = gastoSaude,
                        percentualAplicado = Math.Round(gastoSaude / baseImpostos * 100m, 2)
                    }
                }
            });
        });

        // RGF (LRF arts. 54 e 55) — TR 4.4.3 e 4.4.30
        pc.MapGet("/rgf", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var rcl = await db.PrevisoesReceita.AsNoTracking()
                .Where(r => r.Exercicio == exercicio)
                .SumAsync(r => r.ValorArrecadado, ct);

            var despPessoal = await db.Empenhos.AsNoTracking()
                .Where(e => e.Exercicio == exercicio && e.Dotacao!.NaturezaDespesa!.Codigo.StartsWith("3.1."))
                .SumAsync(e => e.ValorLiquidado, ct);

            var caixaDisponivel = await db.ContasBancarias.AsNoTracking()
                .Where(c => c.IsActive)
                .SumAsync(c => c.SaldoAtual, ct);

            var restosAPagar = await db.RestosAPagar.AsNoTracking()
                .Where(r => !r.Cancelado)
                .SumAsync(r => r.ValorInscrito - r.ValorPago, ct);

            var percPessoal = rcl > 0 ? Math.Round(despPessoal / rcl * 100m, 2) : 0m;

            return Results.Ok(new
            {
                exercicio,
                geradoEm = DateTimeOffset.UtcNow,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                receitaCorrenteLiquida = rcl,
                despesaTotalPessoal = despPessoal,
                percentualPessoalRcl = percPessoal,
                limiteAlertaPercentual = 48.6m,
                limitePrudencialPercentual = 51.3m,
                limiteMaximoExecutivoPercentual = 54.0m,
                situacaoPessoal = percPessoal <= 48.6m ? "REGULAR" : percPessoal <= 51.3m ? "ALERTA" : "PRUDENCIAL/EXCEDIDO",
                disponibilidadeCaixaBruta = caixaDisponivel,
                obrigacoesRestosAPagar = restosAPagar,
                disponibilidadeCaixaLiquida = caixaDisponivel - restosAPagar
            });
        });

        // Relatório de Críticas Pré-Remessa (TCE/CE SIM e SICONFI) — TR 4.4.61 e 4.4.73
        pc.MapGet("/criticas", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var criticas = new List<object>();

            // 1. Partidas dobradas no exercício
            var partidas = await db.PartidasContabeis.AsNoTracking()
                .Where(p => p.LancamentoContabil!.Exercicio == exercicio)
                .Include(p => p.ContaContabil)
                .ToListAsync(ct);

            var totalD = partidas.Where(p => p.Natureza == NaturezaPartida.Debito).Sum(p => p.Valor);
            var totalC = partidas.Where(p => p.Natureza == NaturezaPartida.Credito).Sum(p => p.Valor);
            criticas.Add(new
            {
                codigo = "SIAFIC-001",
                regra = "Equilíbrio de Partidas Dobradas (Débitos == Créditos)",
                status = totalD == totalC ? "OK" : "ERRO",
                detalhe = $"Débitos: R$ {totalD:N2} | Créditos: R$ {totalC:N2}"
            });

            // 2. Lançamentos em contas sintéticas
            var qtdSinteticas = partidas.Count(p => !p.ContaContabil!.Analitica);
            criticas.Add(new
            {
                codigo = "SIAFIC-002",
                regra = "Lançamentos exclusivos em contas analíticas (art. 4º §4º)",
                status = qtdSinteticas == 0 ? "OK" : "ERRO",
                detalhe = qtdSinteticas == 0 ? "Nenhum lançamento indevido em conta sintética." : $"{qtdSinteticas} partidas em contas sintéticas."
            });

            // 3. Usuários com CPF válido
            var users = await db.Users.AsNoTracking().ToListAsync(ct);
            var cpfsInvalidos = users.Count(u => !DocumentoValidator.CpfValido(u.Cpf));
            criticas.Add(new
            {
                codigo = "SIAFIC-003",
                regra = "Cadastro de usuários exclusivamente por CPF válido (art. 11 §1º)",
                status = cpfsInvalidos == 0 ? "OK" : "ERRO",
                detalhe = $"{users.Count} usuários verificados; {cpfsInvalidos} CPFs inválidos."
            });

            // 4. Dotações com saldo negativo
            var dotacoes = await db.DotacoesOrcamentarias.AsNoTracking().Where(d => d.Exercicio == exercicio).ToListAsync(ct);
            var dotNegativas = dotacoes.Count(d => d.SaldoDisponivel < 0);
            criticas.Add(new
            {
                codigo = "TCE-SIM-001",
                regra = "Inexistência de dotações orçamentárias estouradas (saldo < 0)",
                status = dotNegativas == 0 ? "OK" : "ERRO",
                detalhe = $"{dotacoes.Count} dotações verificadas; {dotNegativas} com saldo negativo."
            });

            // 5. Contratos com empenhado > atualizado
            var contratos = await db.Contratos.AsNoTracking().ToListAsync(ct);
            var ctEstourados = contratos.Count(c => c.ValorEmpenhado > (c.ValorOriginal + c.ValorAditivos));
            criticas.Add(new
            {
                codigo = "TCE-SIM-002",
                regra = "Integridade de saldos Licitações/Contratos x Contabilidade (TR 4.7.10)",
                status = ctEstourados == 0 ? "OK" : "ERRO",
                detalhe = $"{contratos.Count} contratos auditados; {ctEstourados} divergências."
            });

            // 6. Trilha de auditoria ativa
            var totalLogs = await db.AuditLogs.CountAsync(ct);
            criticas.Add(new
            {
                codigo = "SIAFIC-004",
                regra = "Trilha de auditoria imutável registrada (art. 12)",
                status = totalLogs > 0 ? "OK" : "ALERTA",
                detalhe = $"{totalLogs} registros de auditoria armazenados."
            });

            var aptoEnvio = criticas.All(c => (string)c.GetType().GetProperty("status")!.GetValue(c)! != "ERRO");

            return Results.Ok(new
            {
                exercicio,
                verificadoEm = DateTimeOffset.UtcNow,
                aptoParaRemessa = aptoEnvio,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                criticas
            });
        });

        // Exportação MSC mensal em XBRL (Portaria STN 549/2018 — TR 4.4.60)
        pc.MapGet("/msc-xbrl", async (GovDbContext db, int exercicio = 2026, int mes = 12, CancellationToken ct = default) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
            var partidas = await db.PartidasContabeis.AsNoTracking()
                .Where(p => p.LancamentoContabil!.Exercicio == exercicio)
                .Include(p => p.ContaContabil)
                .ToListAsync(ct);

            var contas = partidas
                .GroupBy(p => p.ContaContabil!)
                .OrderBy(g => g.Key.Codigo)
                .Select(g => new
                {
                    g.Key.Codigo,
                    g.Key.Titulo,
                    Debito = g.Where(x => x.Natureza == NaturezaPartida.Debito).Sum(x => x.Valor),
                    Credito = g.Where(x => x.Natureza == NaturezaPartida.Credito).Sum(x => x.Valor)
                })
                .ToList();

            XNamespace xbrli = "http://www.xbrl.org/2003/instance";
            XNamespace siconfi = "http://siconfi.tesouro.gov.br/msc/2026";

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(xbrli + "xbrl",
                    new XAttribute(XNamespace.Xmlns + "xbrli", xbrli),
                    new XAttribute(XNamespace.Xmlns + "siconfi", siconfi),
                    new XComment($" {SistemaInfo.RodapeSiafic} | MSC XBRL Simulada (Portaria STN 549/2018) "),
                    new XElement(xbrli + "context",
                        new XAttribute("id", $"CTX_{exercicio}_{mes:D2}"),
                        new XElement(xbrli + "entity",
                            new XElement(xbrli + "identifier",
                                new XAttribute("scheme", "http://www.ibge.gov.br"),
                                entidade?.CodigoIbge ?? "2300000")),
                        new XElement(xbrli + "period",
                            new XElement(xbrli + "startDate", $"{exercicio}-{mes:D2}-01"),
                            new XElement(xbrli + "endDate", $"{exercicio}-{mes:D2}-{DateTime.DaysInMonth(exercicio, mes):D2}"))),
                    new XElement(xbrli + "unit",
                        new XAttribute("id", "BRL"),
                        new XElement(xbrli + "measure", "iso4217:BRL")),
                    contas.Select(c =>
                        new XElement(siconfi + "SaldoContaPCASP",
                            new XAttribute("contextRef", $"CTX_{exercicio}_{mes:D2}"),
                            new XAttribute("unitRef", "BRL"),
                            new XAttribute("decimals", "2"),
                            new XAttribute("conta", c.Codigo),
                            new XAttribute("debito", c.Debito.ToString("F2", CultureInfo.InvariantCulture)),
                            new XAttribute("credito", c.Credito.ToString("F2", CultureInfo.InvariantCulture)),
                            (c.Debito - c.Credito).ToString("F2", CultureInfo.InvariantCulture)))
                )
            );

            var xmlBytes = Encoding.UTF8.GetBytes(doc.ToString());
            return Results.File(xmlBytes, "application/xml; charset=utf-8", $"MSC-{entidade?.CodigoIbge ?? "2300000"}-{exercicio}-{mes:D2}.xbrl");
        });

        // Remessa SIM / TCE-CE (TR 4.4.1 e 4.5.10)
        pc.MapGet("/sim-tce", async (GovDbContext db, int exercicio = 2026, int mes = 12, CancellationToken ct = default) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
            var empenhos = await db.Empenhos.AsNoTracking()
                .Where(e => e.Exercicio == exercicio)
                .Include(e => e.Credor)
                .Include(e => e.Dotacao).ThenInclude(d => d!.NaturezaDespesa)
                .ToListAsync(ct);

            var payload = new
            {
                leiaute = "SIM-TCE-CE (Simulado)",
                codigoMunicipioIbge = entidade?.CodigoIbge ?? "2300000",
                cnpjEntidade = entidade?.Cnpj ?? "00000001000136",
                exercicio,
                mesReferencia = mes,
                geradoEm = DateTimeOffset.UtcNow,
                sistema = SistemaInfo.RodapeSiafic,
                totais = new
                {
                    qtdDotacoes = await db.DotacoesOrcamentarias.CountAsync(d => d.Exercicio == exercicio, ct),
                    qtdEmpenhos = empenhos.Count,
                    qtdLancamentos = await db.LancamentosContabeis.CountAsync(l => l.Exercicio == exercicio, ct),
                    qtdLicitacoes = await db.ProcessosLicitatorios.CountAsync(p => p.Exercicio == exercicio, ct)
                },
                empenhos = empenhos.Select(e => new
                {
                    numero = e.NumeroFormatado,
                    data = e.DataEmpenho,
                    documentoCredor = e.Credor!.Documento,
                    naturezaDespesa = e.Dotacao!.NaturezaDespesa!.Codigo,
                    valorEmpenhado = e.ValorLiquido,
                    valorLiquidado = e.ValorLiquidado,
                    valorPago = e.ValorPago
                })
            };

            var jsonBytes = Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            return Results.File(jsonBytes, "application/json; charset=utf-8", $"SIM-TCE-CE-Municipio-Exemplo-{exercicio}-{mes:D2}.json");
        });

        // Integração simulada com Folha de Pagamento via CSV + Críticas TCE/CE (TR 4.4.62 a 4.4.73)
        pc.MapPost("/importar-folha-csv", (ImportarFolhaCsvRequest req) =>
        {
            if (string.IsNullOrWhiteSpace(req.ConteudoCsv))
                return Results.BadRequest(new { error = "Conteúdo CSV da folha de pagamento vazio." });

            var linhas = req.ConteudoCsv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            decimal totalProventos = 0m;
            decimal totalDescontos = 0m;
            int servidores = 0;
            var inconsistencias = new List<string>();

            foreach (var linha in linhas.Skip(1)) // pula cabeçalho
            {
                var cols = linha.Split(';');
                if (cols.Length < 5)
                {
                    inconsistencias.Add($"Linha malformada: {linha}");
                    continue;
                }

                if (!decimal.TryParse(cols[3].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var prov) ||
                    !decimal.TryParse(cols[4].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var desc))
                {
                    inconsistencias.Add($"Valores inválidos para servidor {cols[1]}.");
                    continue;
                }

                if (desc > prov)
                    inconsistencias.Add($"Desconto maior que provento para {cols[1]} (crítica TCE/CE).");

                totalProventos += prov;
                totalDescontos += desc;
                servidores++;
            }

            return Results.Ok(new
            {
                competencia = req.Competencia,
                servidoresProcessados = servidores,
                totalProventosOrcamentarios = totalProventos,
                totalDescontos = totalDescontos,
                valorLiquidoFolha = totalProventos - totalDescontos,
                prontoParaLiquidacaoIntegral = inconsistencias.Count == 0 && servidores > 0,
                inconsistencias
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        return app;
    }
}
