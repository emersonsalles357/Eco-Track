using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EcoTrack.API.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EcoTrack.API.Security;

public sealed record JwtTokenResult(
    string AccessToken,
    int ExpiresInSeconds,
    DateTime ExpiresAtUtc,
    string TokenId);

public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(Usuario usuario);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        var keyBytes = Encoding.UTF8.GetBytes(_options.SigningKey.Trim());
        var securityKey = new SymmetricSecurityKey(keyBytes);
        _signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
    }

    public JwtTokenResult GenerateToken(Usuario usuario)
    {
        var agoraUtc = DateTime.UtcNow;
        var expiraEmUtc = agoraUtc.AddMinutes(_options.ExpirationMinutes);
        var jti = Guid.NewGuid().ToString("D");

        // Apenas claims mínimas e não sensíveis (sem senha, hash ou dados confidenciais)
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new("name", usuario.Nome),
            new("role", usuario.PerfilAcesso.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(agoraUtc).ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: agoraUtc,
            expires: expiraEmUtc,
            signingCredentials: _signingCredentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var expiresInSeconds = _options.ExpirationMinutes * 60;

        return new JwtTokenResult(accessToken, expiresInSeconds, expiraEmUtc, jti);
    }
}
