using System.Globalization;
using System.Text.RegularExpressions;

namespace Vortex.Gov.Contabilidade.Services;

public sealed record OfxTransaction(
    string FitId,
    DateOnly Data,
    decimal Valor,
    string Tipo, // "C" ou "D"
    string Historico);

/// <summary>
/// Parser simplificado de arquivos bancários .OFX para conciliação automática (TR 4.4.27 e 4.4.28).
/// </summary>
public static partial class OfxParser
{
    [GeneratedRegex(@"<STMTTRN>(.*?)</STMTTRN>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex TransactionBlockRegex();

    public static IReadOnlyList<OfxTransaction> Parse(string ofxContent)
    {
        var results = new List<OfxTransaction>();
        if (string.IsNullOrWhiteSpace(ofxContent)) return results;

        foreach (Match match in TransactionBlockRegex().Matches(ofxContent))
        {
            var block = match.Groups[1].Value;
            var fitId = ExtractTag(block, "FITID") ?? Guid.NewGuid().ToString("N")[..12];
            var dtRaw = ExtractTag(block, "DTPOSTED");
            var amtRaw = ExtractTag(block, "TRNAMT");
            var memo = ExtractTag(block, "MEMO") ?? ExtractTag(block, "NAME") ?? "Movimento Bancário OFX";

            if (string.IsNullOrWhiteSpace(amtRaw)) continue;
            if (!decimal.TryParse(amtRaw.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var amt))
                continue;

            var data = ParseOfxDate(dtRaw);
            var tipo = amt >= 0 ? "C" : "D";
            results.Add(new OfxTransaction(fitId, data, Math.Abs(amt), tipo, memo.Trim()));
        }

        return results;
    }

    private static string? ExtractTag(string block, string tag)
    {
        var m = Regex.Match(block, $@"<{tag}>([^<\r\n]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static DateOnly ParseOfxDate(string? raw)
    {
        if (!string.IsNullOrWhiteSpace(raw) && raw.Length >= 8 &&
            int.TryParse(raw[..4], out var y) &&
            int.TryParse(raw[4..6], out var mo) &&
            int.TryParse(raw[6..8], out var d))
        {
            try { return new DateOnly(y, mo, d); } catch { }
        }
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
