using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Repository;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FiancaAluguel.Service;

public class ClientService : IClientService
{
    private readonly IClientRepository _clientRepository;
    private readonly IRealStateAgencyRepository _agencyRepository;
    private readonly IConfiguration _configuration;
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationMinutes;

    public ClientService(
        IClientRepository clientRepository,
        IRealStateAgencyRepository agencyRepository,
        IConfiguration configuration)
    {
        _clientRepository = clientRepository;
        _agencyRepository = agencyRepository;
        _configuration = configuration;

        var jwtSettings = _configuration.GetSection("JwtSettings");
        _secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
        _issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured");
        _audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not configured");
        _expirationMinutes = (int)double.Parse(jwtSettings["ExpirationMinutes"] ?? "60");
    }

    public async Task<AgencyOnboardingResponse?> OnboardAgencyAsync(AgencyOnboardingRequest request)
    {
        // Verificar se CNPJ já existe
        var existingAgency = await _agencyRepository.GetByCnpjAsync(request.Cnpj);
        if (existingAgency != null)
        {
            throw new InvalidOperationException($"Já existe uma agência cadastrada com o CNPJ {request.Cnpj}");
        }

        // Criar RealStateAgency
        var agency = new RealStateAgency
        {
            ExternalId = request.ExternalId, // ID do WordPress ou outro sistema
            Information = new RealStateAgencyInformation
            {
                Name = request.AgencyName,
                Cnpj = request.Cnpj,
                Email = request.Email,
                Phone = request.Phone
            },
            Address = new RealStateAgencyAddress
            {
                ZipCode = request.Cep,
                Street = request.Logradouro,
                Number = request.Numero,
                Complement = request.Complemento ?? "",
                City = request.Cidade,
                State = request.Uf,
                Country = "Brasil"
            }
        };

        await _agencyRepository.AddAsync(agency);
        var createdAgency = agency; // AddAsync doesn't return the entity, so we use the original reference

        // Criar Client para a agência
        var clientId = GenerateClientId();
        var clientSecret = GenerateClientSecret();
        var apiKey = await GenerateUniqueApiKeyAsync();

        var client = new Client
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            ApiKey = apiKey,
            Name = request.ClientName ?? $"{request.AgencyName} - API Client",
            Description = request.ClientDescription ?? "Cliente API gerado automaticamente",
            RealStateAgencyId = createdAgency.Id,
            IsActive = true
        };

        await _clientRepository.AddAsync(client);

