using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Licitacoes.Domain;

namespace Vortex.Gov.Licitacoes.Services;

public sealed record ResultadoJulgamento(
    PropostaLicitante? MelhorProposta,
    IReadOnlyList<PropostaLicitante> EmpatesFictosMeEpp,
    string Resumo);

/// <summary>
/// Regras de negócio de Licitações (Lei 14.133/2021 e LC 123/2006 - TR 4.7.13, 4.7.16 e 4.7.32).
/// </summary>
public static class LicitacaoRulesService
{
    public static decimal CalcularPrecoMedio(IEnumerable<decimal> valoresCotados)
    {
        var lista = valoresCotados.Where(v => v > 0).ToList();
        return lista.Count == 0 ? 0m : Math.Round(lista.Average(), 2);
    }

    public static bool EhMeOuEpp(PorteEmpresa porte) =>
        porte is PorteEmpresa.Mei or PorteEmpresa.Me or PorteEmpresa.Epp;

    /// <summary>
    /// Julga propostas pelo menor preço global e identifica empate ficto de ME/EPP:
    /// - Pregão: até 5% acima da melhor proposta (quando a 1ª colocada não for ME/EPP)
    /// - Demais modalidades: até 10% acima da melhor proposta.
    /// </summary>
    public static ResultadoJulgamento JulgarPropostas(
        ModalidadeLicitacao modalidade,
        IReadOnlyList<PropostaLicitante> propostas)
    {
        var validas = propostas
            .Where(p => p.Classificada && p.ValorGlobalOfertado > 0)
            .OrderBy(p => p.ValorGlobalOfertado)
            .ToList();

        if (validas.Count == 0)
            return new ResultadoJulgamento(null, [], "Nenhuma proposta classificada.");

        var melhor = validas[0];
        var empates = new List<PropostaLicitante>();

        var melhorEhMeEpp = melhor.Credor is not null && EhMeOuEpp(melhor.Credor.Porte);
        if (!melhorEhMeEpp)
        {
            var margem = modalidade == ModalidadeLicitacao.PregaoEletronico ? 1.05m : 1.10m;
            var tetoEmpate = Math.Round(melhor.ValorGlobalOfertado * margem, 2);

            foreach (var p in validas.Skip(1))
            {
                if (p.Credor is not null && EhMeOuEpp(p.Credor.Porte) && p.ValorGlobalOfertado <= tetoEmpate)
                {
                    empates.Add(p);
                }
            }
        }

        var resumo = empates.Count > 0
            ? $"Menor proposta: {melhor.Credor?.RazaoSocial ?? melhor.CredorId.ToString()} (R$ {melhor.ValorGlobalOfertado:N2}). ALERTA LC 123/2006: {empates.Count} ME/EPP em empate ficto!"
            : $"Menor proposta vencedora: {melhor.Credor?.RazaoSocial ?? melhor.CredorId.ToString()} (R$ {melhor.ValorGlobalOfertado:N2}). Sem empate ficto ME/EPP.";

        return new ResultadoJulgamento(melhor, empates, resumo);
    }

    public static (bool Permitido, string? Erro) ValidarSaldoContratacao(ProcessoLicitatorio processo, decimal valorNovoContrato)
    {
        if (processo.Status != StatusProcessoLicitatorio.Homologado)
            return (false, "Somente processos homologados podem gerar contratos.");
        if (valorNovoContrato <= 0)
            return (false, "Valor do contrato deve ser maior que zero.");
        if (valorNovoContrato > processo.SaldoAContratar)
            return (false, $"Valor (R$ {valorNovoContrato:N2}) excede o saldo disponível da licitação (R$ {processo.SaldoAContratar:N2}) — TR 4.7.11.1.");
        return (true, null);
    }

    public static (bool Permitido, string? Erro) ValidarSaldoEmpenhoContrato(Contrato contrato, decimal valorEmpenho)
    {
        if (contrato.Status != StatusContrato.Vigente)
            return (false, "Contrato não está vigente.");
        if (valorEmpenho <= 0)
            return (false, "Valor do empenho deve ser positivo.");
        if (valorEmpenho > contrato.SaldoAEmpenhar)
            return (false, $"Valor (R$ {valorEmpenho:N2}) excede o saldo a empenhar do contrato (R$ {contrato.SaldoAEmpenhar:N2}) — TR 4.7.10.2.");
        return (true, null);
    }
}
