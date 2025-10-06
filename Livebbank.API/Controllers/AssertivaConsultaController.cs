using System.Text.Json;
using FiancaAluguel.Common.Models;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssertivaConsultaController : ControllerBase
{
    private readonly IAssertivaService _assertivaService;

    public AssertivaConsultaController(IAssertivaService assertivaService)
    {
        _assertivaService = assertivaService;
    }

    [HttpGet("ConsultaPessoaFisica/{cpf}")]
    public async Task<ActionResult<ApiResponse<object>>> ConsultaPessoaFisica(string cpf, CancellationToken cancellationToken)
    {
        var result = await _assertivaService.ConsultarPessoaFisicaMixAsync(cpf, cancellationToken);
        if (result == null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("CPF não localizado ou dados indisponíveis", 404));
        }

        var (cadastro, score) = result.Value;
        var response = new
        {
            cadastro,
            score
        };

        return Ok(ApiResponse<object>.SuccessResponse(response, "Consulta PF realizada com sucesso"));
    }

    [HttpGet("ConsultaPessoaJuridica/{cnpj}")]
    public async Task<ActionResult<ApiResponse<object>>> ConsultaPessoaJuridica(string cnpj, CancellationToken cancellationToken)
    {
        var result = await _assertivaService.ConsultarPessoaJuridicaMixAsync(cnpj, cancellationToken);
        if (result == null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("CNPJ não localizado ou dados indisponíveis", 404));
        }

        var (cadastro, score) = result.Value;
        var response = new
        {
            cadastro,
            score
        };

        return Ok(ApiResponse<object>.SuccessResponse(response, "Consulta PJ realizada com sucesso"));
    }
}


