using FiancaAluguel.Repository;
using FiancaAluguel.Service;
using Moq;
using Xunit;

namespace FiancaAluguel.Test.Services;

public class RealStateAgencyServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IRealStateAgencyRepository> _mockRepository;
    private readonly RealStateAgencyService _service;

    public RealStateAgencyServiceTests()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockRepository = new Mock<IRealStateAgencyRepository>();

        _mockUnitOfWork.Setup(u => u.RealStateAgencies).Returns(_mockRepository.Object);
        _mockUnitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        _service = new RealStateAgencyService(_mockUnitOfWork.Object);
    }

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_ExistingAgency_ReturnsAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        _mockRepository.Setup(r => r.GetByIdWithDetailsAsync(1)).ReturnsAsync(agency);

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        _mockRepository.Verify(r => r.GetByIdWithDetailsAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingAgency_ReturnsNull()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdWithDetailsAsync(999)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.GetByIdWithDetailsAsync(999), Times.Once);
    }

    #endregion

    #region GetByUuidAsync Tests

    [Fact]
    public async Task GetByUuidAsync_ExistingAgency_ReturnsAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        var uuid = agency.UniqueId;

        _mockRepository.Setup(r => r.GetByUuidAsync(uuid)).ReturnsAsync(agency);

        // Act
        var result = await _service.GetByUuidAsync(uuid);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(uuid, result.UniqueId);
        _mockRepository.Verify(r => r.GetByUuidAsync(uuid), Times.Once);
    }

    [Fact]
    public async Task GetByUuidAsync_NonExistingAgency_ReturnsNull()
    {
        // Arrange
        var uuid = Guid.NewGuid();
        _mockRepository.Setup(r => r.GetByUuidAsync(uuid)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _service.GetByUuidAsync(uuid);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.GetByUuidAsync(uuid), Times.Once);
    }

    #endregion

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_ReturnsAllAgencies()
    {
        // Arrange
        var agencies = new List<RealStateAgency>
        {
            CreateTestAgency(1),
            CreateTestAgency(2)
        };

        _mockRepository.Setup(r => r.GetAllWithDetailsAsync()).ReturnsAsync(agencies);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
        _mockRepository.Verify(r => r.GetAllWithDetailsAsync(), Times.Once);
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_ValidAgency_CreatesAndReturnsAgency()
    {
        // Arrange
        var newAgency = CreateTestAgency(0); // New agency

        _mockRepository.Setup(r => r.GetByCnpjAsync(newAgency.Information.Cnpj))
            .ReturnsAsync((RealStateAgency?)null);
        _mockRepository.Setup(r => r.AddAsync(newAgency)).Returns(Task.CompletedTask);
        _mockUnitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _service.CreateAsync(newAgency);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(newAgency, result);
        _mockRepository.Verify(r => r.AddAsync(newAgency), Times.Once);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCnpj_ThrowsInvalidOperationException()
    {
        // Arrange
        var newAgency = CreateTestAgency(0);
        var existingAgency = CreateTestAgency(1);

        _mockRepository.Setup(r => r.GetByCnpjAsync(newAgency.Information.Cnpj))
            .ReturnsAsync(existingAgency);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(newAgency));

        _mockRepository.Verify(r => r.AddAsync(It.IsAny<RealStateAgency>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_ExistingAgency_UpdatesAndReturnsAgency()
    {
        // Arrange
        var existingAgency = CreateTestAgency(1);
        var updatedAgency = CreateTestAgency(1);
        updatedAgency.Information.Name = "Updated Name";

        _mockRepository.Setup(r => r.GetByIdWithDetailsAsync(1)).ReturnsAsync(existingAgency);
        _mockRepository.Setup(r => r.Update(existingAgency));

        // Act
        var result = await _service.UpdateAsync(1, updatedAgency);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Name", result.Information.Name);
        _mockRepository.Verify(r => r.Update(existingAgency), Times.Once);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_NonExistingAgency_ReturnsNull()
    {
        // Arrange
        var updatedAgency = CreateTestAgency(999);

        _mockRepository.Setup(r => r.GetByIdWithDetailsAsync(999)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _service.UpdateAsync(999, updatedAgency);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.Update(It.IsAny<RealStateAgency>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_ExistingAgency_DeletesAndReturnsTrue()
    {
        // Arrange
        var agency = CreateTestAgency(1);

        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(agency);
        _mockRepository.Setup(r => r.Update(agency));

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        Assert.True(result);
        Assert.True(agency.IsDeleted);
        Assert.NotNull(agency.DeletedAt);
        _mockRepository.Verify(r => r.Update(agency), Times.Once);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_NonExistingAgency_ReturnsFalse()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _service.DeleteAsync(999);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.Update(It.IsAny<RealStateAgency>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    #endregion

    #region GetByCnpjAsync Tests

    [Fact]
    public async Task GetByCnpjAsync_ExistingAgency_ReturnsAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        var cnpj = agency.Information.Cnpj;

        _mockRepository.Setup(r => r.GetByCnpjAsync(cnpj)).ReturnsAsync(agency);

        // Act
        var result = await _service.GetByCnpjAsync(cnpj);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(cnpj, result.Information.Cnpj);
        _mockRepository.Verify(r => r.GetByCnpjAsync(cnpj), Times.Once);
    }

    [Fact]
    public async Task GetByCnpjAsync_NonExistingAgency_ReturnsNull()
    {
        // Arrange
        var cnpj = "12345678901234";
        _mockRepository.Setup(r => r.GetByCnpjAsync(cnpj)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _service.GetByCnpjAsync(cnpj);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.GetByCnpjAsync(cnpj), Times.Once);
    }

    #endregion

    #region Helper Methods

    private static RealStateAgency CreateTestAgency(long id)
    {
        return new RealStateAgency
        {
            Id = id,
            UniqueId = Guid.NewGuid(),
            Information = new RealStateAgencyInformation
            {
                Name = $"Test Agency {id}",
                Cnpj = $"1234567890{(id.ToString("D2"))}",
                Email = $"test{id}@agency.com",
                Phone = $"+5511999999{id.ToString("D2")}"
            },
            Address = new RealStateAgencyAddress
            {
                Street = "Test Street",
                Number = $"{id}",
                Complement = "Test Complement",
                City = "São Paulo",
                State = "SP",
                ZipCode = $"01234-56{id.ToString("D2")}",
                Country = "Brasil"
            },
            Employees = new List<Employee>()
        };
    }

    #endregion
}
