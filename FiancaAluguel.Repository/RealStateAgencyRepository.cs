using FiancaAluguel.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace FiancaAluguel.Repository;

public class RealStateAgencyRepository : Repository<RealStateAgency>, IRealStateAgencyRepository
{
    public RealStateAgencyRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<RealStateAgency?> GetByIdWithDetailsAsync(long id)
    {
        return await _dbSet
            .Include(r => r.Information)
            .Include(r => r.Address)
            .Include(r => r.Employees)
                .ThenInclude(e => e.Contact)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
    }

    public async Task<RealStateAgency?> GetByUuidAsync(Guid uuid)
    {
        return await _dbSet
            .Include(r => r.Information)
            .Include(r => r.Address)
            .Include(r => r.Employees)
                .ThenInclude(e => e.Contact)
            .FirstOrDefaultAsync(r => r.UniqueId == uuid && !r.IsDeleted);
    }

    public async Task<IEnumerable<RealStateAgency>> GetAllWithDetailsAsync()
    {
        return await _dbSet
            .Include(r => r.Information)
            .Include(r => r.Address)
            .Include(r => r.Employees)
                .ThenInclude(e => e.Contact)
            .Where(r => !r.IsDeleted)
            .ToListAsync();
    }

    public async Task<RealStateAgency?> GetByCnpjAsync(string cnpj)
    {
        return await _dbSet
            .Include(r => r.Information)
            .FirstOrDefaultAsync(r => r.Information.Cnpj == cnpj && !r.IsDeleted);
    }
}
