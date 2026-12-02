using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Contabilidade.Services;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;

namespace Vortex.Gov.Api.Endpoints;

public static class ContabilidadeEndpoints
{
    public sealed record AbrirCreditoAdicionalRequest(
        Guid DotacaoId,
        TipoCreditoAdicional Tipo,
        string AtoAutorizativo,
        DateOnly DataAto,
        decimal Valor,
        string Justificativa);

    public sealed record ArrecadarReceitaRequest(
        Guid PrevisaoReceitaId,
        Guid ContaBancariaId,
        DateOnly DataArrecadacao,
        decimal Valor,
        string Historico);

    public sealed record EmitirEmpenhoRequest(
        Guid DotacaoId,
        Guid CredorId,
        TipoEmpenho Tipo,
        DateOnly DataEmpenho,
        decimal Valor,
        string Historico,
        string? NumeroProcessoLicitatorio,
        string? ModalidadeLicitacao,
        string? CodigoConvenio);

    public sealed record AnularEmpenhoRequest(decimal Valor, DateOnly DataAnulacao, string Motivo);
    public sealed record LiquidarEmpenhoRequest(decimal Valor, DateOnly DataLiquidacao, string? NumeroDocumentoFiscal, string Historico);
    public sealed record PagarEmpenhoRequest(Guid ContaBancariaId, DateOnly DataPagamento, decimal ValorBruto, decimal ValorRetencoes, string? DescricaoRetencoes, string Historico);
    public sealed record EstornarLancamentoRequest(DateOnly DataEstorno, string Motivo);
    public sealed record ImportarOfxRequest(string ConteudoOfx);

