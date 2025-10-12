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

    public async Task<Client?> GetByApiKeyAsync(string apiKey)
    {
        return await _context.Set<Client>()
            .Include(c => c.RealStateAgency)
                .ThenInclude(a => a.Information)
            .FirstOrDefaultAsync(c => c.ApiKey == apiKey && c.IsActive && !c.IsDeleted);
    }

    public async Task<Client?> GetByRealStateAgencyIdAsync(long agencyId)
    {
        return await _context.Set<Client>()
            .Include(c => c.RealStateAgency)
                .ThenInclude(a => a.Information)
            .FirstOrDefaultAsync(c => c.RealStateAgencyId == agencyId && !c.IsDeleted);
    }

    public async Task<Client?> GetByExternalIdAsync(string externalId)
    {
        return await _context.Set<Client>()
            .Include(c => c.RealStateAgency)
                .ThenInclude(a => a.Information)
            .FirstOrDefaultAsync(c => 
                c.RealStateAgency!.ExternalId == externalId && 
                !c.IsDeleted);
    }

    public async Task<bool> ApiKeyExistsAsync(string apiKey)
    {
        return await _context.Set<Client>()
            .AnyAsync(c => c.ApiKey == apiKey && !c.IsDeleted);
    }
}
