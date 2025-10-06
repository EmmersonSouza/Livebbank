using FiancaAluguel.DataAccess;
using FiancaAluguel.Models.Models.Auth;
using Microsoft.EntityFrameworkCore;

namespace FiancaAluguel.Repository;

public class ClientRepository : Repository<Client>, IClientRepository
{
    public ClientRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Client?> GetByClientIdAsync(string clientId)
    {
        return await _context.Set<Client>()
            .FirstOrDefaultAsync(c => c.ClientId == clientId && c.IsActive && !c.IsDeleted);
    }

    public async Task<bool> ValidateClientCredentialsAsync(string clientId, string clientSecret)
    {
        var client = await GetByClientIdAsync(clientId);
        return client != null && client.ClientSecret == clientSecret;
    }

    public async Task UpdateLastUsedAsync(string clientId)
    {
        var client = await GetByClientIdAsync(clientId);
        if (client != null)
        {
            client.LastUsedAt = DateTime.UtcNow;
            client.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}
