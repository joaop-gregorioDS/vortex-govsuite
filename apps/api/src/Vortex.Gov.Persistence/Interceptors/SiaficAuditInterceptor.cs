using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Vortex.Gov.SharedKernel.Audit;
using Vortex.Gov.SharedKernel.Domain;

namespace Vortex.Gov.Persistence.Interceptors;

/// <summary>
/// Interceptor EF Core que grava automaticamente a trilha de auditoria SIAFIC
/// (CPF do usuário, operação, data/hora, valores antes e depois - TR 4.3.4.9).
/// </summary>
public sealed class SiaficAuditInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAudit(DbContext? context)
    {
        if (context is null) return;

        var now = DateTimeOffset.UtcNow;
        var cpf = currentUser.Cpf ?? "00000000000";
        var nome = currentUser.Nome ?? "SISTEMA";

        var auditEntries = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || entry.State is EntityState.Detached or EntityState.Unchanged)
                continue;

            if (entry.Entity is Entity baseEntity)
            {
                if (entry.State == EntityState.Added)
                {
                    baseEntity.CreatedAt = now;
                    baseEntity.CreatedByCpf = cpf;
                }
                else if (entry.State == EntityState.Modified)
                {
                    baseEntity.UpdatedAt = now;
                    baseEntity.UpdatedByCpf = cpf;
                }
            }

            var entityName = entry.Metadata.ClrType.Name;
            var keyProp = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
            var entityId = keyProp?.CurrentValue?.ToString() ?? string.Empty;

            var operation = entry.State switch
            {
                EntityState.Added => "INSERT",
                EntityState.Modified => "UPDATE",
                EntityState.Deleted => "DELETE",
                _ => "OTHER"
            };

            string? oldJson = null;
            string? newJson = null;

            if (entry.State == EntityState.Added)
            {
                var newValues = entry.Properties
                    .Where(p => !IsSensitive(p.Metadata.Name))
                    .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                newJson = JsonSerializer.Serialize(newValues, JsonOptions);
            }
            else if (entry.State == EntityState.Modified)
            {
                var oldValues = new Dictionary<string, object?>();
                var newValues = new Dictionary<string, object?>();
                foreach (var prop in entry.Properties.Where(p => p.IsModified && !IsSensitive(p.Metadata.Name)))
                {
                    oldValues[prop.Metadata.Name] = prop.OriginalValue;
                    newValues[prop.Metadata.Name] = prop.CurrentValue;
                }
                if (oldValues.Count > 0)
                {
                    oldJson = JsonSerializer.Serialize(oldValues, JsonOptions);
                    newJson = JsonSerializer.Serialize(newValues, JsonOptions);
                }
            }
            else if (entry.State == EntityState.Deleted)
            {
                var oldValues = entry.Properties
                    .Where(p => !IsSensitive(p.Metadata.Name))
                    .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                oldJson = JsonSerializer.Serialize(oldValues, JsonOptions);
            }

            auditEntries.Add(new AuditLog
            {
                UserCpf = cpf,
                UserName = nome,
                EntityName = entityName,
                EntityId = entityId,
                Operation = operation,
                OccurredAt = now,
                OldValuesJson = oldJson,
                NewValuesJson = newJson
            });
        }

        if (auditEntries.Count > 0)
        {
            context.Set<AuditLog>().AddRange(auditEntries);
        }
    }

    private static bool IsSensitive(string propertyName) =>
        propertyName.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
        propertyName.Contains("SecurityStamp", StringComparison.OrdinalIgnoreCase) ||
        propertyName.Contains("ConcurrencyStamp", StringComparison.OrdinalIgnoreCase);
}
