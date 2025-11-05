using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using API.Models;

namespace API.Services;

/// <summary>
/// Service for generating JWT access and refresh tokens.
/// </summary>
public class JwtService
{
    private readonly JwtSettings _settings;

    public JwtService(JwtSettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Generates a JWT access token for the specified user details.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="roles"></param>
    /// <param name="email"></param>
    /// <param name="idAdmin"></param>
    /// <returns></returns>
    public string GenerateAccessToken(Guid userId, System.Collections.Generic.IEnumerable<string> roles, string email, string? idAdmin = null)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_settings.Key);

        var claims = new System.Collections.Generic.List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email ?? string.Empty)
        };

        // add multiple role claims
        foreach (var r in roles ?? System.Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(r))
                claims.Add(new Claim("role", r));
        }

        // add IDAdmin claim when provided
        if (!string.IsNullOrWhiteSpace(idAdmin))
        {
            claims.Add(new Claim("IDAdmin", idAdmin!));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenMinutes),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    /// <summary>
    /// Generates a secure random refresh token.
    /// </summary>
    /// <returns></returns>
    public string GenerateRefreshToken()
    {
        // random 64 bytes -> base64
        var random = new byte[64];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(random);
        return Convert.ToBase64String(random);
    }
}
