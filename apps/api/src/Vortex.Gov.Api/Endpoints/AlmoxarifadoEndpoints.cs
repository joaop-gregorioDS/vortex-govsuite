using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Almoxarifado.Domain;
using Vortex.Gov.Almoxarifado.Services;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;

namespace Vortex.Gov.Api.Endpoints;

public static class AlmoxarifadoEndpoints
{
    public sealed record RegistrarEntradaRequest(
        Guid MaterialId,
        TipoMovimentoEstoque Tipo,
        DateOnly DataMovimento,
        decimal Quantidade,
        decimal ValorUnitario,
        string? DocumentoReferencia,
        string? Observacao);

    public sealed record RegistrarRequisicaoRequest(
        Guid MaterialId,
        DateOnly DataMovimento,
        decimal Quantidade,
        string CentroCusto,
        string? Observacao);

    public static IEndpointRouteBuilder MapAlmoxarifadoEndpoints(this IEndpointRouteBuilder app)
    {
        var alm = app.MapGroup("/api/almoxarifado")
            .WithTags("Almoxarifado")
            .RequireAuthorization();

        alm.MapGet("/locais", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Almoxarifados.AsNoTracking().OrderBy(a => a.Codigo).ToListAsync(ct)));

        alm.MapPost("/locais/{id:guid}/inventario/toggle", async (Guid id, GovDbContext db, CancellationToken ct) =>
        {
            var local = await db.Almoxarifados.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (local is null) return Results.NotFound();

            local.InventarioAberto = !local.InventarioAberto;
            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                local.Id,
                local.Nome,
                local.InventarioAberto,
                message = local.InventarioAberto
                    ? "Inventário aberto: movimentações de entrada/saída bloqueadas (TR 4.9.16)."
                    : "Inventário encerrado: movimentações liberadas."
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Almoxarife));

