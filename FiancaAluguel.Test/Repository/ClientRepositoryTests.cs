using FiancaAluguel.DataAccess;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Repository;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FiancaAluguel.Test.Repository;

public class ClientRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ClientRepository _repository;

    public ClientRepositoryTests()
    {
        // Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new ClientRepository(_context);

        // Seed test data
        SeedTestData();
    }

    #region GetByClientIdAsync Tests

    [Fact]
    public async Task GetByClientIdAsync_ExistingActiveClient_ReturnsClient()
    {
        // Arrange
        var clientId = "existing-client";

        // Act
        var result = await _repository.GetByClientIdAsync(clientId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(clientId, result.ClientId);
        Assert.True(result.IsActive);
        Assert.False(result.IsDeleted);
    }

    [Fact]
    public async Task GetByClientIdAsync_NonExistingClient_ReturnsNull()
    {
        // Arrange
        var clientId = "non-existing-client";

        // Act
        var result = await _repository.GetByClientIdAsync(clientId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByClientIdAsync_InactiveClient_ReturnsNull()
    {
        // Arrange
        var clientId = "inactive-client";

        // Act
        var result = await _repository.GetByClientIdAsync(clientId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByClientIdAsync_DeletedClient_ReturnsNull()
    {
        // Arrange
        var clientId = "deleted-client";

        // Act
        var result = await _repository.GetByClientIdAsync(clientId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByClientIdAsync_EmptyClientId_ReturnsNull()
    {
        // Arrange
        var clientId = "";

        // Act
        var result = await _repository.GetByClientIdAsync(clientId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByClientIdAsync_NullClientId_ReturnsNull()
    {
        // Arrange
        string? clientId = null;

        // Act
        var result = await _repository.GetByClientIdAsync(clientId!);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region ValidateClientCredentialsAsync Tests

    [Fact]
    public async Task ValidateClientCredentialsAsync_ValidCredentials_ReturnsTrue()
    {
        // Arrange
        var clientId = "existing-client";
        var clientSecret = "valid-secret";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_InvalidClientId_ReturnsFalse()
    {
        // Arrange
        var clientId = "non-existing-client";
        var clientSecret = "valid-secret";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_InvalidClientSecret_ReturnsFalse()
    {
        // Arrange
        var clientId = "existing-client";
        var clientSecret = "invalid-secret";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_InactiveClient_ReturnsFalse()
    {
        // Arrange
        var clientId = "inactive-client";
        var clientSecret = "valid-secret";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_DeletedClient_ReturnsFalse()
    {
        // Arrange
        var clientId = "deleted-client";
        var clientSecret = "valid-secret";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_EmptyCredentials_ReturnsFalse()
    {
        // Arrange
        var clientId = "";
        var clientSecret = "";

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId, clientSecret);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateClientCredentialsAsync_NullCredentials_ReturnsFalse()
    {
        // Arrange
        string? clientId = null;
        string? clientSecret = null;

        // Act
        var result = await _repository.ValidateClientCredentialsAsync(clientId!, clientSecret!);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region UpdateLastUsedAsync Tests

    [Fact]
    public async Task UpdateLastUsedAsync_ExistingClient_UpdatesLastUsedAt()
    {
        // Arrange
        var clientId = "existing-client";
        var client = await _repository.GetByClientIdAsync(clientId);
        Assert.NotNull(client);
        var originalLastUsed = client.LastUsedAt;

        // Act
        await _repository.UpdateLastUsedAsync(clientId);

        // Assert
        await _context.Entry(client).ReloadAsync();
        Assert.NotNull(client.LastUsedAt);
        Assert.True(client.LastUsedAt > originalLastUsed || originalLastUsed == null);
        Assert.NotNull(client.UpdatedAt);
    }

    [Fact]
    public async Task UpdateLastUsedAsync_NonExistingClient_DoesNotThrow()
    {
        // Arrange
        var clientId = "non-existing-client";

        // Act & Assert
        await _repository.UpdateLastUsedAsync(clientId);
        // Should not throw exception
    }

    [Fact]
    public async Task UpdateLastUsedAsync_InactiveClient_DoesNotUpdate()
    {
        // Arrange
        var clientId = "inactive-client";
        var inactiveClient = _context.Clients.FirstOrDefault(c => c.ClientId == clientId);
        Assert.NotNull(inactiveClient);
        var originalLastUsed = inactiveClient.LastUsedAt;
        var originalUpdatedAt = inactiveClient.UpdatedAt;

        // Act
        await _repository.UpdateLastUsedAsync(clientId);

        // Assert
        await _context.Entry(inactiveClient).ReloadAsync();
        Assert.Equal(originalLastUsed, inactiveClient.LastUsedAt);
        Assert.Equal(originalUpdatedAt, inactiveClient.UpdatedAt);
    }

    [Fact]
    public async Task UpdateLastUsedAsync_DeletedClient_DoesNotUpdate()
    {
        // Arrange
        var clientId = "deleted-client";
        var deletedClient = _context.Clients.FirstOrDefault(c => c.ClientId == clientId);
        Assert.NotNull(deletedClient);
        var originalLastUsed = deletedClient.LastUsedAt;
        var originalUpdatedAt = deletedClient.UpdatedAt;

        // Act
        await _repository.UpdateLastUsedAsync(clientId);

        // Assert
        await _context.Entry(deletedClient).ReloadAsync();
        Assert.Equal(originalLastUsed, deletedClient.LastUsedAt);
        Assert.Equal(originalUpdatedAt, deletedClient.UpdatedAt);
    }

    #endregion

    #region Repository Base Methods Tests

    [Fact]
    public async Task AddAsync_ValidClient_AddsToDatabase()
    {
        // Arrange
        var newClient = new Client
        {
            ClientId = "new-test-client",
            ClientSecret = "new-test-secret",
            Name = "New Test Client",
            Description = "New test client",
            IsActive = true
        };

        // Act
        await _repository.AddAsync(newClient);
        await _context.SaveChangesAsync();

        // Assert
        var addedClient = await _context.Clients.FirstOrDefaultAsync(c => c.ClientId == "new-test-client");
        Assert.NotNull(addedClient);
        Assert.Equal("new-test-client", addedClient.ClientId);
        Assert.Equal("new-test-secret", addedClient.ClientSecret);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingClient_ReturnsClient()
    {
        // Arrange
        var client = _context.Clients.First();

        // Act
        var result = await _repository.GetByIdAsync(client.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(client.Id, result.Id);
        Assert.Equal(client.ClientId, result.ClientId);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingClient_ReturnsNull()
    {
        // Arrange
        var nonExistingId = 99999L;

        // Act
        var result = await _repository.GetByIdAsync(nonExistingId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllClients()
    {
        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        var clients = result.ToList();
        Assert.Equal(4, clients.Count); // 4 clients in seed data (including deleted)
        // GetAllAsync returns all clients, not filtered by IsDeleted
    }

    [Fact]
    public async Task Update_ExistingClient_UpdatesClient()
    {
        // Arrange
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.ClientId == "existing-client");
        Assert.NotNull(client);
        var originalName = client.Name;
        client.Name = "Updated Name";

        // Act
        _repository.Update(client);
        await _context.SaveChangesAsync();

        // Assert
        await _context.Entry(client).ReloadAsync();
        Assert.Equal("Updated Name", client.Name);
        Assert.NotEqual(originalName, client.Name);
        // UpdatedAt is set by the entity itself, not by EF Core automatically
        // So we just verify the name was updated
    }

    [Fact]
    public async Task Delete_ExistingClient_HardDeletesClient()
    {
        // Arrange
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.ClientId == "existing-client");
        Assert.NotNull(client);

        // Act
        _repository.Delete(client);
        await _context.SaveChangesAsync();

        // Assert - Client should be removed from database (hard delete)
        var deletedClient = await _context.Clients.FirstOrDefaultAsync(c => c.ClientId == "existing-client");
        Assert.Null(deletedClient);
    }

    #endregion

    #region Helper Methods

    private void SeedTestData()
    {
        var clients = new List<Client>
        {
            new Client
            {
                Id = 1,
                UniqueId = Guid.NewGuid(),
                ClientId = "existing-client",
                ClientSecret = "valid-secret",
                Name = "Existing Test Client",
                Description = "Active client for testing",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Client
            {
                Id = 2,
                UniqueId = Guid.NewGuid(),
                ClientId = "inactive-client",
                ClientSecret = "valid-secret",
                Name = "Inactive Test Client",
                Description = "Inactive client for testing",
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            },
            new Client
            {
                Id = 3,
                UniqueId = Guid.NewGuid(),
                ClientId = "deleted-client",
                ClientSecret = "valid-secret",
                Name = "Deleted Test Client",
                Description = "Deleted client for testing",
                IsActive = true,
                IsDeleted = true,
                DeletedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            },
            new Client
            {
                Id = 4,
                UniqueId = Guid.NewGuid(),
                ClientId = "another-client",
                ClientSecret = "another-secret",
                Name = "Another Test Client",
                Description = "Another active client for testing",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        _context.Clients.AddRange(clients);
        _context.SaveChanges();
    }

    #endregion

    #region IDisposable Implementation

    public void Dispose()
    {
        _context.Dispose();
    }

    #endregion
}
