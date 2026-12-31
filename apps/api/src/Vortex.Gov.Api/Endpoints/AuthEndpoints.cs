using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.SharedKernel.Audit;
using Vortex.Gov.SharedKernel.Domain;
using Vortex.Gov.SharedKernel.Validation;

namespace Vortex.Gov.Api.Endpoints;

public static class AuthEndpoints
{
    public sealed record LoginRequest(string Cpf, string Password);

    public sealed record MfaRequest(string MfaToken, string Code);

    public sealed record MfaChallenge(bool MfaRequired, string MfaToken, string DemoCode);

    public sealed record LoginResponse(
        string AccessToken,
        DateTimeOffset ExpiresAt,
        UserProfileDto User);

    public sealed record UserProfileDto(
        Guid Id,
        string Cpf,
        string NomeCompleto,
        string? Email,
        string? Cargo,
        string? Secretaria,
        bool Ativo,
        IReadOnlyList<string> Roles);

    public sealed record CreateUserRequest(
        string Cpf,
        string NomeCompleto,
        string Email,
        string Password,
        string? Cargo,
        string? Secretaria,
        string[] Roles);

    public sealed record ToggleUserStatusRequest(bool Ativo, string? Motivo);

    private static IResult Locked() => Results.Json(
        new { error = "Conta bloqueada por tentativas inválidas. Tente novamente em alguns minutos." }, statusCode: StatusCodes.Status423Locked);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Autenticação e Acessos (SIAFIC)");

        group.MapPost("/login", async (
            LoginRequest request,
            UserManager<ApplicationUser> userManager,
            JwtTokenService jwtService) =>
        {
            var cpf = DocumentoValidator.ApenasDigitos(request.Cpf);
            if (!DocumentoValidator.CpfValido(cpf))
                return Results.BadRequest(new { error = "CPF inválido. O SIAFIC exige autenticação por CPF válido." });

            var user = await userManager.Users.FirstOrDefaultAsync(u => u.Cpf == cpf);
            if (user is null || !user.Ativo)
                return Results.Unauthorized();
            if (await userManager.IsLockedOutAsync(user))
                return Locked();

            if (!await userManager.CheckPasswordAsync(user, request.Password))
            {
                await userManager.AccessFailedAsync(user);
                return Results.Unauthorized();
            }

            // Demonstração: não há aplicativo autenticador, então o código atual volta junto para ser mostrado na tela.
            // As tentativas erradas só zeram depois do código, para que ele não seja adivinhado repetindo a senha.
            return Results.Ok(new MfaChallenge(true, jwtService.IssueChallenge(user.Id), Totp.Code(jwtService.MfaKey(user.Id), DateTimeOffset.UtcNow)));
        }).AllowAnonymous();

