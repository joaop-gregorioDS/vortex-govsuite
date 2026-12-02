using Vortex.Gov.Patrimonio.Domain;

namespace Vortex.Gov.Patrimonio.Services;

/// <summary>
/// Regras de cálculo patrimonial: depreciação linear respeitando valor residual e impairment (TR 4.8.4, 4.8.29 e 4.8.49).
/// </summary>
public static class PatrimonioRulesService
{
    public static decimal CalcularQuotaDepreciacaoMensal(BemPatrimonial bem)
    {
        if (!bem.SofreDepreciacao || bem.Status == StatusBemPatrimonial.Baixado || bem.VidaUtilMeses <= 0)
            return 0m;

        var valorDepreciavel = bem.ValorAquisicao - bem.ValorResidual - bem.ImpairmentAcumulado;
        if (valorDepreciavel <= bem.DepreciacaoAcumulada)
            return 0m;

        var quotaMensal = Math.Round((bem.ValorAquisicao - bem.ValorResidual) / bem.VidaUtilMeses, 2);
        var restante = valorDepreciavel - bem.DepreciacaoAcumulada;
        return Math.Min(quotaMensal, restante);
    }

    public static decimal CalcularPerdaImpairment(BemPatrimonial bem, decimal valorRecuperavel)
    {
        if (valorRecuperavel < 0) return 0m;
        var liquidoAtual = bem.ValorLiquidoContabil;
        return valorRecuperavel < liquidoAtual ? Math.Round(liquidoAtual - valorRecuperavel, 2) : 0m;
    }
}
