using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Licitacoes.Domain;
using Vortex.Gov.Licitacoes.Services;
using Vortex.Gov.Persistence;

namespace Vortex.Gov.Api.Endpoints;

public static class LicitacoesEndpoints
{
    public sealed record CreateProcessoRequest(
        string NumeroProcesso,
        ModalidadeLicitacao Modalidade,
        string Objeto,
        DateOnly DataAbertura,
        Guid ComissaoId,
        Guid DotacaoId,
        bool ExclusivoMeEpp,
        decimal ValorEstimadoTotal);

    public sealed record RegistrarPropostaRequest(Guid CredorId, decimal ValorGlobalOfertado, DateOnly DataProposta);
    public sealed record LanceDesempateRequest(Guid CredorId, decimal NovoValorGlobal);

    public sealed record GerarContratoRequest(
        Guid ProcessoId,
        string NumeroContrato,
        DateOnly DataAssinatura,
        DateOnly VigenciaInicio,
        DateOnly VigenciaFim,
        decimal ValorOriginal,
        string FiscalNome,
        string FiscalPortaria);

    public sealed record RegistrarAditivoRequest(
        string Tipo,
        DateOnly DataAssinatura,
        decimal ValorDelta,
        DateOnly? NovaVigenciaFim,
        string Justificativa);

    public sealed record EmitirOrdemFornecimentoRequest(
        DateOnly DataEmissao,
        decimal Valor,
        string DescricaoItens,
        string? LocalEntrega,
        int PrazoEntregaDias = 10);

    public sealed record SolicitarEmpenhoContratoRequest(
        DateOnly DataEmpenho,
        decimal Valor,
        string Historico);

    public static IEndpointRouteBuilder MapLicitacoesEndpoints(this IEndpointRouteBuilder app)
    {
        var lic = app.MapGroup("/api/licitacoes")
            .WithTags("Licitações e Contratos (Lei 14.133)")
            .RequireAuthorization();

        lic.MapGet("/comissoes", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.ComissoesLicitacao.AsNoTracking().OrderBy(c => c.Nome).ToListAsync(ct)));

