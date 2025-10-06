using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace FiancaAluguel.Test.Controllers;

/// <summary>
/// Testes de diagnóstico para verificar a configuração de autenticação
/// </summary>
public class AuthDiagnosticTests : BaseTest
{
    private readonly ITestOutputHelper _output;

    public AuthDiagnosticTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Diagnostic_CheckTokenGeneration()
    {
        // Arrange & Act
        var token = GenerateTestToken();
        
        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);
        _output.WriteLine($"Token gerado: {token.Substring(0, Math.Min(50, token.Length))}...");
    }

    [Fact]
    public async Task Diagnostic_CheckAuthenticatedRequest()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        
        // Act
        var response = await client.GetAsync("/api/RealStateAgency");
        var content = await response.Content.ReadAsStringAsync();
        
        // Assert
        _output.WriteLine($"Status Code: {response.StatusCode}");
        _output.WriteLine($"Response: {content.Substring(0, Math.Min(200, content.Length))}");
        _output.WriteLine($"Authorization Header: {client.DefaultRequestHeaders.Authorization}");
        
        // O teste passa independente do resultado, apenas para diagnóstico
        Assert.True(true);
    }

    [Fact]
    public async Task Diagnostic_CheckUnauthenticatedRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        
        // Act
        var response = await client.GetAsync("/api/RealStateAgency");
        
        // Assert
        _output.WriteLine($"Status Code sem auth: {response.StatusCode}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
