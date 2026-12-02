namespace Vortex.Gov.SharedKernel.Domain;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? CreatedByCpf { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedByCpf { get; set; }
}

public interface ISoftDeletable
{
    bool IsActive { get; set; }
}

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
}

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Cpf { get; }
    string? Nome { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
}