        lic.MapGet("/processos", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.ProcessosLicitatorios
                .AsNoTracking()
                .Where(p => p.Exercicio == exercicio)
                .Include(p => p.Comissao)
                .Include(p => p.VencedorCredor)
                .Include(p => p.Itens)
                .Include(p => p.Propostas).ThenInclude(pr => pr.Credor)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new
                {
                    p.Id,
                    p.Exercicio,
                    p.NumeroProcesso,
                    Modalidade = p.Modalidade.ToString(),
                    Status = p.Status.ToString(),
                    p.Objeto,
                    p.DataAbertura,
                    Comissao = p.Comissao != null ? p.Comissao.Nome + " (" + p.Comissao.PresidenteOuPregoeiro + ")" : null,
                    p.DotacaoId,
                    p.ExclusivoMeEpp,
                    p.ValorEstimadoTotal,
                    p.ValorHomologadoTotal,
                    p.ValorContratadoTotal,
                    SaldoAContratar = p.ValorHomologadoTotal - p.ValorContratadoTotal,
                    p.DataHomologacao,
                    Vencedor = p.VencedorCredor != null ? p.VencedorCredor.RazaoSocial : null,
                    Itens = p.Itens.OrderBy(i => i.NumeroItem).Select(i => new
                    {
                        i.Id,
                        i.NumeroItem,
                        i.Descricao,
                        i.Unidade,
                        i.Quantidade,
                        i.PrecoMedioEstimado,
                        ValorTotal = i.Quantidade * i.PrecoMedioEstimado
                    }),
                    Propostas = p.Propostas.OrderBy(pr => pr.ValorGlobalOfertado).Select(pr => new
                    {
                        pr.Id,
                        pr.CredorId,
                        Credor = pr.Credor!.RazaoSocial,
                        Porte = pr.Credor.Porte.ToString(),
                        pr.ValorGlobalOfertado,
                        pr.Vencedora,
                        pr.EmEmpateFictoMeEpp
                    })
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        lic.MapPost("/processos", async (CreateProcessoRequest req, GovDbContext db, CancellationToken ct) =>
        {
            var comissao = await db.ComissoesLicitacao.FirstOrDefaultAsync(c => c.Id == req.ComissaoId, ct);
            if (comissao is null) return Results.NotFound(new { error = "Comissão de licitação não encontrada." });
            if (!comissao.EstaVigenteEm(req.DataAbertura))
                return Results.BadRequest(new { error = $"Comissão '{comissao.Nome}' fora da vigência ({comissao.VigenciaInicio:dd/MM/yyyy} a {comissao.VigenciaFim:dd/MM/yyyy}) — TR 4.7.24." });

            var processo = new ProcessoLicitatorio
            {
                Exercicio = req.DataAbertura.Year,
                NumeroProcesso = req.NumeroProcesso.Trim(),
                Modalidade = req.Modalidade,
                Status = StatusProcessoLicitatorio.Publicado,
                Objeto = req.Objeto.Trim(),
                DataAbertura = req.DataAbertura,
                ComissaoId = comissao.Id,
                DotacaoId = req.DotacaoId,
                ExclusivoMeEpp = req.ExclusivoMeEpp,
                ValorEstimadoTotal = req.ValorEstimadoTotal
            };

            db.ProcessosLicitatorios.Add(processo);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/licitacoes/processos/{processo.Id}", new { processo.Id, processo.NumeroProcesso });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro));

        lic.MapPost("/processos/{id:guid}/propostas", async (
            Guid id,
            RegistrarPropostaRequest req,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var processo = await db.ProcessosLicitatorios.FirstOrDefaultAsync(p => p.Id == id, ct);
            var credor = await db.Credores.FirstOrDefaultAsync(c => c.Id == req.CredorId, ct);
            if (processo is null || credor is null) return Results.NotFound();

            if (processo.ExclusivoMeEpp && !LicitacaoRulesService.EhMeOuEpp(credor.Porte))
                return Results.BadRequest(new { error = "Processo exclusivo para ME/EPP (LC 123/2006 — TR 4.7.32.2)." });

            var proposta = new PropostaLicitante
            {
                ProcessoId = processo.Id,
                CredorId = credor.Id,
                ValorGlobalOfertado = req.ValorGlobalOfertado,
                DataProposta = req.DataProposta
            };
            processo.Status = StatusProcessoLicitatorio.EmJulgamento;
            db.PropostasLicitantes.Add(proposta);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/licitacoes/processos/{id}/propostas/{proposta.Id}", new { proposta.Id });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro));

        lic.MapPost("/processos/{id:guid}/julgar", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var processo = await db.ProcessosLicitatorios
                .Include(p => p.Propostas).ThenInclude(pr => pr.Credor)
                .FirstOrDefaultAsync(p => p.Id == id, ct);
            if (processo is null) return Results.NotFound();

            var resultado = LicitacaoRulesService.JulgarPropostas(processo.Modalidade, processo.Propostas.ToList());
            if (resultado.MelhorProposta is null)
                return Results.BadRequest(new { error = resultado.Resumo });

            foreach (var pr in processo.Propostas)
            {
                pr.Vencedora = pr.Id == resultado.MelhorProposta.Id;
                pr.EmEmpateFictoMeEpp = resultado.EmpatesFictosMeEpp.Any(e => e.Id == pr.Id);
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                resumo = resultado.Resumo,
                vencedorAtual = resultado.MelhorProposta.Credor?.RazaoSocial,
                valorVencedor = resultado.MelhorProposta.ValorGlobalOfertado,
                empatesFictos = resultado.EmpatesFictosMeEpp.Select(e => new
                {
                    e.CredorId,
                    credor = e.Credor?.RazaoSocial,
                    porte = e.Credor?.Porte.ToString(),
                    e.ValorGlobalOfertado
                })
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro));

        lic.MapPost("/processos/{id:guid}/lance-desempate", async (
            Guid id,
            LanceDesempateRequest req,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var processo = await db.ProcessosLicitatorios
                .Include(p => p.Propostas).ThenInclude(pr => pr.Credor)
                .FirstOrDefaultAsync(p => p.Id == id, ct);
            if (processo is null) return Results.NotFound();

            var melhorAtual = processo.Propostas.OrderBy(p => p.ValorGlobalOfertado).FirstOrDefault();
            var propostaMe = processo.Propostas.FirstOrDefault(p => p.CredorId == req.CredorId);
            if (melhorAtual is null || propostaMe is null) return Results.NotFound();

            if (!LicitacaoRulesService.EhMeOuEpp(propostaMe.Credor!.Porte))
                return Results.BadRequest(new { error = "Apenas ME/EPP pode exercer direito de desempate ficto." });

            if (req.NovoValorGlobal >= melhorAtual.ValorGlobalOfertado)
                return Results.BadRequest(new { error = $"O lance de desempate deve ser inferior a R$ {melhorAtual.ValorGlobalOfertado:N2}." });

            propostaMe.ValorGlobalOfertado = req.NovoValorGlobal;
            foreach (var pr in processo.Propostas)
            {
                pr.Vencedora = pr.Id == propostaMe.Id;
                pr.EmEmpateFictoMeEpp = false;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = $"Desempate ficto exercido por {propostaMe.Credor.RazaoSocial} no valor de R$ {req.NovoValorGlobal:N2}." });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro));

        lic.MapPost("/processos/{id:guid}/homologar", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var processo = await db.ProcessosLicitatorios
                .Include(p => p.Propostas).ThenInclude(pr => pr.Credor)
                .FirstOrDefaultAsync(p => p.Id == id, ct);
            if (processo is null) return Results.NotFound();

            var vencedora = processo.Propostas.FirstOrDefault(p => p.Vencedora)
                ?? processo.Propostas.OrderBy(p => p.ValorGlobalOfertado).FirstOrDefault();
            if (vencedora is null)
                return Results.BadRequest(new { error = "Não há proposta vencedora para homologar." });

            processo.Status = StatusProcessoLicitatorio.Homologado;
            processo.ValorHomologadoTotal = vencedora.ValorGlobalOfertado;
            processo.VencedorCredorId = vencedora.CredorId;
            processo.DataHomologacao = DateOnly.FromDateTime(DateTime.UtcNow);

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                message = $"Processo {processo.NumeroProcesso} homologado em favor de {vencedora.Credor?.RazaoSocial}.",
                processo.ValorHomologadoTotal
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro, GovRoles.OrdenadorDespesa));

        // Exportação JSON no padrão da API do PNCP (TR 4.7.41)
        lic.MapGet("/processos/{id:guid}/pncp", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
            var p = await db.ProcessosLicitatorios
                .AsNoTracking()
                .Include(x => x.Itens)
                .Include(x => x.VencedorCredor)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return Results.NotFound();

            return Results.Ok(new
            {
                padrao = "PNCP-API-v1 (Simulado)",
                cnpjOrgao = entidade?.Cnpj ?? "07384407000109",
                codigoUnidadeCompradora = "1701",
                anoCompra = p.Exercicio,
                numeroCompra = p.NumeroProcesso,
                modalidadeId = (int)p.Modalidade,
                modalidadeNome = p.Modalidade.ToString(),
                objetoCompra = p.Objeto,
                valorTotalEstimado = p.ValorEstimadoTotal,
                valorTotalHomologado = p.ValorHomologadoTotal,
                situacaoCompraNome = p.Status.ToString(),
                dataAberturaProposta = p.DataAbertura,
                fornecedorVencedor = p.VencedorCredor is null ? null : new
                {
                    cnpjCpf = p.VencedorCredor.Documento,
                    razaoSocial = p.VencedorCredor.RazaoSocial,
                    porte = p.VencedorCredor.Porte.ToString()
                },
                itensCompra = p.Itens.OrderBy(i => i.NumeroItem).Select(i => new
                {
                    numeroItem = i.NumeroItem,
                    descricao = i.Descricao,
                    unidadeMedida = i.Unidade,
                    quantidade = i.Quantidade,
                    valorUnitarioEstimado = i.PrecoMedioEstimado,
                    valorTotal = i.Quantidade * i.PrecoMedioEstimado
                })
            });
        });

        // ========== CONTRATOS, ADITIVOS, ORDENS E EMPENHO AUTOMÁTICO ==========
        lic.MapGet("/contratos", async (GovDbContext db, CancellationToken ct) =>
        {
            var list = await db.Contratos
                .AsNoTracking()
                .Include(c => c.Processo)
                .Include(c => c.Credor)
                .Include(c => c.Aditivos)
                .Include(c => c.OrdensFornecimento)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.Exercicio,
                    c.NumeroContrato,
                    Processo = c.Processo!.NumeroProcesso,
                    Credor = c.Credor!.RazaoSocial,
                    CredorDocumento = c.Credor.Documento,
                    c.Objeto,
                    c.DataAssinatura,
                    c.VigenciaInicio,
                    c.VigenciaFim,
                    c.FiscalNome,
                    c.FiscalPortaria,
                    Status = c.Status.ToString(),
                    c.ValorOriginal,
                    c.ValorAditivos,
                    ValorAtualizado = c.ValorOriginal + c.ValorAditivos,
                    c.ValorEmpenhado,
                    SaldoAEmpenhar = c.ValorOriginal + c.ValorAditivos - c.ValorEmpenhado,
                    c.ValorOrdenado,
                    SaldoAOrdenar = c.ValorOriginal + c.ValorAditivos - c.ValorOrdenado,
                    QtdAditivos = c.Aditivos.Count,
                    QtdOrdens = c.OrdensFornecimento.Count
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        lic.MapPost("/contratos", async (GerarContratoRequest req, GovDbContext db, CancellationToken ct) =>
        {
            var processo = await db.ProcessosLicitatorios.FirstOrDefaultAsync(p => p.Id == req.ProcessoId, ct);
            if (processo is null) return Results.NotFound(new { error = "Processo licitatório não encontrado." });

            var (permitido, erro) = LicitacaoRulesService.ValidarSaldoContratacao(processo, req.ValorOriginal);
            if (!permitido) return Results.BadRequest(new { error = erro });

            var contrato = new Contrato
            {
                Exercicio = req.DataAssinatura.Year,
                NumeroContrato = req.NumeroContrato.Trim(),
                ProcessoId = processo.Id,
                CredorId = processo.VencedorCredorId!.Value,
                DotacaoId = processo.DotacaoId,
                Objeto = processo.Objeto,
                DataAssinatura = req.DataAssinatura,
                VigenciaInicio = req.VigenciaInicio,
                VigenciaFim = req.VigenciaFim,
                ValorOriginal = req.ValorOriginal,
                FiscalNome = req.FiscalNome.Trim(),
                FiscalPortaria = req.FiscalPortaria.Trim()
            };

            processo.ValorContratadoTotal += req.ValorOriginal;
            db.Contratos.Add(contrato);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/licitacoes/contratos/{contrato.Id}", new { contrato.Id, contrato.NumeroContrato });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro, GovRoles.OrdenadorDespesa));

        lic.MapPost("/contratos/{id:guid}/aditivos", async (
            Guid id,
            RegistrarAditivoRequest req,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var contrato = await db.Contratos.Include(c => c.Aditivos).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (contrato is null) return Results.NotFound();

            var prox = contrato.Aditivos.Count + 1;
            db.AditivosContrato.Add(new AditivoContrato
            {
                ContratoId = contrato.Id,
                NumeroAditivo = prox,
                Tipo = req.Tipo.Trim(),
                DataAssinatura = req.DataAssinatura,
                ValorDelta = req.ValorDelta,
                NovaVigenciaFim = req.NovaVigenciaFim,
                Justificativa = req.Justificativa.Trim()
            });

            contrato.ValorAditivos += req.ValorDelta;
            if (req.NovaVigenciaFim.HasValue)
                contrato.VigenciaFim = req.NovaVigenciaFim.Value;

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = $"Aditivo #{prox} registrado.", valorAtualizado = contrato.ValorAtualizado });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro, GovRoles.OrdenadorDespesa));

        lic.MapPost("/contratos/{id:guid}/ordens-fornecimento", async (
            Guid id,
            EmitirOrdemFornecimentoRequest req,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var contrato = await db.Contratos.Include(c => c.OrdensFornecimento).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (contrato is null) return Results.NotFound();

            if (req.Valor <= 0 || req.Valor > contrato.SaldoAOrdenar)
                return Results.BadRequest(new { error = $"Valor excede o saldo a ordenar do contrato (R$ {contrato.SaldoAOrdenar:N2}) — TR 4.7.11.3." });

            var prox = contrato.OrdensFornecimento.Count + 1;
            var ordem = new OrdemFornecimento
            {
                ContratoId = contrato.Id,
                Numero = prox,
                DataEmissao = req.DataEmissao,
                Valor = req.Valor,
                DescricaoItens = req.DescricaoItens.Trim(),
                LocalEntrega = req.LocalEntrega?.Trim(),
                PrazoEntregaDias = req.PrazoEntregaDias
            };

            contrato.ValorOrdenado += req.Valor;
            db.OrdensFornecimento.Add(ordem);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/licitacoes/contratos/{id}/ordens-fornecimento/{ordem.Id}", new { ordem.Id, ordem.Numero, ordem.Valor });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro, GovRoles.Almoxarife));

        // INTEGRAÇÃO DIRETA LICITAÇÕES -> CONTABILIDADE (Empenho Automático sem redigitação — TR 4.4.63 e 4.7.36)
        lic.MapPost("/contratos/{id:guid}/solicitar-empenho", async (
            Guid id,
            SolicitarEmpenhoContratoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var contrato = await db.Contratos
                .Include(c => c.Processo)
                .Include(c => c.Credor)
                .FirstOrDefaultAsync(c => c.Id == id, ct);
            if (contrato is null) return Results.NotFound(new { error = "Contrato não encontrado." });

            var (permitido, erroSaldo) = LicitacaoRulesService.ValidarSaldoEmpenhoContrato(contrato, req.Valor);
            if (!permitido) return Results.BadRequest(new { error = erroSaldo });

            if (contrato.DotacaoId is null)
                return Results.BadRequest(new { error = "Contrato não possui dotação orçamentária vinculada." });

            var dotacao = await db.DotacoesOrcamentarias.FirstOrDefaultAsync(d => d.Id == contrato.DotacaoId.Value, ct);
            if (dotacao is null) return Results.NotFound(new { error = "Dotação vinculada não encontrada." });

            if (req.Valor > dotacao.SaldoDisponivel)
                return Results.BadRequest(new { error = $"Saldo insuficiente na dotação {dotacao.CodigoReduzido} (Disponível: R$ {dotacao.SaldoDisponivel:N2})." });

            var proxNum = (await db.Empenhos.Where(e => e.Exercicio == dotacao.Exercicio).MaxAsync(e => (int?)e.Numero, ct) ?? 0) + 1;
            var docRef = $"EMP-{proxNum:D4}/{dotacao.Exercicio}";

            var (lanc, erroContabil) = await motor.RegistrarLancamentoAsync(
                req.DataEmpenho,
                "EMP_CONTRATO",
                $"Empenho automático {docRef} ref. Contrato {contrato.NumeroContrato} ({contrato.Processo!.NumeroProcesso}): {req.Historico}",
                docRef,
                [
                    ("6.2.2.1.1.00.00", NaturezaPartida.Debito, req.Valor),
                    ("6.2.2.1.3.01.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erroContabil is not null) return Results.BadRequest(new { error = erroContabil });

            dotacao.ValorEmpenhado += req.Valor;
            contrato.ValorEmpenhado += req.Valor;

            var empenho = new Empenho
            {
                Exercicio = dotacao.Exercicio,
                Numero = proxNum,
                DataEmpenho = req.DataEmpenho,
                Tipo = TipoEmpenho.Global,
                DotacaoId = dotacao.Id,
                CredorId = contrato.CredorId,
                ValorOriginal = req.Valor,
                Historico = $"[Contrato {contrato.NumeroContrato}] {req.Historico.Trim()}",
                NumeroProcessoLicitatorio = contrato.Processo!.NumeroProcesso,
                ModalidadeLicitacao = contrato.Processo.Modalidade.ToString(),
                ContratoId = contrato.Id
            };

            db.Empenhos.Add(empenho);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/contabilidade/empenhos/{empenho.Id}", new
            {
                empenhoId = empenho.Id,
                numeroEmpenho = empenho.NumeroFormatado,
                contrato = contrato.NumeroContrato,
                valor = req.Valor,
                saldoRestanteContrato = contrato.SaldoAEmpenhar,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Pregoeiro, GovRoles.Contador, GovRoles.OrdenadorDespesa));

        return app;
    }
}