    public static IEndpointRouteBuilder MapContabilidadeEndpoints(this IEndpointRouteBuilder app)
    {
        // ========== ORÇAMENTO (LOA) ==========
        var orc = app.MapGroup("/api/orcamento")
            .WithTags("Orçamento Público (LOA)")
            .RequireAuthorization();

        orc.MapGet("/dotacoes", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.DotacoesOrcamentarias
                .AsNoTracking()
                .Where(d => d.Exercicio == exercicio)
                .Include(d => d.UnidadeOrcamentaria)
                .Include(d => d.ClassificacaoFuncional)
                .Include(d => d.AcaoGoverno)
                .Include(d => d.NaturezaDespesa)
                .Include(d => d.FonteRecurso)
                .OrderBy(d => d.CodigoReduzido)
                .Select(d => new
                {
                    d.Id,
                    d.Exercicio,
                    d.CodigoReduzido,
                    Unidade = d.UnidadeOrcamentaria!.Codigo + " - " + d.UnidadeOrcamentaria.Nome,
                    Funcional = d.ClassificacaoFuncional!.FuncaoCodigo + "." + d.ClassificacaoFuncional.SubfuncaoCodigo,
                    Acao = d.AcaoGoverno!.Codigo + " - " + d.AcaoGoverno.Nome,
                    Natureza = d.NaturezaDespesa!.Codigo + " - " + d.NaturezaDespesa.Descricao,
                    Fonte = d.FonteRecurso!.Codigo + " - " + d.FonteRecurso.Descricao,
                    d.ValorInicial,
                    d.ValorSuplementado,
                    d.ValorAnulado,
                    ValorAtualizado = d.ValorInicial + d.ValorSuplementado - d.ValorAnulado,
                    d.ValorEmpenhado,
                    SaldoDisponivel = d.ValorInicial + d.ValorSuplementado - d.ValorAnulado - d.ValorEmpenhado
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        orc.MapPost("/creditos-adicionais", async (
            AbrirCreditoAdicionalRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.Valor <= 0) return Results.BadRequest(new { error = "Valor do crédito adicional deve ser maior que zero." });
            if (string.IsNullOrWhiteSpace(req.AtoAutorizativo)) return Results.BadRequest(new { error = "Informe a legislação/decreto autorizativo (TR 4.5.7)." });

            var dotacao = await db.DotacoesOrcamentarias.FirstOrDefaultAsync(d => d.Id == req.DotacaoId, ct);
            if (dotacao is null) return Results.NotFound(new { error = "Dotação orçamentária não encontrada." });

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataAto,
                "CREDITO_ADICIONAL",
                $"Abertura de crédito {req.Tipo} ({req.AtoAutorizativo}) na dotação {dotacao.CodigoReduzido}: {req.Justificativa}",
                req.AtoAutorizativo,
                [
                    ("5.2.2.1.1.01.00", NaturezaPartida.Debito, req.Valor),
                    ("6.2.2.1.1.00.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            dotacao.ValorSuplementado += req.Valor;
            var credito = new CreditoAdicional
            {
                Exercicio = dotacao.Exercicio,
                DotacaoId = dotacao.Id,
                Tipo = req.Tipo,
                AtoAutorizativo = req.AtoAutorizativo.Trim(),
                DataAto = req.DataAto,
                Valor = req.Valor,
                Justificativa = req.Justificativa.Trim()
            };
            db.CreditosAdicionais.Add(credito);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/orcamento/creditos-adicionais/{credito.Id}", new
            {
                credito.Id,
                credito.AtoAutorizativo,
                credito.Valor,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        orc.MapGet("/receitas", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.PrevisoesReceita
                .AsNoTracking()
                .Where(r => r.Exercicio == exercicio)
                .Include(r => r.NaturezaReceita)
                .Include(r => r.FonteRecurso)
                .Select(r => new
                {
                    r.Id,
                    r.Exercicio,
                    Natureza = r.NaturezaReceita!.Codigo + " - " + r.NaturezaReceita.Descricao,
                    Fonte = r.FonteRecurso!.Codigo + " - " + r.FonteRecurso.Descricao,
                    r.ValorPrevisto,
                    r.ValorArrecadado,
                    PercentualRealizado = r.ValorPrevisto > 0 ? Math.Round(r.ValorArrecadado / r.ValorPrevisto * 100m, 2) : 0m
                })
                .ToListAsync(ct);
            return Results.Ok(list);
        });

        orc.MapPost("/receitas/arrecadar", async (
            ArrecadarReceitaRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.Valor <= 0) return Results.BadRequest(new { error = "Valor arrecadado deve ser positivo." });

            var prev = await db.PrevisoesReceita.Include(p => p.NaturezaReceita).FirstOrDefaultAsync(p => p.Id == req.PrevisaoReceitaId, ct);
            var conta = await db.ContasBancarias.FirstOrDefaultAsync(c => c.Id == req.ContaBancariaId, ct);
            if (prev is null || conta is null) return Results.NotFound(new { error = "Previsão de receita ou conta bancária não encontrada." });

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataArrecadacao,
                "ARRECADACAO_RECEITA",
                $"Arrecadação {prev.NaturezaReceita!.Codigo}: {req.Historico}",
                $"REC-{req.DataArrecadacao:yyyyMMdd}",
                [
                    ("1.1.1.1.1.01.00", NaturezaPartida.Debito, req.Valor),
                    ("4.5.2.1.1.01.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            prev.ValorArrecadado += req.Valor;
            conta.SaldoAtual += req.Valor;

            db.ArrecadacoesReceita.Add(new ArrecadacaoReceita
            {
                Exercicio = prev.Exercicio,
                PrevisaoReceitaId = prev.Id,
                ContaBancariaId = conta.Id,
                DataArrecadacao = req.DataArrecadacao,
                Valor = req.Valor,
                Historico = req.Historico.Trim(),
                Origem = "Manual"
            });

            db.MovimentosBancarios.Add(new MovimentoBancario
            {
                ContaBancariaId = conta.Id,
                DataMovimento = req.DataArrecadacao,
                Tipo = "C",
                Valor = req.Valor,
                Historico = $"Arrecadação: {req.Historico.Trim()}",
                Conciliado = true
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "Receita arrecadada e contabilizada.", numeroControle = lanc!.NumeroControle });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        // ========== EXECUÇÃO DA DESPESA & CONTABILIDADE ==========
        var cont = app.MapGroup("/api/contabilidade")
            .WithTags("Contabilidade SIAFIC e Tesouraria")
            .RequireAuthorization();

        cont.MapGet("/empenhos", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var list = await db.Empenhos
                .AsNoTracking()
                .Where(e => e.Exercicio == exercicio)
                .Include(e => e.Credor)
                .Include(e => e.Dotacao).ThenInclude(d => d!.NaturezaDespesa)
                .OrderByDescending(e => e.Numero)
                .Select(e => new
                {
                    e.Id,
                    e.Exercicio,
                    e.Numero,
                    NumeroFormatado = e.Numero.ToString("D4") + "/" + e.Exercicio,
                    e.DataEmpenho,
                    Tipo = e.Tipo.ToString(),
                    Status = e.Status.ToString(),
                    Credor = e.Credor!.RazaoSocial,
                    CredorDocumento = e.Credor.Documento,
                    Dotacao = e.Dotacao!.CodigoReduzido + " (" + e.Dotacao.NaturezaDespesa!.Codigo + ")",
                    e.ValorOriginal,
                    e.ValorAnulado,
                    ValorLiquido = e.ValorOriginal - e.ValorAnulado,
                    e.ValorLiquidado,
                    e.ValorPago,
                    SaldoALiquidar = e.ValorOriginal - e.ValorAnulado - e.ValorLiquidado,
                    SaldoAPagar = e.ValorLiquidado - e.ValorPago,
                    e.Historico,
                    e.NumeroProcessoLicitatorio,
                    e.ModalidadeLicitacao
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        cont.MapPost("/empenhos", async (
            EmitirEmpenhoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.Valor <= 0) return Results.BadRequest(new { error = "Valor do empenho deve ser maior que zero." });

            var dotacao = await db.DotacoesOrcamentarias.FirstOrDefaultAsync(d => d.Id == req.DotacaoId, ct);
            var credor = await db.Credores.FirstOrDefaultAsync(c => c.Id == req.CredorId, ct);
            if (dotacao is null || credor is null) return Results.NotFound(new { error = "Dotação ou credor não encontrado." });

            if (req.Valor > dotacao.SaldoDisponivel)
                return Results.BadRequest(new { error = $"Saldo insuficiente na dotação {dotacao.CodigoReduzido}. Disponível: R$ {dotacao.SaldoDisponivel:N2}." });

            var proxNum = (await db.Empenhos.Where(e => e.Exercicio == dotacao.Exercicio).MaxAsync(e => (int?)e.Numero, ct) ?? 0) + 1;
            var docRef = $"EMP-{proxNum:D4}/{dotacao.Exercicio}";

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataEmpenho,
                "EMP_EMISSAO",
                $"Empenho {docRef} em favor de {credor.RazaoSocial}: {req.Historico}",
                docRef,
                [
                    ("6.2.2.1.1.00.00", NaturezaPartida.Debito, req.Valor),
                    ("6.2.2.1.3.01.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            dotacao.ValorEmpenhado += req.Valor;

            var empenho = new Empenho
            {
                Exercicio = dotacao.Exercicio,
                Numero = proxNum,
                DataEmpenho = req.DataEmpenho,
                Tipo = req.Tipo,
                DotacaoId = dotacao.Id,
                CredorId = credor.Id,
                ValorOriginal = req.Valor,
                Historico = req.Historico.Trim(),
                NumeroProcessoLicitatorio = req.NumeroProcessoLicitatorio?.Trim(),
                ModalidadeLicitacao = req.ModalidadeLicitacao?.Trim(),
                CodigoConvenio = req.CodigoConvenio?.Trim()
            };

            db.Empenhos.Add(empenho);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/contabilidade/empenhos/{empenho.Id}", new
            {
                empenho.Id,
                empenho.NumeroFormatado,
                empenho.ValorOriginal,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador, GovRoles.OrdenadorDespesa));

        cont.MapPost("/empenhos/{id:guid}/anular", async (
            Guid id,
            AnularEmpenhoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var empenho = await db.Empenhos.Include(e => e.Dotacao).FirstOrDefaultAsync(e => e.Id == id, ct);
            if (empenho is null) return Results.NotFound();

            if (req.Valor <= 0 || req.Valor > empenho.SaldoALiquidar)
                return Results.BadRequest(new { error = $"Valor de anulação inválido. Saldo a liquidar: R$ {empenho.SaldoALiquidar:N2}." });

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataAnulacao,
                "EMP_ANULACAO",
                $"Anulação de empenho {empenho.NumeroFormatado}: {req.Motivo}",
                $"ANU-{empenho.NumeroFormatado}",
                [
                    ("6.2.2.1.3.01.00", NaturezaPartida.Debito, req.Valor),
                    ("6.2.2.1.1.00.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            empenho.ValorAnulado += req.Valor;
            empenho.Dotacao!.ValorEmpenhado -= req.Valor;
            if (empenho.ValorLiquido == 0) empenho.Status = StatusEmpenho.Anulado;

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "Anulação registrada e contabilizada.", numeroControleContabil = lanc!.NumeroControle });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        cont.MapPost("/empenhos/{id:guid}/liquidar", async (
            Guid id,
            LiquidarEmpenhoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var empenho = await db.Empenhos.Include(e => e.Credor).FirstOrDefaultAsync(e => e.Id == id, ct);
            if (empenho is null) return Results.NotFound();

            if (req.Valor <= 0 || req.Valor > empenho.SaldoALiquidar)
                return Results.BadRequest(new { error = $"Valor de liquidação excede o saldo a liquidar (R$ {empenho.SaldoALiquidar:N2})." });

            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataLiquidacao,
                "LIQ_DESPESA",
                $"Liquidação do empenho {empenho.NumeroFormatado} ({empenho.Credor!.RazaoSocial}): {req.Historico}",
                req.NumeroDocumentoFiscal ?? $"LIQ-{empenho.NumeroFormatado}",
                [
                    // Orçamentário
                    ("6.2.2.1.3.01.00", NaturezaPartida.Debito, req.Valor),
                    ("6.2.2.1.3.03.00", NaturezaPartida.Credito, req.Valor),
                    // Patrimonial (VPD x Fornecedores a Pagar)
                    ("3.3.2.3.1.01.00", NaturezaPartida.Debito, req.Valor),
                    ("2.1.3.1.1.01.00", NaturezaPartida.Credito, req.Valor)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            var proxNum = (await db.Liquidacoes.Where(l => l.EmpenhoId == id).MaxAsync(l => (int?)l.Numero, ct) ?? 0) + 1;
            db.Liquidacoes.Add(new Liquidacao
            {
                EmpenhoId = empenho.Id,
                Numero = proxNum,
                DataLiquidacao = req.DataLiquidacao,
                Valor = req.Valor,
                NumeroDocumentoFiscal = req.NumeroDocumentoFiscal?.Trim(),
                Historico = req.Historico.Trim()
            });

            empenho.ValorLiquidado += req.Valor;
            empenho.Status = empenho.SaldoALiquidar == 0 ? StatusEmpenho.Liquidado : StatusEmpenho.ParcialmenteLiquidado;

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "Liquidação registrada e contabilizada.", numeroControleContabil = lanc!.NumeroControle });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        cont.MapPost("/empenhos/{id:guid}/pagar", async (
            Guid id,
            PagarEmpenhoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var empenho = await db.Empenhos.Include(e => e.Credor).FirstOrDefaultAsync(e => e.Id == id, ct);
            var conta = await db.ContasBancarias.FirstOrDefaultAsync(c => c.Id == req.ContaBancariaId, ct);
            if (empenho is null || conta is null) return Results.NotFound(new { error = "Empenho ou conta bancária não encontrada." });

            if (req.ValorBruto <= 0 || req.ValorBruto > empenho.SaldoAPagar)
                return Results.BadRequest(new { error = $"Valor bruto excede o saldo liquidado a pagar (R$ {empenho.SaldoAPagar:N2})." });

            if (req.ValorRetencoes < 0 || req.ValorRetencoes >= req.ValorBruto)
                return Results.BadRequest(new { error = "Valor de retenções inválido." });

            var valorLiquido = req.ValorBruto - req.ValorRetencoes;
            if (valorLiquido > conta.SaldoAtual)
                return Results.BadRequest(new { error = $"Saldo bancário insuficiente ({conta.Descricao}: R$ {conta.SaldoAtual:N2})." });

            var partidas = new List<(string, NaturezaPartida, decimal)>
            {
                // Orçamentário
                ("6.2.2.1.3.03.00", NaturezaPartida.Debito, req.ValorBruto),
                ("6.2.2.1.3.04.00", NaturezaPartida.Credito, req.ValorBruto),
                // Patrimonial (baixa fornecedores x saída banco + retenções)
                ("2.1.3.1.1.01.00", NaturezaPartida.Debito, req.ValorBruto),
                ("1.1.1.1.1.01.00", NaturezaPartida.Credito, valorLiquido)
            };

            if (req.ValorRetencoes > 0)
                partidas.Add(("2.1.8.8.1.01.00", NaturezaPartida.Credito, req.ValorRetencoes));

            var proxOb = (await db.Pagamentos.MaxAsync(p => (int?)p.NumeroOrdemBancaria, ct) ?? 0) + 1;
            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataPagamento,
                "PAG_DESPESA",
                $"Pagamento OB #{proxOb:D4} — Empenho {empenho.NumeroFormatado} ({empenho.Credor!.RazaoSocial}): {req.Historico}",
                $"OB-{proxOb:D4}/{empenho.Exercicio}",
                partidas,
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            db.Pagamentos.Add(new Pagamento
            {
                EmpenhoId = empenho.Id,
                ContaBancariaId = conta.Id,
                NumeroOrdemBancaria = proxOb,
                DataPagamento = req.DataPagamento,
                ValorBruto = req.ValorBruto,
                ValorRetencoes = req.ValorRetencoes,
                DescricaoRetencoes = req.DescricaoRetencoes?.Trim(),
                Historico = req.Historico.Trim()
            });

            conta.SaldoAtual -= valorLiquido;
            db.MovimentosBancarios.Add(new MovimentoBancario
            {
                ContaBancariaId = conta.Id,
                DataMovimento = req.DataPagamento,
                Tipo = "D",
                Valor = valorLiquido,
                Historico = $"OB #{proxOb:D4} - {empenho.Credor.RazaoSocial}",
                Conciliado = true
            });

            empenho.ValorPago += req.ValorBruto;
            if (empenho.ValorPago >= empenho.ValorLiquido && empenho.ValorLiquido > 0)
                empenho.Status = StatusEmpenho.Pago;

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                message = "Pagamento efetuado e contabilizado.",
                ordemBancaria = proxOb,
                valorLiquido,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador, GovRoles.OrdenadorDespesa));

        cont.MapPost("/empenhos/{id:guid}/restos-a-pagar", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var empenho = await db.Empenhos.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (empenho is null) return Results.NotFound();

            var saldoTotal = empenho.ValorLiquido - empenho.ValorPago;
            if (saldoTotal <= 0) return Results.BadRequest(new { error = "Empenho não possui saldo pendente para inscrição em Restos a Pagar." });

            var tipo = empenho.SaldoAPagar > 0 ? TipoRestosAPagar.Processado : TipoRestosAPagar.NaoProcessado;
            var rp = new RestosAPagar
            {
                ExercicioOrigem = empenho.Exercicio,
                EmpenhoId = empenho.Id,
                Tipo = tipo,
                ValorInscrito = saldoTotal,
                DataInscricao = DateOnly.FromDateTime(DateTime.UtcNow)
            };
            empenho.Status = StatusEmpenho.InscritoRestosAPagar;
            db.RestosAPagar.Add(rp);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/contabilidade/restos-a-pagar/{rp.Id}", rp);
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        cont.MapGet("/restos-a-pagar", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.RestosAPagar.AsNoTracking()
                .Include(r => r.Empenho).ThenInclude(e => e!.Credor)
                .OrderByDescending(r => r.DataInscricao)
                .Select(r => new
                {
                    r.Id,
                    r.ExercicioOrigem,
                    Empenho = r.Empenho!.Numero.ToString("D4") + "/" + r.Empenho.Exercicio,
                    Credor = r.Empenho.Credor!.RazaoSocial,
                    Tipo = r.Tipo.ToString(),
                    r.ValorInscrito,
                    r.ValorPago,
                    r.ValorCancelado,
                    r.DataInscricao,
                    r.Cancelado
                })
                .ToListAsync(ct)));

        // ========== TESOURARIA & CONCILIAÇÃO OFX ==========
        cont.MapGet("/contas-bancarias", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.ContasBancarias.AsNoTracking()
                .Include(c => c.FonteRecurso)
                .OrderBy(c => c.CodigoBanco)
                .Select(c => new
                {
                    c.Id,
                    c.CodigoBanco,
                    c.NomeBanco,
                    c.Agencia,
                    c.NumeroConta,
                    c.Descricao,
                    Fonte = c.FonteRecurso!.Codigo + " - " + c.FonteRecurso.Descricao,
                    c.SaldoInicial,
                    c.SaldoAtual
                })
                .ToListAsync(ct)));

        cont.MapGet("/contas-bancarias/{id:guid}/movimentos", async (Guid id, GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.MovimentosBancarios.AsNoTracking()
                .Where(m => m.ContaBancariaId == id)
                .OrderByDescending(m => m.DataMovimento)
                .Take(100)
                .ToListAsync(ct)));

        cont.MapPost("/contas-bancarias/{id:guid}/importar-ofx", async (
            Guid id,
            ImportarOfxRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var conta = await db.ContasBancarias.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (conta is null) return Results.NotFound();

            var transacoes = OfxParser.Parse(req.ConteudoOfx);
            if (transacoes.Count == 0)
                return Results.BadRequest(new { error = "Nenhuma transação <STMTTRN> válida encontrada no arquivo OFX." });

            var existentes = await db.MovimentosBancarios
                .Where(m => m.ContaBancariaId == id && m.FitIdOfx != null)
                .Select(m => m.FitIdOfx!)
                .ToHashSetAsync(ct);

            int importados = 0;
            int ignorados = 0;
            foreach (var t in transacoes)
            {
                if (existentes.Contains(t.FitId))
                {
                    ignorados++;
                    continue;
                }

                db.MovimentosBancarios.Add(new MovimentoBancario
                {
                    ContaBancariaId = conta.Id,
                    DataMovimento = t.Data,
                    Tipo = t.Tipo,
                    Valor = t.Valor,
                    Historico = t.Historico,
                    FitIdOfx = t.FitId,
                    Conciliado = true
                });

                if (t.Tipo == "C")
                {
                    conta.SaldoAtual += t.Valor;
                    await motor.RegistrarLancamentoAsync(
                        t.Data,
                        "OFX_RECEITA",
                        $"Ingresso bancário OFX ({t.FitId}): {t.Historico}",
                        $"OFX-{t.FitId}",
                        [
                            ("1.1.1.1.1.01.00", NaturezaPartida.Debito, t.Valor),
                            ("4.5.2.1.1.01.00", NaturezaPartida.Credito, t.Valor)
                        ],
                        ct: ct);
                }
                else
                {
                    conta.SaldoAtual -= t.Valor;
                }

                importados++;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { importados, ignorados, saldoAtual = conta.SaldoAtual });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        // ========== LIVRO DIÁRIO, ESTORNO E BALANCETE ==========
        cont.MapGet("/lancamentos", async (GovDbContext db, int page = 1, int pageSize = 25, CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var total = await db.LancamentosContabeis.CountAsync(ct);
            var items = await db.LancamentosContabeis
                .AsNoTracking()
                .Include(l => l.Partidas).ThenInclude(p => p.ContaContabil)
                .OrderByDescending(l => l.NumeroControle)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new
                {
                    l.Id,
                    l.NumeroControle,
                    l.DataLancamento,
                    l.EventoCodigo,
                    l.Historico,
                    l.DocumentoSuporte,
                    l.EhEstorno,
                    l.LancamentoEstornadoId,
                    l.SistemaIdentificacao,
                    l.CreatedByCpf,
                    Partidas = l.Partidas.Select(p => new
                    {
                        p.Id,
                        ContaCodigo = p.ContaContabil!.Codigo,
                        ContaTitulo = p.ContaContabil.Titulo,
                        Natureza = p.Natureza == NaturezaPartida.Debito ? "D" : "C",
                        p.Valor
                    })
                })
                .ToListAsync(ct);

            return Results.Ok(new PagedResult<object>(items, page, pageSize, total));
        });

        cont.MapPost("/lancamentos/{id:guid}/estornar", async (
            Guid id,
            EstornarLancamentoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            var (estorno, erro) = await motor.EstornarLancamentoAsync(id, req.DataEstorno, req.Motivo, ct);
            if (erro is not null) return Results.BadRequest(new { error = erro });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/contabilidade/lancamentos/{estorno!.Id}", new
            {
                estorno.Id,
                estorno.NumeroControle,
                estorno.Historico
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador));

        cont.MapGet("/relatorios/balancete", async (GovDbContext db, int exercicio = 2026, CancellationToken ct = default) =>
        {
            var partidas = await db.PartidasContabeis
                .AsNoTracking()
                .Where(p => p.LancamentoContabil!.Exercicio == exercicio)
                .Include(p => p.ContaContabil)
                .ToListAsync(ct);

            var linhas = partidas
                .GroupBy(p => p.ContaContabil!)
                .OrderBy(g => g.Key.Codigo)
                .Select(g =>
                {
                    var totalD = g.Where(x => x.Natureza == NaturezaPartida.Debito).Sum(x => x.Valor);
                    var totalC = g.Where(x => x.Natureza == NaturezaPartida.Credito).Sum(x => x.Valor);
                    var saldo = g.Key.NaturezaSaldo == NaturezaSaldoConta.Devedora ? totalD - totalC : totalC - totalD;
                    return new
                    {
                        contaId = g.Key.Id,
                        codigo = g.Key.Codigo,
                        titulo = g.Key.Titulo,
                        subsistema = g.Key.Subsistema,
                        natureza = g.Key.NaturezaSaldo.ToString(),
                        totalDebitos = totalD,
                        totalCreditos = totalC,
                        saldoFinal = saldo
                    };
                })
                .ToList();

            var somaD = linhas.Sum(l => l.totalDebitos);
            var somaC = linhas.Sum(l => l.totalCreditos);

            return Results.Ok(new
            {
                exercicio,
                geradoEm = DateTimeOffset.UtcNow,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                totalDebitos = somaD,
                totalCreditos = somaC,
                balanceado = somaD == somaC,
                contas = linhas
            });
        });

        return app;
    }
}
