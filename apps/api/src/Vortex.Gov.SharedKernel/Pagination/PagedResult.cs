namespace Vortex.Gov.SharedKernel.Pagination;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public static class SistemaInfo
{
    public const string NomeSistema = "Vortex GovSuite";
    public const string Desenvolvedor = "Vortex Tecnologia";
    public const string Versao = "0.1.0-poc";

    /// <summary>
    /// Identificação obrigatória em documentos contábeis (SIAFIC art. 9º, III - TR 4.3.4.3).
    /// </summary>
    public static string RodapeSiafic => $"{NomeSistema} v{Versao} — Desenvolvido por {Desenvolvedor}";
}
