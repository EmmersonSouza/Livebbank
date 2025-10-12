using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Repository;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FiancaAluguel.Service;

public class AuthService : IAuthService
{
    private readonly IClientRepository _clientRepository;
    private readonly IConfiguration _configuration;
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationMinutes;

    public AuthService(IClientRepository clientRepository, IConfiguration configuration)
    {
        _clientRepository = clientRepository;
        _configuration = configuration;
        
        var jwtSettings = _configuration.GetSection("JwtSettings");
        _secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
        _issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured");
        _audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not configured");
        _expirationMinutes = (int)double.Parse(jwtSettings["ExpirationMinutes"] ?? "60");
    }

    public async Task<TokenResponse?> GenerateTokenAsync(TokenRequest request)
    {
        // Validar credenciais do cliente
        var isValidCredentials = await _clientRepository.ValidateClientCredentialsAsync(request.ClientId, request.ClientSecret);
        
        if (!isValidCredentials)
        {
            return null;
        }

        // Obter informações completas do cliente
        var client = await _clientRepository.GetByClientIdAsync(request.ClientId);
        if (client == null)
        {
            return null;
        }

        // Atualizar último uso do cliente
        await _clientRepository.UpdateLastUsedAsync(request.ClientId);

        // Gerar token JWT com informações da agência
        var token = GenerateJwtToken(client.ClientId, client.RealStateAgencyId, client.Name);
        
        var expirationTime = DateTime.UtcNow.AddMinutes(_expirationMinutes);
        
        return new TokenResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = _expirationMinutes * 60, // em segundos
            ExpiresAt = expirationTime
        };
    }

    public Task<bool> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_secretKey);

            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public Task<string?> GetClientIdFromTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(token);
            
            return Task.FromResult(jwtToken.Claims.FirstOrDefault(x => x.Type == "client_id")?.Value);
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    private string GenerateJwtToken(string clientId, long agencyId, string agencyName)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_secretKey);
        var expirationTime = DateTime.UtcNow.AddMinutes(_expirationMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("client_id", clientId),
                new Claim("agency_id", agencyId.ToString()),
                new Claim("agency_name", agencyName),
                new Claim(ClaimTypes.NameIdentifier, clientId),
                new Claim(ClaimTypes.Name, agencyName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
            }),
            Expires = expirationTime,
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
