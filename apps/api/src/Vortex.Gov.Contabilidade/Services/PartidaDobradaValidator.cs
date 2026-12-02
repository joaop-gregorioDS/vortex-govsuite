using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Contabilidade.Domain;

namespace Vortex.Gov.Contabilidade.Services;

public sealed record PartidaInput(ContaContabil Conta, NaturezaPartida Natureza, decimal Valor);

/// <summary>
/// Valida partidas dobradas e restrição de contas analíticas (SIAFIC art. 4º §§1º e 4º).
/// </summary>
public static class PartidaDobradaValidator
{
    public static (bool Valido, string? Erro) Validar(IReadOnlyCollection<PartidaInput> partidas)
    {
        if (partidas.Count < 2)
            return (false, "Um lançamento contábil deve possuir ao menos uma partida a débito e uma a crédito (SIAFIC art. 4º §1º, I).");

        foreach (var p in partidas)
        {
            if (p.Valor <= 0)
                return (false, $"O valor da partida na conta {p.Conta.Codigo} deve ser maior que zero.");

            if (!p.Conta.Analitica)
                return (false, $"A conta {p.Conta.Codigo} ({p.Conta.Titulo}) é sintética. O SIAFIC permite lançamentos apenas em contas analíticas (art. 4º §4º).");
        }

        var totalDebito = partidas.Where(p => p.Natureza == NaturezaPartida.Debito).Sum(p => p.Valor);
        var totalCredito = partidas.Where(p => p.Natureza == NaturezaPartida.Credito).Sum(p => p.Valor);

        if (totalDebito <= 0 || totalCredito <= 0)
            return (false, "O lançamento deve conter valores positivos tanto a débito quanto a crédito.");

        if (totalDebito != totalCredito)
            return (false, $"Partidas dobradas desbalanceadas: Débito ({totalDebito:N2}) ≠ Crédito ({totalCredito:N2}).");

        return (true, null);
    }
}
