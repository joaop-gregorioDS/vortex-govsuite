using Vortex.Gov.Almoxarifado.Domain;

namespace Vortex.Gov.Almoxarifado.Services;

public sealed record CurvaAbcItem(
    Guid MaterialId,
    string Codigo,
    string Descricao,
    decimal QuantidadeAtual,
    decimal CustoMedio,
    decimal ValorTotal,
    decimal PercentualValor,
    decimal PercentualAcumulado,
    string ClasseAbc);

/// <summary>
/// Regras de cálculo do Almoxarifado: Custo Médio Ponderado e Curva ABC (TR 4.9.12 e 4.9.21).
/// </summary>
public static class AlmoxarifadoRulesService
{
    public static decimal CalcularNovoCustoMedio(
        decimal qtdAtual,
        decimal custoAtual,
        decimal qtdEntrada,
        decimal valorUnitarioEntrada)
    {
        var novaQtd = qtdAtual + qtdEntrada;
        if (novaQtd <= 0) return 0m;
        var valorTotal = (qtdAtual * custoAtual) + (qtdEntrada * valorUnitarioEntrada);
        return Math.Round(valorTotal / novaQtd, 4);
    }

    public static IReadOnlyList<CurvaAbcItem> CalcularCurvaAbc(IEnumerable<Material> materiais)
    {
        var ordenados = materiais
            .Where(m => m.ValorTotalEstoque > 0)
            .OrderByDescending(m => m.ValorTotalEstoque)
            .ToList();

        var totalGeral = ordenados.Sum(m => m.ValorTotalEstoque);
        if (totalGeral <= 0) return [];

        var resultado = new List<CurvaAbcItem>(ordenados.Count);
        decimal acumulado = 0m;

        foreach (var m in ordenados)
        {
            var perc = Math.Round(m.ValorTotalEstoque / totalGeral * 100m, 2);
            var classe = acumulado < 80m ? "A" : acumulado < 95m ? "B" : "C";
            acumulado = Math.Min(100m, Math.Round(acumulado + perc, 2));

            resultado.Add(new CurvaAbcItem(
                m.Id,
                m.Codigo,
                m.Descricao,
                m.QuantidadeAtual,
                m.CustoMedioPonderado,
                m.ValorTotalEstoque,
                perc,
                acumulado,
                classe));
        }

        return resultado;
    }
}
