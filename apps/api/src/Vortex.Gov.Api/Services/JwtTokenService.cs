using System.IdentityModel.Tokens.Jwt;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Vortex.Gov.Identity.Domain;

namespace Vortex.Gov.Api.Services;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public required string Key { get; init; }
    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public int ExpirationMinutes { get; init; } = 480;
}

public sealed class JwtTokenService(JwtSettings settings)
{
    public (string Token, DateTimeOffset ExpiresAt) GenerateToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.NomeCompleto),
            new("cpf", user.Cpf),
            new("cargo", user.Cargo ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(settings.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    /// <summary>Passe curto entre a senha e o código: usa outra audiência, então não vale como sessão.</summary>
    public string IssueChallenge(Guid userId) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        issuer: settings.Issuer,
        audience: ChallengeAudience,
        claims: [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())],
        expires: DateTime.UtcNow.AddMinutes(5),
        signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)));

    public async Task<Guid?> ChallengeUserIdAsync(string token)
    {
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = settings.Issuer, ValidAudience = ChallengeAudience, IssuerSigningKey = Key, ClockSkew = TimeSpan.Zero,
        });
        return result.IsValid && result.Claims.TryGetValue(JwtRegisteredClaimNames.Sub, out var sub) && Guid.TryParse(sub?.ToString(), out var id) ? id : null;
    }

    /// <summary>Segredo do autenticador simulado, derivado da chave do servidor (nada a guardar no banco).</summary>
    public byte[] MfaKey(Guid userId) => HMACSHA256.HashData(Key.Key, Encoding.UTF8.GetBytes("mfa:" + userId));

    private SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(settings.Key));
    private string ChallengeAudience => settings.Audience + ".mfa";
}
