using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Cadastros.Domain;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Pagination;
using Vortex.Gov.SharedKernel.Validation;

namespace Vortex.Gov.Api.Endpoints;

public static class CadastrosEndpoints
{
    public sealed record CreateCredorRequest(
        TipoPessoa TipoPessoa,
        string Documento,
        string RazaoSocial,
        string? NomeFantasia,
        PorteEmpresa Porte,
        string? CnaePrincipal,
        string? Email,
        string? Telefone,
        string? Municipio,
        string? Uf);

    public static IEndpointRouteBuilder MapCadastrosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cadastros")
            .WithTags("Cadastros Comuns")
            .RequireAuthorization();

        group.MapGet("/entidade", async (GovDbContext db, CancellationToken ct) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(e => e.IsActive, ct);
            return entidade is null ? Results.NotFound() : Results.Ok(entidade);
        });

        group.MapGet("/orgaos", async (GovDbContext db, CancellationToken ct) =>
        {
            var orgaos = await db.Orgaos
                .AsNoTracking()
                .Include(o => o.Unidades)
                .OrderBy(o => o.Codigo)
                .Select(o => new
                {
                    o.Id,
                    o.Codigo,
                    o.Nome,
                    o.Sigla,
                    o.IsActive,
                    Unidades = o.Unidades.OrderBy(u => u.Codigo).Select(u => new
                    {
                        u.Id,
                        u.Codigo,
                        u.Nome,
                        u.OrdenadorNome
                    })
                })
                .ToListAsync(ct);
            return Results.Ok(orgaos);
        });

        group.MapGet("/fontes-recurso", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.FontesRecurso.AsNoTracking().OrderBy(f => f.Codigo).ToListAsync(ct)));

        group.MapGet("/naturezas-despesa", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.NaturezasDespesa.AsNoTracking().OrderBy(n => n.Codigo).ToListAsync(ct)));

        group.MapGet("/naturezas-receita", async (GovDbContext db, CancellationToken ct) =>
            Results.Ok(await db.NaturezasReceita.AsNoTracking().OrderBy(n => n.Codigo).ToListAsync(ct)));

        group.MapGet("/pcasp", async (GovDbContext db, string? busca, bool? apenasAnaliticas, CancellationToken ct) =>
        {
            var query = db.ContasContabeis.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(c => c.Codigo.Contains(busca) || EF.Functions.ILike(c.Titulo, $"%{busca}%"));
            if (apenasAnaliticas == true)
                query = query.Where(c => c.Analitica);

            return Results.Ok(await query.OrderBy(c => c.Codigo).ToListAsync(ct));
        });

        group.MapGet("/credores", async (
            GovDbContext db,
            string? busca,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.Credores.AsNoTracking().Where(c => c.IsActive);
            if (!string.IsNullOrWhiteSpace(busca))
            {
                var digits = DocumentoValidator.ApenasDigitos(busca);
                query = query.Where(c =>
                    EF.Functions.ILike(c.RazaoSocial, $"%{busca}%") ||
                    (c.NomeFantasia != null && EF.Functions.ILike(c.NomeFantasia, $"%{busca}%")) ||
                    (!string.IsNullOrEmpty(digits) && c.Documento.Contains(digits)));
            }

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderBy(c => c.RazaoSocial)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return Results.Ok(new PagedResult<Credor>(items, page, pageSize, total));
        });

        group.MapPost("/credores", async (
            CreateCredorRequest request,
            GovDbContext db,
            CancellationToken ct) =>
        {
            var doc = DocumentoValidator.ApenasDigitos(request.Documento);
            var valido = request.TipoPessoa == TipoPessoa.Fisica
                ? DocumentoValidator.CpfValido(doc)
                : DocumentoValidator.CnpjValido(doc);

            if (!valido)
                return Results.BadRequest(new { error = request.TipoPessoa == TipoPessoa.Fisica ? "CPF inválido." : "CNPJ inválido." });

            if (await db.Credores.AnyAsync(c => c.Documento == doc, ct))
                return Results.Conflict(new { error = "Já existe credor/fornecedor cadastrado com este documento." });

            var credor = new Credor
            {
                TipoPessoa = request.TipoPessoa,
                Documento = doc,
                RazaoSocial = request.RazaoSocial.Trim(),
                NomeFantasia = request.NomeFantasia?.Trim(),
                Porte = request.Porte,
                CnaePrincipal = request.CnaePrincipal?.Trim(),
                Email = request.Email?.Trim(),
                Telefone = request.Telefone?.Trim(),
                Municipio = request.Municipio?.Trim(),
                Uf = request.Uf?.Trim().ToUpperInvariant()
            };

            db.Credores.Add(credor);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/cadastros/credores/{credor.Id}", credor);
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.Contador, GovRoles.Pregoeiro, GovRoles.Almoxarife));

        // Dashboard resumo inicial da Fase 0
        app.MapGet("/api/dashboard/resumo", async (GovDbContext db, CancellationToken ct) =>
        {
            var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
            return Results.Ok(new
            {
                sistema = SistemaInfo.NomeSistema,
                desenvolvedor = SistemaInfo.Desenvolvedor,
                versao = SistemaInfo.Versao,
                rodapeSiafic = SistemaInfo.RodapeSiafic,
                entidade = entidade?.NomeFantasia ?? "Prefeitura Municipal de Pacajus/CE",
                exercicio = entidade?.ExercicioAtual ?? 2026,
                contadores = new
                {
                    orgaos = await db.Orgaos.CountAsync(ct),
                    unidadesOrcamentarias = await db.UnidadesOrcamentarias.CountAsync(ct),
                    credores = await db.Credores.CountAsync(ct),
                    contasPcasp = await db.ContasContabeis.CountAsync(ct),
                    fontesRecurso = await db.FontesRecurso.CountAsync(ct),
                    usuariosAtivos = await db.Users.CountAsync(u => u.Ativo, ct),
                    eventosAuditoria = await db.AuditLogs.CountAsync(ct)
                }
            });
        }).RequireAuthorization().WithTags("Dashboard");

        return app;
    }
}
