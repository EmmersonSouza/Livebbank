using System.Net;
using System.Net.Http.Json;
using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FiancaAluguel.Test.Controllers;

public class AuthControllerFunctionalTests : BaseTest
{
    [Fact]
    public async Task Post_Token_ValidCredentials_ReturnsOk()
    {
        // Arrange
        var mockAuth = new Mock<IAuthService>();
        mockAuth
            .Setup(s => s.GenerateTokenAsync(It.Is<TokenRequest>(r => r.ClientId == "valid" && r.ClientSecret == "secret")))
            .ReturnsAsync(new TokenResponse
            {
                AccessToken = "test.jwt",
                TokenType = "Bearer",
                ExpiresIn = 3600,
                ExpiresAt = DateTime.UtcNow.AddMinutes(60)
            });

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IAuthService>(mockAuth.Object);
            });
        });

        var client = factory.CreateClient();

        var req = new TokenRequest { ClientId = "valid", ClientSecret = "secret" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/token", req);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        Assert.NotNull(apiResponse);
        Assert.True(apiResponse!.Success);
        Assert.Equal(200, apiResponse.StatusCode);
        Assert.Equal("Token gerado com sucesso", apiResponse.Message);
        Assert.NotNull(apiResponse.Data);
        Assert.Equal("test.jwt", apiResponse.Data!.AccessToken);
    }

    [Fact]
    public async Task Post_Token_InvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var mockAuth = new Mock<IAuthService>();
        mockAuth
            .Setup(s => s.GenerateTokenAsync(It.IsAny<TokenRequest>()))
            .ReturnsAsync((TokenResponse?)null);

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IAuthService>(mockAuth.Object);
            });
        });

        var client = factory.CreateClient();

        var req = new TokenRequest { ClientId = "bad", ClientSecret = "bad" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/token", req);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<TokenResponse>>();
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse!.Success);
        Assert.Equal(401, apiResponse.StatusCode);
    }
}


