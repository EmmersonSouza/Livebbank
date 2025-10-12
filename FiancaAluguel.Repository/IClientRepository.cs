using FiancaAluguel.Models.Models.Auth;

namespace FiancaAluguel.Repository;

public interface IClientRepository : IRepository<Client>
{
    Task<Client?> GetByClientIdAsync(string clientId);
    Task<bool> ValidateClientCredentialsAsync(string clientId, string clientSecret);
    Task UpdateLastUsedAsync(string clientId);
    Task<Client?> GetByApiKeyAsync(string apiKey);
    Task<Client?> GetByRealStateAgencyIdAsync(long agencyId);
    Task<Client?> GetByExternalIdAsync(string externalId);
    Task<bool> ApiKeyExistsAsync(string apiKey);
}
