using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using Xunit;

namespace FiancaAluguel.Test.Controllers;

public class AuthControllerSimpleTests
{
    private readonly Mock<IAuthService> _mockAuthService;
    private readonly Mock<ILogger<Livebbank.API.Controllers.AuthController>> _mockLogger;
    private readonly Livebbank.API.Controllers.AuthController _controller;

    public AuthControllerSimpleTests()
    {
        _mockAuthService = new Mock<IAuthService>();
        _mockLogger = new Mock<ILogger<Livebbank.API.Controllers.AuthController>>();
        _controller = new Livebbank.API.Controllers.AuthController(_mockAuthService.Object);
    }

    #region GenerateToken Tests - Success Scenarios

    [Fact]
    public async Task GenerateToken_ValidRequest_ReturnsSuccessResponse()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        var expectedResponse = new TokenResponse
        {
            AccessToken = "test.jwt.token",
            TokenType = "Bearer",
            ExpiresIn = 3600,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60)
        };

        _mockAuthService.Setup(s => s.GenerateTokenAsync(It.IsAny<TokenRequest>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.GenerateToken(request);

        // Assert
        Assert.IsType<OkObjectResult>(result.Result);
        var okResult = result.Result as OkObjectResult;
        Assert.Equal((int)HttpStatusCode.OK, okResult!.StatusCode);

        var apiResponse = okResult.Value as ApiResponse<TokenResponse>;
        Assert.NotNull(apiResponse);
        Assert.True(apiResponse.Success);
        Assert.Equal(200, apiResponse.StatusCode);
        Assert.Equal("Token gerado com sucesso", apiResponse.Message);
        Assert.NotNull(apiResponse.Data);
        Assert.Equal(expectedResponse.AccessToken, apiResponse.Data.AccessToken);

        _mockAuthService.Verify(s => s.GenerateTokenAsync(It.Is<TokenRequest>(r => 
            r.ClientId == "test-client" && r.ClientSecret == "test-secret")), Times.Once);
    }

    #endregion

    #region GenerateToken Tests - Failure Scenarios

    [Fact]
    public async Task GenerateToken_InvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "invalid-client",
            ClientSecret = "invalid-secret"
        };

        _mockAuthService.Setup(s => s.GenerateTokenAsync(It.IsAny<TokenRequest>()))
            .ReturnsAsync((TokenResponse?)null);

        // Act
        var result = await _controller.GenerateToken(request);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var unauthorizedResult = result.Result as UnauthorizedObjectResult;
        Assert.Equal((int)HttpStatusCode.Unauthorized, unauthorizedResult!.StatusCode);

        var apiResponse = unauthorizedResult.Value as ApiResponse<TokenResponse>;
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Success);
        Assert.Equal(401, apiResponse.StatusCode);
        Assert.Equal("Credenciais inválidas. Verifique o ClientId e ClientSecret.", apiResponse.Message);
        Assert.Null(apiResponse.Data);

        _mockAuthService.Verify(s => s.GenerateTokenAsync(It.Is<TokenRequest>(r => 
            r.ClientId == "invalid-client" && r.ClientSecret == "invalid-secret")), Times.Once);
    }

    [Fact]
    public async Task GenerateToken_ServiceException_ReturnsInternalServerError()
    {
        // Arrange
        var request = new TokenRequest
        {
            ClientId = "test-client",
            ClientSecret = "test-secret"
        };

        _mockAuthService.Setup(s => s.GenerateTokenAsync(It.IsAny<TokenRequest>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act
        var result = await _controller.GenerateToken(request);

        // Assert
        Assert.IsType<ObjectResult>(result.Result);
        var objectResult = result.Result as ObjectResult;
        Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult!.StatusCode);

        var apiResponse = objectResult.Value as ApiResponse<TokenResponse>;
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Success);
        Assert.Equal(500, apiResponse.StatusCode);
        Assert.Equal("Erro interno do servidor ao gerar token", apiResponse.Message);
        Assert.NotNull(apiResponse.Errors);
        Assert.Contains(apiResponse.Errors, e => e.Contains("Database connection failed"));

        _mockAuthService.Verify(s => s.GenerateTokenAsync(It.IsAny<TokenRequest>()), Times.Once);
    }

    #endregion

    #region ValidateToken Tests - Success Scenarios

    [Fact]
    public async Task ValidateToken_ValidToken_ReturnsSuccessResponse()
    {
        // Arrange
        var request = new Livebbank.API.Controllers.ValidateTokenRequest
        {
            Token = "valid.jwt.token"
        };

        _mockAuthService.Setup(s => s.ValidateTokenAsync("valid.jwt.token"))
            .ReturnsAsync(true);
        _mockAuthService.Setup(s => s.GetClientIdFromTokenAsync("valid.jwt.token"))
            .ReturnsAsync("test-client");

        // Act
        var result = await _controller.ValidateToken(request);

        // Assert
        Assert.IsType<OkObjectResult>(result.Result);
        var okResult = result.Result as OkObjectResult;
        Assert.Equal((int)HttpStatusCode.OK, okResult!.StatusCode);

        var apiResponse = okResult.Value as ApiResponse<object>;
        Assert.NotNull(apiResponse);
        Assert.True(apiResponse.Success);
        Assert.Equal(200, apiResponse.StatusCode);
        Assert.Equal("Token válido", apiResponse.Message);
        Assert.NotNull(apiResponse.Data);

        _mockAuthService.Verify(s => s.ValidateTokenAsync("valid.jwt.token"), Times.Once);
        _mockAuthService.Verify(s => s.GetClientIdFromTokenAsync("valid.jwt.token"), Times.Once);
    }

    #endregion

    #region ValidateToken Tests - Failure Scenarios

    [Fact]
    public async Task ValidateToken_InvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var request = new Livebbank.API.Controllers.ValidateTokenRequest
        {
            Token = "invalid.jwt.token"
        };

        _mockAuthService.Setup(s => s.ValidateTokenAsync("invalid.jwt.token"))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.ValidateToken(request);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var unauthorizedResult = result.Result as UnauthorizedObjectResult;
        Assert.Equal((int)HttpStatusCode.Unauthorized, unauthorizedResult!.StatusCode);

        var apiResponse = unauthorizedResult.Value as ApiResponse<object>;
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Success);
        Assert.Equal(401, apiResponse.StatusCode);
        Assert.Equal("Token inválido ou expirado", apiResponse.Message);
        Assert.Null(apiResponse.Data);

        _mockAuthService.Verify(s => s.ValidateTokenAsync("invalid.jwt.token"), Times.Once);
        _mockAuthService.Verify(s => s.GetClientIdFromTokenAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ValidateToken_ServiceException_ReturnsInternalServerError()
    {
        // Arrange
        var request = new Livebbank.API.Controllers.ValidateTokenRequest
        {
            Token = "test.jwt.token"
        };

        _mockAuthService.Setup(s => s.ValidateTokenAsync("test.jwt.token"))
            .ThrowsAsync(new Exception("Token validation error"));

        // Act
        var result = await _controller.ValidateToken(request);

        // Assert
        Assert.IsType<ObjectResult>(result.Result);
        var objectResult = result.Result as ObjectResult;
        Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult!.StatusCode);

        var apiResponse = objectResult.Value as ApiResponse<object>;
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Success);
        Assert.Equal(500, apiResponse.StatusCode);
        Assert.Equal("Erro interno do servidor ao validar token", apiResponse.Message);
        Assert.NotNull(apiResponse.Errors);
        Assert.Contains(apiResponse.Errors, e => e.Contains("Token validation error"));

        _mockAuthService.Verify(s => s.ValidateTokenAsync("test.jwt.token"), Times.Once);
    }

    #endregion
}
