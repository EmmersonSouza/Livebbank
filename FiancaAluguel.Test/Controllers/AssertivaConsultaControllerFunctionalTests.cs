using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FiancaAluguel.Common.Models;
using FiancaAluguel.Service;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FiancaAluguel.Test.Controllers;

public class AssertivaConsultaControllerFunctionalTests : BaseTest
{
    [Fact]
    public async Task Get_ConsultaPessoaFisica_Found_ReturnsOk()
    {
        // Arrange
        var mockService = new Mock<IAssertivaService>();
        var cadastro = JsonDocument.Parse("{\"nome\":\"Joao\"}").RootElement;
        var score = JsonDocument.Parse("{\"valor\":750}").RootElement;
        mockService
            .Setup(s => s.ConsultarPessoaFisicaMixAsync("12345678901", It.IsAny<CancellationToken>()))
            .ReturnsAsync((cadastro, score));

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IAssertivaService>(mockService.Object);
            });
        });

        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/AssertivaConsulta/ConsultaPessoaFisica/12345678901");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(apiResponse);
        Assert.True(apiResponse!.Success);
        Assert.Equal(200, apiResponse.StatusCode);
        Assert.Equal("Consulta PF realizada com sucesso", apiResponse.Message);
    }

    [Fact]
    public async Task Get_ConsultaPessoaJuridica_NotFound_Returns404()
    {
        // Arrange
        var mockService = new Mock<IAssertivaService>();
        mockService
            .Setup(s => s.ConsultarPessoaJuridicaMixAsync("11111111000111", It.IsAny<CancellationToken>()))
            .ReturnsAsync(((JsonElement cadastro, JsonElement score)?)null);

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IAssertivaService>(mockService.Object);
            });
        });

        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/AssertivaConsulta/ConsultaPessoaJuridica/11111111000111");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(apiResponse);
        Assert.False(apiResponse!.Success);
        Assert.Equal(404, apiResponse.StatusCode);
    }
}


