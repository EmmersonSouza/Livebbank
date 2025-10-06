namespace FiancaAluguel.Service;

public interface IRealStateAgencyService
{
    Task<RealStateAgency?> GetByIdAsync(long id);
    Task<RealStateAgency?> GetByUuidAsync(Guid uuid);
    Task<IEnumerable<RealStateAgency>> GetAllAsync();
    Task<RealStateAgency> CreateAsync(RealStateAgency agency);
    Task<RealStateAgency?> UpdateAsync(long id, RealStateAgency agency);
    Task<bool> DeleteAsync(long id);
    Task<RealStateAgency?> GetByCnpjAsync(string cnpj);
}
