using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Vortex.Gov.Api.Endpoints;
using Vortex.Gov.Api.Services;
using Vortex.Gov.Identity.Domain;
using Vortex.Gov.Persistence;
using Vortex.Gov.Persistence.Interceptors;
using Vortex.Gov.Persistence.Seed;
using Vortex.Gov.SharedKernel.Domain;
using Vortex.Gov.SharedKernel.Pagination;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException("Seção Jwt não configurada.");

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<MotorContabilService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<SiaficAuditInterceptor>();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default não configurada.");

builder.Services.AddDbContext<GovDbContext>((sp, options) =>
{
    options.UseNpgsql(connectionString);
    options.AddInterceptors(sp.GetRequiredService<SiaficAuditInterceptor>());
});

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.User.RequireUniqueEmail = true;
})
.AddRoles<ApplicationRole>()
.AddEntityFrameworkStores<GovDbContext>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"];
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("default", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 120;
        opt.QueueLimit = 10;
    });
});

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Em ambiente de desenvolvimento/demo, aplica schema e seed automaticamente
if (app.Configuration.GetValue("Database:AutoMigrateAndSeed", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<GovDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

    await db.Database.EnsureCreatedAsync();
    await SiaficDatabaseTriggers.EnsureSiaficTriggersAsync(db);
    await DatabaseSeeder.SeedAsync(db, userManager, roleManager);
}

app.UseCors();
app.UseRateLimiter();

// Demonstração pública: só consultas e o login; as alterações são recusadas.
var readOnly = app.Configuration.GetValue("Demo:ReadOnly", false);
if (readOnly)
{
    app.Use(async (http, next) =>
    {
        var method = http.Request.Method;
        var safe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
        if (safe || http.Request.Path.Value is "/api/auth/login" or "/api/auth/mfa") { await next(); return; }
        http.Response.StatusCode = StatusCodes.Status403Forbidden;
        await http.Response.WriteAsJsonAsync(new { error = "Ambiente de demonstração somente leitura: alterações estão desativadas.", readOnly = true });
    });
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

app.MapGet("/api/public/info", async (GovDbContext db, CancellationToken ct) =>
{
    var entidade = await db.Entidades.AsNoTracking().FirstOrDefaultAsync(ct);
    return Results.Ok(new
    {
        sistema = SistemaInfo.NomeSistema,
        desenvolvedor = SistemaInfo.Desenvolvedor,
        versao = SistemaInfo.Versao,
        entidade = entidade?.NomeFantasia ?? "Prefeitura do Município Exemplo/CE",
        cnpj = entidade?.Cnpj ?? "00000001000136",
        municipio = entidade?.Municipio ?? "Município Exemplo",
        uf = entidade?.Uf ?? "CE",
        exercicio = entidade?.ExercicioAtual ?? 2026,
        ambienteDemo = true,
        somenteLeitura = readOnly
    });
}).AllowAnonymous().WithTags("Portal da Transparência (Público)");

app.MapAuthEndpoints();
app.MapAuditEndpoints();
app.MapCadastrosEndpoints();
app.MapContabilidadeEndpoints();
app.MapLicitacoesEndpoints();
app.MapAlmoxarifadoEndpoints();
app.MapPatrimonioEndpoints();
app.MapTransparenciaEndpoints();
app.MapPrestacaoContasEndpoints();

app.Run();

public partial class Program;
