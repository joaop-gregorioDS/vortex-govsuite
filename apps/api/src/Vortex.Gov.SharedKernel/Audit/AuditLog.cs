namespace Vortex.Gov.SharedKernel.Audit;

/// <summary>
/// Registro de auditoria obrigatório pelo SIAFIC (Decreto 10.540/2020, art. 12 e art. 14 §2º - TR 4.3.4.9).
/// Registra CPF do usuário, operação realizada, data/hora e snapshot antes/depois.
/// </summary>
public sealed class AuditLog
{
    public long Id { get; set; }
    public required string UserCpf { get; set; }
    public string? UserName { get; set; }
    public required string EntityName { get; set; }
    public required string EntityId { get; set; }
    public required string Operation { get; set; } // INSERT, UPDATE, DELETE, LOGIN, ACCESS_CHANGE
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
}
