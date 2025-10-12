using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Repository;
using FiancaAluguel.Service;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace FiancaAluguel.Test.Services;

[Trait("Category", "Unit")]
public class ClientServiceTests
{
    private readonly Mock<IClientRepository> _mockClientRepository;
    private readonly Mock<IRealStateAgencyRepository> _mockAgencyRepository;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IConfigurationSection> _mockJwtSettings;
    private readonly ClientService _clientService;

    public ClientServiceTests()
    {
        _mockClientRepository = new Mock<IClientRepository>();
        _mockAgencyRepository = new Mock<IRealStateAgencyRepository>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockJwtSettings = new Mock<IConfigurationSection>();

        // Setup JWT settings
        _mockJwtSettings.Setup(x => x["SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLongForJWT");
        _mockJwtSettings.Setup(x => x["Issuer"]).Returns("Test.Issuer");
        _mockJwtSettings.Setup(x => x["Audience"]).Returns("Test.Audience");
        _mockJwtSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        _mockConfiguration.Setup(x => x.GetSection("JwtSettings")).Returns(_mockJwtSettings.Object);

        _clientService = new ClientService(
            _mockClientRepository.Object,
            _mockAgencyRepository.Object,
            _mockConfiguration.Object);
    }

    #region OnboardAgencyAsync Tests

    [Fact]
    public async Task OnboardAgencyAsync_ValidRequest_CreatesAgencyAndClient()
    {
        // Arrange
        var request = new AgencyOnboardingRequest
        {
            AgencyName = "Test Agency",
            Cnpj = "12345678901234",
            Email = "test@agency.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "Test City",
            Uf = "SP",
            ExternalId = "wp_123"
        };

        var createdAgency = new RealStateAgency
        {
            Id = 1,
            UniqueId = Guid.NewGuid(),
            ExternalId = "wp_123",
            Information = new RealStateAgencyInformation
            {
                Name = request.AgencyName,
                Cnpj = request.Cnpj,
                Email = request.Email,
                Phone = request.Phone
            },
            CreatedAt = DateTime.UtcNow
        };

        _mockAgencyRepository.Setup(r => r.GetByCnpjAsync(request.Cnpj))
            .ReturnsAsync((RealStateAgency?)null);

        _mockAgencyRepository.Setup(r => r.AddAsync(It.IsAny<RealStateAgency>()))
            .Callback<RealStateAgency>(a => a.Id = createdAgency.Id)
            .Returns(Task.CompletedTask);

        _mockClientRepository.Setup(r => r.ApiKeyExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        _mockClientRepository.Setup(r => r.AddAsync(It.IsAny<Client>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _clientService.OnboardAgencyAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(createdAgency.Id, result.AgencyId);
        Assert.Equal(request.ExternalId, result.ExternalId);
        Assert.Equal(request.AgencyName, result.AgencyName);
        Assert.NotNull(result.ClientId);
        Assert.NotNull(result.ClientSecret);
        Assert.NotNull(result.ApiKey);
        Assert.StartsWith("client_", result.ClientId);
        Assert.StartsWith("lbb_", result.ApiKey);

        _mockAgencyRepository.Verify(r => r.AddAsync(It.IsAny<RealStateAgency>()), Times.Once);
        _mockClientRepository.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Once);
    }

    [Fact]
    public async Task OnboardAgencyAsync_DuplicateCnpj_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = new AgencyOnboardingRequest
        {
            AgencyName = "Test Agency",
            Cnpj = "12345678901234",
            Email = "test@agency.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "Test City",
            Uf = "SP"
        };

        var existingAgency = new RealStateAgency { Id = 1, UniqueId = Guid.NewGuid() };

        _mockAgencyRepository.Setup(r => r.GetByCnpjAsync(request.Cnpj))
            .ReturnsAsync(existingAgency);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _clientService.OnboardAgencyAsync(request));

        _mockAgencyRepository.Verify(r => r.AddAsync(It.IsAny<RealStateAgency>()), Times.Never);
        _mockClientRepository.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Never);
    }

    #endregion

    #region RegisterClientAsync Tests

