using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FiancaAluguel.Test.Helpers;

/// <summary>
/// Helper para gerar tokens JWT para testes sem depender do banco de dados
/// </summary>
public static class TestAuthHelper
{
    private const string TestSecretKey = "Livebbank_Super_Secret_Key_2024_For_JWT_Authentication_At_Least_32_Characters_Long";
    private const string TestIssuer = "Livebbank.API";
    private const string TestAudience = "Livebbank.Clients";
    private const int ExpirationMinutes = 60;

    /// <summary>
    /// Gera um token JWT válido para testes
    /// </summary>
    public static string GenerateTestToken(string clientId = "test-client")
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(TestSecretKey);
        var expirationTime = DateTime.UtcNow.AddMinutes(ExpirationMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("client_id", clientId),
                new Claim(ClaimTypes.NameIdentifier, clientId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
            }),
            Expires = expirationTime,
            Issuer = TestIssuer,
            Audience = TestAudience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
