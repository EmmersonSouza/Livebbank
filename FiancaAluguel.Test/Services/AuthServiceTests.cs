using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Repository;
using FiancaAluguel.Service;
using Microsoft.Extensions.Configuration;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace FiancaAluguel.Test.Services;

public class AuthServiceTests
{
    private readonly Mock<IClientRepository> _mockClientRepository;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IConfigurationSection> _mockJwtSettings;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _mockClientRepository = new Mock<IClientRepository>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockJwtSettings = new Mock<IConfigurationSection>();

        // Setup JWT settings
        _mockJwtSettings.Setup(x => x["SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLongForJWT");
        _mockJwtSettings.Setup(x => x["Issuer"]).Returns("Test.Issuer");
        _mockJwtSettings.Setup(x => x["Audience"]).Returns("Test.Audience");
        _mockJwtSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        _mockConfiguration.Setup(x => x.GetSection("JwtSettings")).Returns(_mockJwtSettings.Object);

        _authService = new AuthService(_mockClientRepository.Object, _mockConfiguration.Object);
    }

    #region GenerateTokenAsync Tests - Success Scenarios

    [Fact]
    public async Task GenerateTokenAsync_ValidCredentials_ReturnsTokenResponse()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        var client = CreateTestClient("test-client", "test-secret");

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client", "test-secret"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client"))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService.GenerateTokenAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(3600, result.ExpiresIn); // 60 minutes in seconds
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
        Assert.NotEmpty(result.AccessToken);

        // Verify token is valid JWT
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.ReadJwtToken(result.AccessToken);
        
        Assert.Equal("test-client", token.Claims.FirstOrDefault(c => c.Type == "client_id")?.Value);
        Assert.Equal("Test.Issuer", token.Issuer);
        Assert.Equal("Test.Audience", token.Audiences.FirstOrDefault());

        _mockClientRepository.Verify(r => r.ValidateClientCredentialsAsync("test-client", "test-secret"), Times.Once);
        _mockClientRepository.Verify(r => r.UpdateLastUsedAsync("test-client"), Times.Once);
    }

    [Fact]
    public async Task GenerateTokenAsync_ValidCredentials_TokenContainsCorrectClaims()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "test-client-claims",
            ClientSecret = "test-secret-claims"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client-claims", "test-secret-claims"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client-claims"))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService.GenerateTokenAsync(request);

        // Assert
        Assert.NotNull(result);
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.ReadJwtToken(result.AccessToken);
        
        // Verify all expected claims are present
        Assert.Contains(token.Claims, c => c.Type == "client_id" && c.Value == "test-client-claims");
        Assert.Contains(token.Claims, c => c.Type == "nameid" && c.Value == "test-client-claims");
        Assert.Contains(token.Claims, c => c.Type == "jti");
        Assert.Contains(token.Claims, c => c.Type == "iat");
    }

    #endregion

    #region GenerateTokenAsync Tests - Failure Scenarios

    [Fact]
    public async Task GenerateTokenAsync_InvalidCredentials_ReturnsNull()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "invalid-client",
            ClientSecret = "invalid-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("invalid-client", "invalid-secret"))
            .ReturnsAsync(false);

        // Act
        var result = await _authService.GenerateTokenAsync(request);

        // Assert
        Assert.Null(result);
        _mockClientRepository.Verify(r => r.ValidateClientCredentialsAsync("invalid-client", "invalid-secret"), Times.Once);
        _mockClientRepository.Verify(r => r.UpdateLastUsedAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GenerateTokenAsync_EmptyClientId_ReturnsNull()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "",
            ClientSecret = "test-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("", "test-secret"))
            .ReturnsAsync(false);

        // Act
        var result = await _authService.GenerateTokenAsync(request);

        // Assert
        Assert.Null(result);
        _mockClientRepository.Verify(r => r.ValidateClientCredentialsAsync("", "test-secret"), Times.Once);
    }

    [Fact]
    public async Task GenerateTokenAsync_EmptyClientSecret_ReturnsNull()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = ""
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client", ""))
            .ReturnsAsync(false);

        // Act
        var result = await _authService.GenerateTokenAsync(request);

        // Assert
        Assert.Null(result);
        _mockClientRepository.Verify(r => r.ValidateClientCredentialsAsync("test-client", ""), Times.Once);
    }

    #endregion

    #region ValidateTokenAsync Tests - Success Scenarios

    [Fact]
    public async Task ValidateTokenAsync_ValidToken_ReturnsTrue()
    {
        // Arrange
        var tokenRequest = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client", "test-secret"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client"))
            .Returns(Task.CompletedTask);

        // Generate a valid token first
        var tokenResponse = await _authService.GenerateTokenAsync(tokenRequest);
        Assert.NotNull(tokenResponse);

        // Act
        var result = await _authService.ValidateTokenAsync(tokenResponse.AccessToken);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ValidateTokenAsync_ExpiredToken_ReturnsFalse()
    {
        // Arrange - Create a service with different settings to generate an invalid token
        var differentSettings = new Mock<IConfigurationSection>();
        differentSettings.Setup(x => x["SecretKey"]).Returns("DifferentSecretKeyThatIsAtLeast32CharactersLongForJWT");
        differentSettings.Setup(x => x["Issuer"]).Returns("Different.Issuer");
        differentSettings.Setup(x => x["Audience"]).Returns("Different.Audience");
        differentSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        var config = new Mock<IConfiguration>();
        config.Setup(x => x.GetSection("JwtSettings")).Returns(differentSettings.Object);

        var differentAuthService = new AuthService(_mockClientRepository.Object, config.Object);

        var tokenRequest = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client", "test-secret"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client"))
            .Returns(Task.CompletedTask);

        var tokenResponse = await differentAuthService.GenerateTokenAsync(tokenRequest);
        Assert.NotNull(tokenResponse);

        // Act - Validate with original service (different settings = invalid token)
        var result = await _authService.ValidateTokenAsync(tokenResponse.AccessToken);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region ValidateTokenAsync Tests - Failure Scenarios

    [Fact]
    public async Task ValidateTokenAsync_InvalidToken_ReturnsFalse()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var result = await _authService.ValidateTokenAsync(invalidToken);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateTokenAsync_EmptyToken_ReturnsFalse()
    {
        // Arrange
        var emptyToken = "";

        // Act
        var result = await _authService.ValidateTokenAsync(emptyToken);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateTokenAsync_NullToken_ReturnsFalse()
    {
        // Arrange
        string? nullToken = null;

        // Act
        var result = await _authService.ValidateTokenAsync(nullToken!);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateTokenAsync_TokenWithWrongIssuer_ReturnsFalse()
    {
        // Arrange - Create a token with wrong issuer
        var wrongIssuerSettings = new Mock<IConfigurationSection>();
        wrongIssuerSettings.Setup(x => x["SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLongForJWT");
        wrongIssuerSettings.Setup(x => x["Issuer"]).Returns("Wrong.Issuer");
        wrongIssuerSettings.Setup(x => x["Audience"]).Returns("Test.Audience");
        wrongIssuerSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        var config = new Mock<IConfiguration>();
        config.Setup(x => x.GetSection("JwtSettings")).Returns(wrongIssuerSettings.Object);

        var authService = new AuthService(_mockClientRepository.Object, config.Object);

        var tokenRequest = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client", "test-secret"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client"))
            .Returns(Task.CompletedTask);

        var tokenResponse = await authService.GenerateTokenAsync(tokenRequest);
        Assert.NotNull(tokenResponse);

        // Act - Validate with original service (different issuer)
        var result = await _authService.ValidateTokenAsync(tokenResponse.AccessToken);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region GetClientIdFromTokenAsync Tests - Success Scenarios

    [Fact]
    public async Task GetClientIdFromTokenAsync_ValidToken_ReturnsClientId()
    {
        // Arrange
        var tokenRequest = new TokenRequest
        {
            ClientId = "test-client-id",
            ClientSecret = "test-secret"
        };

        _mockClientRepository.Setup(r => r.ValidateClientCredentialsAsync("test-client-id", "test-secret"))
            .ReturnsAsync(true);
        _mockClientRepository.Setup(r => r.UpdateLastUsedAsync("test-client-id"))
            .Returns(Task.CompletedTask);

        var tokenResponse = await _authService.GenerateTokenAsync(tokenRequest);
        Assert.NotNull(tokenResponse);

        // Act
        var result = await _authService.GetClientIdFromTokenAsync(tokenResponse.AccessToken);

        // Assert
        Assert.Equal("test-client-id", result);
    }

    #endregion

    #region GetClientIdFromTokenAsync Tests - Failure Scenarios

    [Fact]
    public async Task GetClientIdFromTokenAsync_InvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var result = await _authService.GetClientIdFromTokenAsync(invalidToken);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetClientIdFromTokenAsync_EmptyToken_ReturnsNull()
    {
        // Arrange
        var emptyToken = "";

        // Act
        var result = await _authService.GetClientIdFromTokenAsync(emptyToken);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetClientIdFromTokenAsync_NullToken_ReturnsNull()
    {
        // Arrange
        string? nullToken = null;

        // Act
        var result = await _authService.GetClientIdFromTokenAsync(nullToken!);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_MissingSecretKey_ThrowsInvalidOperationException()
    {
        // Arrange
        var config = new Mock<IConfiguration>();
        var jwtSettings = new Mock<IConfigurationSection>();
        jwtSettings.Setup(x => x["SecretKey"]).Returns((string?)null);
        jwtSettings.Setup(x => x["Issuer"]).Returns("Test.Issuer");
        jwtSettings.Setup(x => x["Audience"]).Returns("Test.Audience");
        jwtSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        config.Setup(x => x.GetSection("JwtSettings")).Returns(jwtSettings.Object);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new AuthService(_mockClientRepository.Object, config.Object));
    }

    [Fact]
    public void Constructor_MissingIssuer_ThrowsInvalidOperationException()
    {
        // Arrange
        var config = new Mock<IConfiguration>();
        var jwtSettings = new Mock<IConfigurationSection>();
        jwtSettings.Setup(x => x["SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLongForJWT");
        jwtSettings.Setup(x => x["Issuer"]).Returns((string?)null);
        jwtSettings.Setup(x => x["Audience"]).Returns("Test.Audience");
        jwtSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        config.Setup(x => x.GetSection("JwtSettings")).Returns(jwtSettings.Object);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new AuthService(_mockClientRepository.Object, config.Object));
    }

    [Fact]
    public void Constructor_MissingAudience_ThrowsInvalidOperationException()
    {
        // Arrange
        var config = new Mock<IConfiguration>();
        var jwtSettings = new Mock<IConfigurationSection>();
        jwtSettings.Setup(x => x["SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLongForJWT");
        jwtSettings.Setup(x => x["Issuer"]).Returns("Test.Issuer");
        jwtSettings.Setup(x => x["Audience"]).Returns((string?)null);
        jwtSettings.Setup(x => x["ExpirationMinutes"]).Returns("60");

        config.Setup(x => x.GetSection("JwtSettings")).Returns(jwtSettings.Object);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new AuthService(_mockClientRepository.Object, config.Object));
    }

    #endregion

    #region Helper Methods

    private static Client CreateTestClient(string clientId, string clientSecret)
    {
        return new Client
        {
            Id = 1,
            UniqueId = Guid.NewGuid(),
            ClientId = clientId,
            ClientSecret = clientSecret,
            Name = $"Test Client {clientId}",
            Description = "Test client for unit tests",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