        alm.MapGet("/materiais", async (GovDbContext db, CancellationToken ct) =>
        {
            var list = await db.Materiais
                .AsNoTracking()
                .Include(m => m.Almoxarifado)
                .OrderBy(m => m.Codigo)
                .Select(m => new
                {
                    m.Id,
                    m.AlmoxarifadoId,
                    Almoxarifado = m.Almoxarifado!.Nome,
                    InventarioAberto = m.Almoxarifado.InventarioAberto,
                    m.Codigo,
                    m.Descricao,
                    m.Unidade,
                    m.LocalizacaoFisica,
                    m.EstoqueMinimo,
                    m.EstoqueMaximo,
                    m.QuantidadeAtual,
                    m.CustoMedioPonderado,
                    ValorTotalEstoque = Math.Round(m.QuantidadeAtual * m.CustoMedioPonderado, 2),
                    AbaixoDoMinimo = m.QuantidadeAtual <= m.EstoqueMinimo
                })
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        alm.MapPost("/entradas", async (
            RegistrarEntradaRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.Quantidade <= 0 || req.ValorUnitario <= 0)
                return Results.BadRequest(new { error = "Quantidade e valor unitário devem ser positivos." });

            var material = await db.Materiais.Include(m => m.Almoxarifado).FirstOrDefaultAsync(m => m.Id == req.MaterialId, ct);
            if (material is null) return Results.NotFound(new { error = "Material não encontrado." });

            if (material.Almoxarifado!.InventarioAberto)
                return Results.BadRequest(new { error = $"Movimentação bloqueada: inventário aberto no {material.Almoxarifado.Nome} (TR 4.9.16)." });

            var valorTotal = Math.Round(req.Quantidade * req.ValorUnitario, 2);

            // Integração contábil automática (TR 4.9.19): D Almoxarifado / C Fornecedores
            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataMovimento,
                "ALM_ENTRADA",
                $"Entrada no almoxarifado ({req.Quantidade} {material.Unidade} de {material.Descricao}) — Doc: {req.DocumentoReferencia ?? "S/N"}",
                req.DocumentoReferencia ?? $"ALM-ENT-{material.Codigo}",
                [
                    ("1.1.5.6.1.01.00", NaturezaPartida.Debito, valorTotal),
                    ("2.1.3.1.1.01.00", NaturezaPartida.Credito, valorTotal)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            material.CustoMedioPonderado = AlmoxarifadoRulesService.CalcularNovoCustoMedio(
                material.QuantidadeAtual, material.CustoMedioPonderado, req.Quantidade, req.ValorUnitario);
            material.QuantidadeAtual += req.Quantidade;

            db.MovimentosEstoque.Add(new MovimentoEstoque
            {
                AlmoxarifadoId = material.AlmoxarifadoId,
                MaterialId = material.Id,
                Tipo = req.Tipo,
                DataMovimento = req.DataMovimento,
                Quantidade = req.Quantidade,
                ValorUnitario = req.ValorUnitario,
                DocumentoReferencia = req.DocumentoReferencia?.Trim(),
                Observacao = req.Observacao?.Trim()
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                message = "Entrada registrada, custo médio recalculado e contabilizado.",
                novaQuantidade = material.QuantidadeAtual,
                novoCustoMedio = material.CustoMedioPonderado,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Almoxarife));

        alm.MapPost("/requisicoes", async (
            RegistrarRequisicaoRequest req,
            GovDbContext db,
            MotorContabilService motor,
            CancellationToken ct) =>
        {
            if (req.Quantidade <= 0) return Results.BadRequest(new { error = "Quantidade deve ser maior que zero." });

            var material = await db.Materiais.Include(m => m.Almoxarifado).FirstOrDefaultAsync(m => m.Id == req.MaterialId, ct);
            if (material is null) return Results.NotFound(new { error = "Material não encontrado." });

            if (material.Almoxarifado!.InventarioAberto)
                return Results.BadRequest(new { error = $"Movimentação bloqueada: inventário aberto no {material.Almoxarifado.Nome} (TR 4.9.16)." });

            if (req.Quantidade > material.QuantidadeAtual)
                return Results.BadRequest(new { error = $"Saldo insuficiente em estoque. Disponível: {material.QuantidadeAtual} {material.Unidade}." });

            var valorConsumo = Math.Round(req.Quantidade * material.CustoMedioPonderado, 2);

            // Integração contábil automática (TR 4.9.19): D VPD Consumo de Material / C Almoxarifado
            var (lanc, erro) = await motor.RegistrarLancamentoAsync(
                req.DataMovimento,
                "ALM_CONSUMO",
                $"Requisição de material ({req.Quantidade} {material.Unidade} de {material.Descricao}) — Centro de Custo: {req.CentroCusto}",
                $"REQ-{material.Codigo}-{req.DataMovimento:yyyyMMdd}",
                [
                    ("3.3.1.1.1.01.00", NaturezaPartida.Debito, valorConsumo),
                    ("1.1.5.6.1.01.00", NaturezaPartida.Credito, valorConsumo)
                ],
                ct: ct);

            if (erro is not null) return Results.BadRequest(new { error = erro });

            material.QuantidadeAtual -= req.Quantidade;
            db.MovimentosEstoque.Add(new MovimentoEstoque
            {
                AlmoxarifadoId = material.AlmoxarifadoId,
                MaterialId = material.Id,
                Tipo = TipoMovimentoEstoque.SaidaRequisicao,
                DataMovimento = req.DataMovimento,
                Quantidade = req.Quantidade,
                ValorUnitario = material.CustoMedioPonderado,
                CentroCusto = req.CentroCusto.Trim(),
                Observacao = req.Observacao?.Trim()
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new
            {
                message = "Requisição atendida, estoque baixado e consumo contabilizado.",
                saldoRestante = material.QuantidadeAtual,
                valorConsumo,
                numeroControleContabil = lanc!.NumeroControle
            });
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Almoxarife));

        alm.MapGet("/relatorios/curva-abc", async (GovDbContext db, CancellationToken ct) =>
        {
            var materiais = await db.Materiais.AsNoTracking().Where(m => m.IsActive).ToListAsync(ct);
            return Results.Ok(AlmoxarifadoRulesService.CalcularCurvaAbc(materiais));
        });

        return app;
    }
}
