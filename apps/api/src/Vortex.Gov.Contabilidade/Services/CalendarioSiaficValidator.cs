namespace Vortex.Gov.Contabilidade.Services;

/// <summary>
/// Regras de fechamento e bloqueio temporal do SIAFIC (Decreto 10.540/2020, art. 6º - TR 4.3.2.13 a 4.3.2.18):
/// - I: até o dia 25 do mês subsequente para balancetes mensais;
/// - II: até 30 de janeiro para atos de gestão orçamentária/financeira do exercício anterior;
/// - III: até o último dia de fevereiro para ajustes anuais de demonstrações contábeis.
/// </summary>
public static class CalendarioSiaficValidator
{
    public static (bool Permitido, string? MotivoBloqueio) ValidarDataLancamento(
        DateOnly dataFato,
        DateOnly dataAtual,
        bool ehAjusteAnual = false)
    {
        if (dataFato > dataAtual)
            return (false, $"Data do lançamento ({dataFato:dd/MM/yyyy}) não pode ser futura em relação a {dataAtual:dd/MM/yyyy}.");

        // Mesmo mês ou mês corrente: sempre permitido
        if (dataFato.Year == dataAtual.Year && dataFato.Month == dataAtual.Month)
            return (true, null);

        // Exercício anterior (dezembro ou ajustes anuais)
        if (dataFato.Year == dataAtual.Year - 1)
        {
            if (ehAjusteAnual)
            {
                var ultimoDiaFev = new DateOnly(dataAtual.Year, 2, DateTime.DaysInMonth(dataAtual.Year, 2));
                if (dataAtual <= ultimoDiaFev)
                    return (true, null);

                return (false, $"Período de ajustes anuais do exercício {dataFato.Year} encerrado em {ultimoDiaFev:dd/MM/yyyy} (SIAFIC art. 6º, III).");
            }

            if (dataFato.Month == 12)
            {
                var limiteJan = new DateOnly(dataAtual.Year, 1, 30);
                if (dataAtual <= limiteJan)
                    return (true, null);

                return (false, $"Período de execução orçamentária/financeira de {dataFato.Year} encerrado em {limiteJan:dd/MM/yyyy} (SIAFIC art. 6º, II).");
            }

            return (false, $"Competência {dataFato:MM/yyyy} já encerrada pelo calendário SIAFIC (art. 6º, I).");
        }

        if (dataFato.Year < dataAtual.Year - 1)
            return (false, $"Exercício {dataFato.Year} definitivamente encerrado (SIAFIC art. 6º).");

        // Mesmo ano, mês anterior: permitido até o dia 25 do mês imediatamente subsequente
        var mesSubsequente = new DateOnly(dataFato.Year, dataFato.Month, 1).AddMonths(1);
        var limiteMensal = new DateOnly(mesSubsequente.Year, mesSubsequente.Month, 25);

        if (dataAtual <= limiteMensal)
            return (true, null);

        return (false, $"Competência {dataFato:MM/yyyy} bloqueada após {limiteMensal:dd/MM/yyyy} (SIAFIC art. 6º, I).");
    }
}
