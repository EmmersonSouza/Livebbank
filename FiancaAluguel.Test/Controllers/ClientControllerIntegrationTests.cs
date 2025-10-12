using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.Models.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace FiancaAluguel.Test.Controllers;

[Trait("Category", "Integration")]
public class ClientControllerIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public ClientControllerIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    #region Onboarding Tests

    [Fact]
    public async Task OnboardAgency_ValidRequest_ReturnsSuccess()
    {
        // Arrange
        var request = new AgencyOnboardingRequest
        {
            AgencyName = "Integration Test Agency",
            Cnpj = Guid.NewGuid().ToString("N").Substring(0, 14), // Unique CNPJ
            Email = "integration@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP",
            ExternalId = $"test_{Guid.NewGuid():N}"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/onboard", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AgencyOnboardingResponse>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(request.AgencyName, result.Data.AgencyName);
        Assert.Equal(request.ExternalId, result.Data.ExternalId);
        Assert.NotNull(result.Data.ClientId);
        Assert.NotNull(result.Data.ClientSecret);
        Assert.NotNull(result.Data.ApiKey);
        Assert.StartsWith("client_", result.Data.ClientId);
        Assert.StartsWith("lbb_", result.Data.ApiKey);
    }

    [Fact]
    public async Task OnboardAgency_DuplicateCnpj_ReturnsConflict()
    {
        // Arrange
        var cnpj = Guid.NewGuid().ToString("N").Substring(0, 14);
        var request1 = new AgencyOnboardingRequest
        {
            AgencyName = "First Agency",
            Cnpj = cnpj,
            Email = "first@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP"
        };

        // Create first agency
        await _client.PostAsJsonAsync("/api/client/onboard", request1);

        var request2 = new AgencyOnboardingRequest
        {
            AgencyName = "Second Agency",
            Cnpj = cnpj, // Same CNPJ
            Email = "second@test.com",
            Phone = "11987654322",
            Cep = "01234568",
            Logradouro = "Another Street",
            Numero = "456",
            Bairro = "Another Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/onboard", request2);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task OnboardAgency_InvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        var request = new AgencyOnboardingRequest
        {
            // Missing required fields
            AgencyName = "",
            Cnpj = "",
            Email = "invalid-email",
            Phone = "",
            Cep = "",
            Logradouro = "",
            Numero = "",
            Bairro = "",
            Cidade = "",
            Uf = "XXX" // Invalid UF
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/onboard", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region Authentication Tests

    [Fact]
    public async Task AuthenticateWithApiKey_ValidKey_ReturnsToken()
    {
        // Arrange - First onboard an agency
        var onboardRequest = new AgencyOnboardingRequest
        {
            AgencyName = "Auth Test Agency",
            Cnpj = Guid.NewGuid().ToString("N").Substring(0, 14),
            Email = "auth@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP"
        };

        var onboardResponse = await _client.PostAsJsonAsync("/api/client/onboard", onboardRequest);
        var onboardResult = await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<AgencyOnboardingResponse>>();
        var apiKey = onboardResult!.Data!.ApiKey;

        var authRequest = new ApiKeyAuthRequest { ApiKey = apiKey };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/auth/apikey", authRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotNull(result.Data.AccessToken);
        Assert.Equal("Bearer", result.Data.TokenType);
        Assert.True(result.Data.ExpiresIn > 0);
    }

    [Fact]
    public async Task AuthenticateWithApiKey_InvalidKey_ReturnsNotFound()
    {
        // Arrange
        var authRequest = new ApiKeyAuthRequest { ApiKey = "lbb_invalid_key_123" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/auth/apikey", authRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region Protected Endpoints Tests

    [Fact]
    public async Task GetByExternalId_WithoutAuth_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/client/external/test_123");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetByExternalId_WithValidAuth_ReturnsClient()
    {
        // Arrange - Onboard agency
        var externalId = $"test_{Guid.NewGuid():N}";
        var onboardRequest = new AgencyOnboardingRequest
        {
            AgencyName = "External ID Test Agency",
            Cnpj = Guid.NewGuid().ToString("N").Substring(0, 14),
            Email = "external@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP",
            ExternalId = externalId
        };

        var onboardResponse = await _client.PostAsJsonAsync("/api/client/onboard", onboardRequest);
        var onboardResult = await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<AgencyOnboardingResponse>>();
        
        // Get token
        var authRequest = new ApiKeyAuthRequest { ApiKey = onboardResult!.Data!.ApiKey };
        var authResponse = await _client.PostAsJsonAsync("/api/client/auth/apikey", authRequest);
        var authResult = await authResponse.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        var token = authResult!.Data!.AccessToken;

        // Add authorization header
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync($"/api/client/external/{externalId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<Client>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(externalId, result.Data.RealStateAgency?.ExternalId);
    }

    [Fact]
    public async Task DeactivateClient_WithValidAuth_DeactivatesClient()
    {
        // Arrange - Onboard agency
        var onboardRequest = new AgencyOnboardingRequest
        {
            AgencyName = "Deactivate Test Agency",
            Cnpj = Guid.NewGuid().ToString("N").Substring(0, 14),
            Email = "deactivate@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP"
        };

        var onboardResponse = await _client.PostAsJsonAsync("/api/client/onboard", onboardRequest);
        var onboardResult = await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<AgencyOnboardingResponse>>();
        var clientId = onboardResult!.Data!.ClientId;
        
        // Get token
        var authRequest = new ApiKeyAuthRequest { ApiKey = onboardResult.Data.ApiKey };
        var authResponse = await _client.PostAsJsonAsync("/api/client/auth/apikey", authRequest);
        var authResult = await authResponse.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        var token = authResult!.Data!.AccessToken;

        // Add authorization header
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.PostAsync($"/api/client/deactivate/{clientId}", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
    }

    #endregion

    #region Credential Regeneration Tests

    [Fact]
    public async Task RegenerateApiKey_ValidCredentials_ReturnsNewKey()
    {
        // Arrange - Onboard agency
        var onboardRequest = new AgencyOnboardingRequest
        {
            AgencyName = "Regenerate Test Agency",
            Cnpj = Guid.NewGuid().ToString("N").Substring(0, 14),
            Email = "regenerate@test.com",
            Phone = "11987654321",
            Cep = "01234567",
            Logradouro = "Test Street",
            Numero = "123",
            Bairro = "Test Neighborhood",
            Cidade = "São Paulo",
            Uf = "SP"
        };

        var onboardResponse = await _client.PostAsJsonAsync("/api/client/onboard", onboardRequest);
        var onboardResult = await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<AgencyOnboardingResponse>>();
        var oldApiKey = onboardResult!.Data!.ApiKey;
        
        // Get token
        var authRequest = new ApiKeyAuthRequest { ApiKey = oldApiKey };
        var authResponse = await _client.PostAsJsonAsync("/api/client/auth/apikey", authRequest);
        var authResult = await authResponse.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        var token = authResult!.Data!.AccessToken;

        // Add authorization header
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var regenerateRequest = new RegenerateApiKeyRequest
        {
            ClientId = onboardResult.Data.ClientId,
            ClientSecret = onboardResult.Data.ClientSecret
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/client/regenerate-apikey", regenerateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ClientCredentialsResponse>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEqual(oldApiKey, result.Data.ApiKey);
        Assert.StartsWith("lbb_", result.Data.ApiKey);
    }

    #endregion
}
