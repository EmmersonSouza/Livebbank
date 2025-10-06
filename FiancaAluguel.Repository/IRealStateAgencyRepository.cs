namespace FiancaAluguel.Repository;

public interface IRealStateAgencyRepository : IRepository<RealStateAgency>
{
    Task<RealStateAgency?> GetByIdWithDetailsAsync(long id);
    Task<RealStateAgency?> GetByUuidAsync(Guid uuid);
    Task<IEnumerable<RealStateAgency>> GetAllWithDetailsAsync();
    Task<RealStateAgency?> GetByCnpjAsync(string cnpj);
}
