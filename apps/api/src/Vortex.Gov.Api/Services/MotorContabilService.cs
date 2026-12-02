using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Contabilidade.Domain;
using Vortex.Gov.Contabilidade.Services;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;

namespace Vortex.Gov.Api.Services;

public sealed class MotorContabilService(GovDbContext db)
{
    public async Task<(LancamentoContabil? Lancamento, string? Erro)> RegistrarLancamentoAsync(
        DateOnly dataLancamento,
        string eventoCodigo,
        string historico,
        string? documentoSuporte,
        IReadOnlyList<(string CodigoPcasp, NaturezaPartida Natureza, decimal Valor)> itens,
        bool ehEstorno = false,
        Guid? lancamentoEstornadoId = null,
        CancellationToken ct = default)
    {
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var (permitido, motivoBloqueio) = CalendarioSiaficValidator.ValidarDataLancamento(dataLancamento, hoje);
        if (!permitido)
            return (null, motivoBloqueio);

        var codigos = itens.Select(i => i.CodigoPcasp).Distinct().ToArray();
        var contas = await db.ContasContabeis
            .Where(c => codigos.Contains(c.Codigo))
            .ToDictionaryAsync(c => c.Codigo, ct);

        var inputs = new List<PartidaInput>(itens.Count);
        foreach (var item in itens)
        {
            if (!contas.TryGetValue(item.CodigoPcasp, out var conta))
                return (null, $"Conta PCASP '{item.CodigoPcasp}' não encontrada no plano de contas.");

            inputs.Add(new PartidaInput(conta, item.Natureza, item.Valor));
        }

        var (valido, erroPartidas) = PartidaDobradaValidator.Validar(inputs);
        if (!valido)
            return (null, erroPartidas);

        var exercicio = dataLancamento.Year;
        var baseSeq = exercicio * 1_000_000L;
        var maxSeq = await db.LancamentosContabeis
            .Where(l => l.Exercicio == exercicio)
            .MaxAsync(l => (long?)l.NumeroControle, ct) ?? baseSeq;

        var lancamento = new LancamentoContabil
        {
            Exercicio = exercicio,
            NumeroControle = maxSeq + 1,
            DataLancamento = dataLancamento,
            EventoCodigo = eventoCodigo,
            Historico = historico.Trim(),
            DocumentoSuporte = documentoSuporte?.Trim(),
            SistemaIdentificacao = SistemaInfo.RodapeSiafic,
            EhEstorno = ehEstorno,
            LancamentoEstornadoId = lancamentoEstornadoId,
            Partidas = inputs.Select(p => new PartidaContabil
            {
                ContaContabilId = p.Conta.Id,
                Natureza = p.Natureza,
                Valor = p.Valor
            }).ToList()
        };

        db.LancamentosContabeis.Add(lancamento);
        return (lancamento, null);
    }

    public async Task<(LancamentoContabil? Estorno, string? Erro)> EstornarLancamentoAsync(
        Guid lancamentoId,
        DateOnly dataEstorno,
        string motivo,
        CancellationToken ct = default)
    {
        var original = await db.LancamentosContabeis
            .Include(l => l.Partidas)
            .ThenInclude(p => p.ContaContabil)
            .FirstOrDefaultAsync(l => l.Id == lancamentoId, ct);

        if (original is null)
            return (null, "Lançamento contábil não encontrado.");

        if (original.EhEstorno)
            return (null, "Não é permitido estornar um lançamento que já é um estorno.");

        var jaEstornado = await db.LancamentosContabeis.AnyAsync(l => l.LancamentoEstornadoId == lancamentoId, ct);
        if (jaEstornado)
            return (null, $"O lançamento #{original.NumeroControle} já foi estornado anteriormente.");

        var partidasInvertidas = original.Partidas.Select(p => (
            p.ContaContabil!.Codigo,
            p.Natureza == NaturezaPartida.Debito ? NaturezaPartida.Credito : NaturezaPartida.Debito,
            p.Valor
        )).ToList();

        return await RegistrarLancamentoAsync(
            dataEstorno,
            "ESTORNO",
            $"Estorno do lançamento #{original.NumeroControle}: {motivo}",
            original.DocumentoSuporte,
            partidasInvertidas,
            ehEstorno: true,
            lancamentoEstornadoId: original.Id,
            ct: ct);
    }
}