    [Fact]
    public async Task RegisterClientAsync_ValidRequest_CreatesClient()
    {
        // Arrange
        var request = new RegisterClientRequest
        {
            Name = "Test Client",
            Description = "Test Description",
            RealStateAgencyId = 1
        };

        var agency = new RealStateAgency
        {
            Id = 1,
            UniqueId = Guid.NewGuid(),
            Information = new RealStateAgencyInformation
            {
                Name = "Test Agency"
            }
        };

        _mockAgencyRepository.Setup(r => r.GetByIdWithDetailsAsync(1))
            .ReturnsAsync(agency);

        _mockClientRepository.Setup(r => r.GetByRealStateAgencyIdAsync(1))
            .ReturnsAsync((Client?)null);

        _mockClientRepository.Setup(r => r.ApiKeyExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        _mockClientRepository.Setup(r => r.AddAsync(It.IsAny<Client>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _clientService.RegisterClientAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(1, result.RealStateAgencyId);
        Assert.NotNull(result.ClientId);
        Assert.NotNull(result.ClientSecret);
        Assert.NotNull(result.ApiKey);

        _mockClientRepository.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Once);
    }

    [Fact]
    public async Task RegisterClientAsync_AgencyNotFound_ThrowsArgumentException()
    {
        // Arrange
        var request = new RegisterClientRequest
        {
            Name = "Test Client",
            RealStateAgencyId = 999
        };

        _mockAgencyRepository.Setup(r => r.GetByIdWithDetailsAsync(999))
            .ReturnsAsync((RealStateAgency?)null);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _clientService.RegisterClientAsync(request));
    }

    [Fact]
    public async Task RegisterClientAsync_ClientAlreadyExists_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = new RegisterClientRequest
        {
            Name = "Test Client",
            RealStateAgencyId = 1
        };

        var agency = new RealStateAgency { Id = 1, UniqueId = Guid.NewGuid() };
        var existingClient = new Client { Id = 1, RealStateAgencyId = 1 };

        _mockAgencyRepository.Setup(r => r.GetByIdWithDetailsAsync(1))
            .ReturnsAsync(agency);

        _mockClientRepository.Setup(r => r.GetByRealStateAgencyIdAsync(1))
            .ReturnsAsync(existingClient);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _clientService.RegisterClientAsync(request));
    }

    #endregion

    #region AuthenticateWithApiKeyAsync Tests

    [Fact]
    public async Task AuthenticateWithApiKeyAsync_ValidApiKey_ReturnsTokenResponse()
    {
        // Arrange
        var apiKey = "lbb_test123";
        var client = new Client
        {
            Id = 1,
            ClientId = "client_test",
            ApiKey = apiKey,
            Name = "Test Agency",
            RealStateAgencyId = 1,
            IsActive = true,
            RealStateAgency = new RealStateAgency
            {
                Id = 1,
                UniqueId = Guid.NewGuid()
            }
        };

        _mockClientRepository.Setup(r => r.GetByApiKeyAsync(apiKey))
            .ReturnsAsync(client);

        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync(client.ClientId))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _clientService.AuthenticateWithApiKeyAsync(apiKey);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(3600, result.ExpiresIn);

        _mockClientRepository.Verify(r => r.UpdateLastUsedAsync(client.ClientId), Times.Once);
    }

    [Fact]
    public async Task AuthenticateWithApiKeyAsync_InvalidApiKey_ReturnsNull()
    {
        // Arrange
        var apiKey = "invalid_key";

        _mockClientRepository.Setup(r => r.GetByApiKeyAsync(apiKey))
            .ReturnsAsync((Client?)null);

        // Act
        var result = await _clientService.AuthenticateWithApiKeyAsync(apiKey);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region RegenerateApiKeyAsync Tests

    [Fact]
    public async Task RegenerateApiKeyAsync_ValidCredentials_ReturnsNewApiKey()
    {
        // Arrange
        var request = new RegenerateApiKeyRequest
        {
            ClientId = "client_test",
            ClientSecret = "secret_test"
        };

        var client = new Client
        {
            Id = 1,
            ClientId = "client_test",
            ClientSecret = "secret_test",
            ApiKey = "old_key",
            Name = "Test Client",
            RealStateAgencyId = 1,
            RealStateAgency = new RealStateAgency
            {
                Id = 1,
                Information = new RealStateAgencyInformation { Name = "Test Agency" }
            }
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync(request.ClientId, request.ClientSecret))
            .ReturnsAsync(true);

        _mockClientRepository.Setup(r => r.GetByClientIdAsync(request.ClientId))
            .ReturnsAsync(client);

        _mockClientRepository.Setup(r => r.GetByRealStateAgencyIdAsync(1))
            .ReturnsAsync(client);

        _mockClientRepository.Setup(r => r.ApiKeyExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        _mockClientRepository.Setup(r => r.Update(It.IsAny<Client>()));

        // Act
        var result = await _clientService.RegenerateApiKeyAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual("old_key", result.ApiKey);
        Assert.StartsWith("lbb_", result.ApiKey);

        _mockClientRepository.Verify(r => r.Update(It.IsAny<Client>()), Times.Once);
    }

    [Fact]
    public async Task RegenerateApiKeyAsync_InvalidCredentials_ReturnsNull()
    {
        // Arrange
        var request = new RegenerateApiKeyRequest
        {
            ClientId = "client_test",
            ClientSecret = "wrong_secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync(request.ClientId, request.ClientSecret))
            .ReturnsAsync(false);

        // Act
        var result = await _clientService.RegenerateApiKeyAsync(request);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region GetByExternalIdAsync Tests

    [Fact]
    public async Task GetByExternalIdAsync_ValidExternalId_ReturnsClient()
    {
        // Arrange
        var externalId = "wp_123";
        var client = new Client
        {
            Id = 1,
            ClientId = "client_test",
            RealStateAgencyId = 1,
            RealStateAgency = new RealStateAgency
            {
                Id = 1,
                ExternalId = externalId,
                Information = new RealStateAgencyInformation { Name = "Test Agency" }
            }
        };

        _mockClientRepository.Setup(r => r.GetByExternalIdAsync(externalId))
            .ReturnsAsync(client);

        // Act
        var result = await _clientService.GetByExternalIdAsync(externalId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(externalId, result.RealStateAgency.ExternalId);
    }

    [Fact]
    public async Task GetByExternalIdAsync_InvalidExternalId_ReturnsNull()
    {
        // Arrange
        var externalId = "nonexistent";

        _mockClientRepository.Setup(r => r.GetByExternalIdAsync(externalId))
            .ReturnsAsync((Client?)null);

        // Act
        var result = await _clientService.GetByExternalIdAsync(externalId);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region DeactivateClientAsync Tests

    [Fact]
    public async Task DeactivateClientAsync_ValidClientId_ReturnsTrue()
    {
        // Arrange
        var clientId = "client_test";
        var client = new Client
        {
            Id = 1,
            ClientId = clientId,
            IsActive = true
        };

        _mockClientRepository.Setup(r => r.GetByClientIdAsync(clientId))
            .ReturnsAsync(client);

        _mockClientRepository.Setup(r => r.Update(It.IsAny<Client>()));

        // Act
        var result = await _clientService.DeactivateClientAsync(clientId);

        // Assert
        Assert.True(result);
        _mockClientRepository.Verify(r => r.Update(It.Is<Client>(c => c.IsActive == false)), Times.Once);
    }

    [Fact]
    public async Task DeactivateClientAsync_InvalidClientId_ReturnsFalse()
    {
        // Arrange
        var clientId = "nonexistent";

        _mockClientRepository.Setup(r => r.GetByClientIdAsync(clientId))
            .ReturnsAsync((Client?)null);

        // Act
        var result = await _clientService.DeactivateClientAsync(clientId);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region GetAllActiveClientsAsync Tests

    [Fact]
    public async Task GetAllActiveClientsAsync_ReturnsOnlyActiveClients()
    {
        // Arrange
        var allClients = new List<Client>
        {
            new Client { Id = 1, IsActive = true, IsDeleted = false },
            new Client { Id = 2, IsActive = false, IsDeleted = false },
            new Client { Id = 3, IsActive = true, IsDeleted = true },
            new Client { Id = 4, IsActive = true, IsDeleted = false }
        };

        _mockClientRepository.Setup(r => r.GetAllAsync())
            .ReturnsAsync(allClients);

        // Act
        var result = await _clientService.GetAllActiveClientsAsync();

        // Assert
        Assert.Equal(2, result.Count());
        Assert.All(result, c => Assert.True(c.IsActive && !c.IsDeleted));
    }

    #endregion
}
