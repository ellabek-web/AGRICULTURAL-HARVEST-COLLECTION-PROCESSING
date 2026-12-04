using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HarvestProcessing.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace HarvestProcessing.Api.Security;

/// <summary>
/// Issues JWT bearer tokens for authenticated system users.
/// </summary>
public class JwtTokenService(IConfiguration configuration)
{
    public const string DefaultDevKey = "AgriculturalHarvestProcessingDevSecretKey_2026_Min32Chars!";

    public string CreateToken(User user, IEnumerable<string> roleNames)
    {
        var keyString = configuration["Jwt:Key"] ?? DefaultDevKey;
        var issuer = configuration["Jwt:Issuer"] ?? "HarvestProcessing.Api";
        var audience = configuration["Jwt:Audience"] ?? "HarvestProcessing.Client";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("full_name", user.FullName)
        };

        foreach (var role in roleNames)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
