using Microsoft.AspNetCore.Mvc.Testing;
using FiancaAluguel.Test.Helpers;
using Xunit;

namespace FiancaAluguel.Test;

public class BaseTest : IDisposable
{
    protected readonly HttpClient _client;
    protected readonly WebApplicationFactory<Program> _factory;

    public BaseTest()
    {
        _factory = new TestWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// Gera um token JWT válido para testes
    /// </summary>
    protected string GenerateTestToken(string clientId = "test-client")
    {
        return TestAuthHelper.GenerateTestToken(clientId);
    }

    /// <summary>
    /// Cria um HttpClient autenticado com token JWT
    /// </summary>
    protected HttpClient CreateAuthenticatedClient(string clientId = "test-client")
    {
        var client = _factory.CreateClient();
        var token = GenerateTestToken(clientId);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
