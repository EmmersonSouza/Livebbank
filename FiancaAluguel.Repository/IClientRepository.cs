using FiancaAluguel.Models.Models.Auth;

namespace FiancaAluguel.Repository;

public interface IClientRepository : IRepository<Client>
{
    Task<Client?> GetByClientIdAsync(string clientId);
    Task<bool> ValidateClientCredentialsAsync(string clientId, string clientSecret);
    Task UpdateLastUsedAsync(string clientId);
}
