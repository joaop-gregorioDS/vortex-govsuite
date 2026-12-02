using System.Text.RegularExpressions;

namespace Vortex.Gov.SharedKernel.Validation;

public static partial class DocumentoValidator
{
    [GeneratedRegex(@"[^\d]")]
    private static partial Regex OnlyDigitsRegex();

    public static string ApenasDigitos(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? string.Empty : OnlyDigitsRegex().Replace(valor, string.Empty);

    public static bool CpfValido(string? cpf)
    {
        var digits = ApenasDigitos(cpf);
        if (digits.Length != 11) return false;
        if (digits.Distinct().Count() == 1) return false;

        int sum1 = 0;
        for (int i = 0; i < 9; i++) sum1 += (digits[i] - '0') * (10 - i);
        int rem1 = sum1 % 11;
        int d1 = rem1 < 2 ? 0 : 11 - rem1;
        if (digits[9] - '0' != d1) return false;

        int sum2 = 0;
        for (int i = 0; i < 10; i++) sum2 += (digits[i] - '0') * (11 - i);
        int rem2 = sum2 % 11;
        int d2 = rem2 < 2 ? 0 : 11 - rem2;
        return digits[10] - '0' == d2;
    }

    public static bool CnpjValido(string? cnpj)
    {
        var digits = ApenasDigitos(cnpj);
        if (digits.Length != 14) return false;
        if (digits.Distinct().Count() == 1) return false;

        int[] w1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum1 = 0;
        for (int i = 0; i < 12; i++) sum1 += (digits[i] - '0') * w1[i];
        int rem1 = sum1 % 11;
        int d1 = rem1 < 2 ? 0 : 11 - rem1;
        if (digits[12] - '0' != d1) return false;

        int[] w2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum2 = 0;
        for (int i = 0; i < 13; i++) sum2 += (digits[i] - '0') * w2[i];
        int rem2 = sum2 % 11;
        int d2 = rem2 < 2 ? 0 : 11 - rem2;
        return digits[13] - '0' == d2;
    }

    /// <summary>
    /// Mascara CPF para exibição pública conforme LGPD (TR 4.3.3.4): ***.123.456-**
    /// </summary>
    public static string MascararCpfLgpd(string? cpf)
    {
        var d = ApenasDigitos(cpf);
        if (d.Length != 11) return "***.***.***-**";
        return $"***.{d[3..6]}.{d[6..9]}-**";
    }
}