        group.MapPost("/mfa", async (
            MfaRequest request,
            UserManager<ApplicationUser> userManager,
            JwtTokenService jwtService,
            GovDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var id = await jwtService.ChallengeUserIdAsync(request.MfaToken ?? string.Empty);
            var user = id is null ? null : await userManager.FindByIdAsync(id.Value.ToString());
            if (user is null || !user.Ativo)
                return Results.Json(new { error = "Verificação expirada. Entre novamente." }, statusCode: StatusCodes.Status401Unauthorized);
            if (await userManager.IsLockedOutAsync(user))
                return Locked();
            if (!Totp.Verify(jwtService.MfaKey(user.Id), (request.Code ?? string.Empty).Trim(), DateTimeOffset.UtcNow))
            {
                await userManager.AccessFailedAsync(user);
                return Results.Json(new { error = "Código de verificação inválido." }, statusCode: StatusCodes.Status401Unauthorized);
            }

            await userManager.ResetAccessFailedCountAsync(user);
            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            var (token, expiresAt) = jwtService.GenerateToken(user, roles);

            user.LastLoginAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);

            db.AuditLogs.Add(new AuditLog
            {
                UserCpf = user.Cpf,
                UserName = user.NomeCompleto,
                EntityName = nameof(ApplicationUser),
                EntityId = user.Id.ToString(),
                Operation = "LOGIN",
                OccurredAt = DateTimeOffset.UtcNow,
                IpAddress = httpContext.Connection.RemoteIpAddress?.ToString()
            });
            await db.SaveChangesAsync(ct);

            var profile = new UserProfileDto(
                user.Id, user.Cpf, user.NomeCompleto, user.Email, user.Cargo, user.Secretaria, user.Ativo, roles);
            return Results.Ok(new LoginResponse(token, expiresAt, profile));
        }).AllowAnonymous();

        group.MapGet("/me", async (
            ICurrentUser currentUser,
            UserManager<ApplicationUser> userManager) =>
        {
            if (currentUser.UserId is null) return Results.Unauthorized();
            var user = await userManager.FindByIdAsync(currentUser.UserId.Value.ToString());
            if (user is null) return Results.Unauthorized();

            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            return Results.Ok(new UserProfileDto(
                user.Id, user.Cpf, user.NomeCompleto, user.Email, user.Cargo, user.Secretaria, user.Ativo, roles));
        }).RequireAuthorization();

        group.MapGet("/roles", () =>
            Results.Ok(GovRoles.All.Select(kv => new { name = kv.Key, descricao = kv.Value })))
            .RequireAuthorization();

        group.MapGet("/users", async (
            UserManager<ApplicationUser> userManager,
            CancellationToken ct) =>
        {
            var users = await userManager.Users.OrderBy(u => u.NomeCompleto).ToListAsync(ct);
            var list = new List<UserProfileDto>(users.Count);
            foreach (var u in users)
            {
                var roles = (await userManager.GetRolesAsync(u)).ToArray();
                list.Add(new UserProfileDto(u.Id, u.Cpf, u.NomeCompleto, u.Email, u.Cargo, u.Secretaria, u.Ativo, roles));
            }
            return Results.Ok(list);
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin, GovRoles.ControleInterno));

        group.MapPost("/users", async (
            CreateUserRequest request,
            UserManager<ApplicationUser> userManager,
            GovDbContext db,
            ICurrentUser currentUser,
            CancellationToken ct) =>
        {
            var cpf = DocumentoValidator.ApenasDigitos(request.Cpf);
            if (!DocumentoValidator.CpfValido(cpf))
                return Results.BadRequest(new { error = "CPF inválido. Não é permitido criar usuário sem CPF válido (SIAFIC art. 11 §1º)." });

            if (await userManager.Users.AnyAsync(u => u.Cpf == cpf, ct))
                return Results.Conflict(new { error = "Já existe usuário cadastrado com este CPF." });

            var invalidRoles = request.Roles.Where(r => !GovRoles.All.ContainsKey(r)).ToArray();
            if (invalidRoles.Length > 0)
                return Results.BadRequest(new { error = $"Perfis inválidos: {string.Join(", ", invalidRoles)}" });

            var user = new ApplicationUser
            {
                UserName = cpf,
                Cpf = cpf,
                NomeCompleto = request.NomeCompleto.Trim(),
                Email = request.Email.Trim(),
                EmailConfirmed = true,
                Cargo = request.Cargo?.Trim(),
                Secretaria = request.Secretaria?.Trim(),
                Ativo = true
            };

            var result = await userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                return Results.BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            if (request.Roles.Length > 0)
                await userManager.AddToRolesAsync(user, request.Roles);

            db.AccessHistories.Add(new AccessHistory
            {
                TargetUserId = user.Id,
                TargetUserCpf = user.Cpf,
                Action = "GRANTED",
                Details = $"Cadastro realizado com perfis: {string.Join(", ", request.Roles)}",
                PerformedByCpf = currentUser.Cpf ?? "00000000000"
            });
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/auth/users/{user.Id}", new UserProfileDto(
                user.Id, user.Cpf, user.NomeCompleto, user.Email, user.Cargo, user.Secretaria, user.Ativo, request.Roles));
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin));

        group.MapPatch("/users/{id:guid}/status", async (
            Guid id,
            ToggleUserStatusRequest request,
            UserManager<ApplicationUser> userManager,
            GovDbContext db,
            ICurrentUser currentUser,
            CancellationToken ct) =>
        {
            var user = await userManager.FindByIdAsync(id.ToString());
            if (user is null) return Results.NotFound();

            user.Ativo = request.Ativo;
            await userManager.UpdateAsync(user);

            db.AccessHistories.Add(new AccessHistory
            {
                TargetUserId = user.Id,
                TargetUserCpf = user.Cpf,
                Action = request.Ativo ? "GRANTED" : "REVOKED",
                Details = request.Motivo ?? (request.Ativo ? "Acesso reativado" : "Acesso revogado"),
                PerformedByCpf = currentUser.Cpf ?? "00000000000"
            });
            await db.SaveChangesAsync(ct);

            return Results.NoContent();
        }).RequireAuthorization(p => p.RequireRole(GovRoles.Admin));

        return app;
    }
}
