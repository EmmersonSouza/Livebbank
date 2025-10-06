using FiancaAluguel.Repository;

namespace FiancaAluguel.Service;

public class RealStateAgencyService : IRealStateAgencyService
{
    private readonly IUnitOfWork _unitOfWork;

    public RealStateAgencyService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<RealStateAgency?> GetByIdAsync(long id)
    {
        return await _unitOfWork.RealStateAgencies.GetByIdWithDetailsAsync(id);
    }

    public async Task<RealStateAgency?> GetByUuidAsync(Guid uuid)
    {
        return await _unitOfWork.RealStateAgencies.GetByUuidAsync(uuid);
    }

    public async Task<IEnumerable<RealStateAgency>> GetAllAsync()
    {
        return await _unitOfWork.RealStateAgencies.GetAllWithDetailsAsync();
    }

    public async Task<RealStateAgency> CreateAsync(RealStateAgency agency)
    {
        // Validate CNPJ uniqueness
        var existingAgency = await _unitOfWork.RealStateAgencies.GetByCnpjAsync(agency.Information.Cnpj);
        if (existingAgency != null)
        {
            throw new InvalidOperationException($"Agency with CNPJ {agency.Information.Cnpj} already exists.");
        }

        await _unitOfWork.RealStateAgencies.AddAsync(agency);
        await _unitOfWork.SaveChangesAsync();
        
        return agency;
    }

    public async Task<RealStateAgency?> UpdateAsync(long id, RealStateAgency agency)
    {
        var existingAgency = await _unitOfWork.RealStateAgencies.GetByIdWithDetailsAsync(id);
        if (existingAgency == null)
        {
            return null;
        }

        // Update Information
        existingAgency.Information.Name = agency.Information.Name;
        existingAgency.Information.Cnpj = agency.Information.Cnpj;
        existingAgency.Information.Email = agency.Information.Email;
        existingAgency.Information.Phone = agency.Information.Phone;
        existingAgency.Information.UpdatedAt = DateTime.Now;

        // Update Address
        existingAgency.Address.Street = agency.Address.Street;
        existingAgency.Address.Number = agency.Address.Number;
        existingAgency.Address.Complement = agency.Address.Complement;
        existingAgency.Address.City = agency.Address.City;
        existingAgency.Address.State = agency.Address.State;
        existingAgency.Address.ZipCode = agency.Address.ZipCode;
        existingAgency.Address.Country = agency.Address.Country;
        existingAgency.Address.UpdatedAt = DateTime.Now;

        existingAgency.UpdatedAt = DateTime.Now;

        _unitOfWork.RealStateAgencies.Update(existingAgency);
        await _unitOfWork.SaveChangesAsync();

        return existingAgency;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        var agency = await _unitOfWork.RealStateAgencies.GetByIdAsync(id);
        if (agency == null || agency.IsDeleted)
        {
            return false;
        }

        // Soft delete
        agency.IsDeleted = true;
        agency.DeletedAt = DateTime.Now;

        _unitOfWork.RealStateAgencies.Update(agency);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<RealStateAgency?> GetByCnpjAsync(string cnpj)
    {
        return await _unitOfWork.RealStateAgencies.GetByCnpjAsync(cnpj);
    }
}
