using FiancaAluguel.Models.Models.Auth;

namespace FiancaAluguel.Service;

public interface IClientService
{
    Task<ClientCredentialsResponse?> RegisterClientAsync(RegisterClientRequest request);
    Task<AgencyOnboardingResponse?> OnboardAgencyAsync(AgencyOnboardingRequest request);
    Task<ClientCredentialsResponse?> RegenerateApiKeyAsync(RegenerateApiKeyRequest request);
    Task<ClientCredentialsResponse?> RegenerateCredentialsAsync(string clientId);
    Task<TokenResponse?> AuthenticateWithApiKeyAsync(string apiKey);
    Task<Client?> GetByAgencyIdAsync(long agencyId);
    Task<Client?> GetByExternalIdAsync(string externalId);
    Task<IEnumerable<Client>> GetAllActiveClientsAsync();
    Task<bool> DeactivateClientAsync(string clientId);
}
