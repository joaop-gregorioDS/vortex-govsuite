using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;

namespace Vortex.Gov.Api.Endpoints;

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auditoria")
            .WithTags("Auditoria SIAFIC")
            .RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.ControleInterno, GovRoles.Contador));

        group.MapGet("/logs", async (
            GovDbContext db,
            string? cpf,
            string? entidade,
            string? operacao,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.AuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(cpf))
                query = query.Where(l => l.UserCpf == cpf);
            if (!string.IsNullOrWhiteSpace(entidade))
                query = query.Where(l => l.EntityName.Contains(entidade));
            if (!string.IsNullOrWhiteSpace(operacao))
                query = query.Where(l => l.Operation == operacao);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(l => l.OccurredAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return Results.Ok(new PagedResult<object>(items, page, pageSize, total));
        });

        group.MapGet("/acessos", async (
            GovDbContext db,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.AccessHistories.AsNoTracking();
            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(a => a.OccurredAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return Results.Ok(new PagedResult<object>(items, page, pageSize, total));
        });

        return app;
    }
}