        return new AgencyOnboardingResponse
        {
            AgencyId = createdAgency.Id,
            AgencyUuid = createdAgency.UniqueId,
            ExternalId = createdAgency.ExternalId,
            AgencyName = request.AgencyName,
            Cnpj = request.Cnpj,
            Email = request.Email,
            ClientId = clientId,
            ClientSecret = clientSecret,
            ApiKey = apiKey,
            CreatedAt = createdAgency.CreatedAt
        };
    }

    public async Task<ClientCredentialsResponse?> RegisterClientAsync(RegisterClientRequest request)
    {
        // Validar que a imobiliária existe
        var agency = await _agencyRepository.GetByIdWithDetailsAsync(request.RealStateAgencyId);
        if (agency == null)
        {
            throw new ArgumentException("Imobiliária não encontrada");
        }

        // Verificar se já existe um cliente para esta agência
        var existingClient = await _clientRepository.GetByRealStateAgencyIdAsync(request.RealStateAgencyId);
        if (existingClient != null)
        {
            throw new InvalidOperationException("Já existe um cliente registrado para esta imobiliária");
        }

        // Gerar ClientId, ClientSecret e ApiKey
        var clientId = GenerateClientId();
        var clientSecret = GenerateClientSecret();
        var apiKey = await GenerateUniqueApiKeyAsync();

        var client = new Client
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            ApiKey = apiKey,
            Name = request.Name,
            Description = request.Description,
            RealStateAgencyId = request.RealStateAgencyId,
            IsActive = true
        };

        await _clientRepository.AddAsync(client);

        return new ClientCredentialsResponse
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            ApiKey = apiKey,
            Name = client.Name,
            RealStateAgencyId = request.RealStateAgencyId,
            AgencyName = agency.Information?.Name ?? "",
            CreatedAt = client.CreatedAt
        };
    }

    public async Task<ClientCredentialsResponse?> RegenerateApiKeyAsync(RegenerateApiKeyRequest request)
    {
        var isValid = await _clientRepository.ValidateClientCredentialsAsync(request.ClientId, request.ClientSecret);
        if (!isValid)
        {
            return null;
        }

        var client = await _clientRepository.GetByRealStateAgencyIdAsync(
            (await _clientRepository.GetByClientIdAsync(request.ClientId))?.RealStateAgencyId ?? 0);
        
        if (client == null)
        {
            return null;
        }

        var newApiKey = await GenerateUniqueApiKeyAsync();
        client.ApiKey = newApiKey;
        client.UpdatedAt = DateTime.UtcNow;

        _clientRepository.Update(client);

        return new ClientCredentialsResponse
        {
            ClientId = client.ClientId,
            ClientSecret = client.ClientSecret,
            ApiKey = newApiKey,
            Name = client.Name,
            RealStateAgencyId = client.RealStateAgencyId,
            AgencyName = client.RealStateAgency?.Information?.Name ?? "",
            CreatedAt = client.CreatedAt
        };
    }

    public async Task<ClientCredentialsResponse?> RegenerateCredentialsAsync(string clientId)
    {
        var client = await _clientRepository.GetByClientIdAsync(clientId);
        if (client == null)
        {
            return null;
        }

        var agency = await _agencyRepository.GetByIdWithDetailsAsync(client.RealStateAgencyId);

        var newClientSecret = GenerateClientSecret();
        var newApiKey = await GenerateUniqueApiKeyAsync();

        client.ClientSecret = newClientSecret;
        client.ApiKey = newApiKey;
        client.UpdatedAt = DateTime.UtcNow;

        _clientRepository.Update(client);

        return new ClientCredentialsResponse
        {
            ClientId = client.ClientId,
            ClientSecret = newClientSecret,
            ApiKey = newApiKey,
            Name = client.Name,
            RealStateAgencyId = client.RealStateAgencyId,
            AgencyName = agency?.Information?.Name ?? "",
            CreatedAt = client.CreatedAt
        };
    }

    public async Task<TokenResponse?> AuthenticateWithApiKeyAsync(string apiKey)
    {
        var client = await _clientRepository.GetByApiKeyAsync(apiKey);
        if (client == null)
        {
            return null;
        }

        // Atualizar último uso
        await _clientRepository.UpdateLastUsedAsync(client.ClientId);

        // Gerar token JWT com informações da agência
        var token = GenerateJwtToken(client.ClientId, client.RealStateAgencyId, client.Name);
        var expirationTime = DateTime.UtcNow.AddMinutes(_expirationMinutes);

        return new TokenResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = _expirationMinutes * 60,
            ExpiresAt = expirationTime
        };
    }

    public async Task<Client?> GetByAgencyIdAsync(long agencyId)
    {
        return await _clientRepository.GetByRealStateAgencyIdAsync(agencyId);
    }

    public async Task<Client?> GetByExternalIdAsync(string externalId)
    {
        return await _clientRepository.GetByExternalIdAsync(externalId);
    }

    public async Task<IEnumerable<Client>> GetAllActiveClientsAsync()
    {
        var allClients = await _clientRepository.GetAllAsync();
        return allClients.Where(c => c.IsActive && !c.IsDeleted);
    }

    public async Task<bool> DeactivateClientAsync(string clientId)
    {
        var client = await _clientRepository.GetByClientIdAsync(clientId);
        if (client == null)
        {
            return false;
        }

        client.IsActive = false;
        client.UpdatedAt = DateTime.UtcNow;
        _clientRepository.Update(client);

        return true;
    }

    // Helper methods
    private string GenerateClientId()
    {
        return $"client_{Guid.NewGuid():N}";
    }

    private string GenerateClientSecret()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
        var random = new byte[64];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(random);
        }

        var result = new StringBuilder(64);
        foreach (var b in random)
        {
            result.Append(chars[b % chars.Length]);
        }

        return result.ToString();
    }

    private async Task<string> GenerateUniqueApiKeyAsync()
    {
        string apiKey;
        bool exists;

        do
        {
            apiKey = $"lbb_{Guid.NewGuid():N}{Guid.NewGuid():N}".Substring(0, 64);
            exists = await _clientRepository.ApiKeyExistsAsync(apiKey);
        } while (exists);

        return apiKey;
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
