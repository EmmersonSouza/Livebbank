using System.Text;
using FiancaAluguel.Common.Models;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClicksignController : ControllerBase
{
    private readonly IClicksignService _clicksign;

    public ClicksignController(IClicksignService clicksign)
    {
        _clicksign = clicksign;
    }

    [HttpPost("envelopes")] // cria envelope
    public async Task<ActionResult<ApiResponse<string>>> CriarEnvelope([FromBody] string nome)
    {
        var id = await _clicksign.CriarEnvelopeAsync(nome);
        if (id == null) return StatusCode(502, ApiResponse<string>.ErrorResponse("Falha ao criar envelope", 502));
        return Ok(ApiResponse<string>.SuccessResponse(id, "Envelope criado"));
    }

    public class UploadPdfRequest
    {
        public required string EnvelopeId { get; set; }
        public required string Filename { get; set; }
        public required string Html { get; set; }
    }

    [HttpPost("documents")] // gera PDF do HTML e envia ao envelope
    public async Task<ActionResult<ApiResponse<string>>> UploadPdf([FromBody] UploadPdfRequest req)
    {
        var pdf = PdfGenerator.RenderHtmlToPdf(req.Html);
        var docId = await _clicksign.EnviarDocumentoPdfAsync(req.EnvelopeId, req.Filename, pdf);
        if (docId == null) return StatusCode(502, ApiResponse<string>.ErrorResponse("Falha ao enviar documento", 502));
        return Ok(ApiResponse<string>.SuccessResponse(docId, "Documento enviado"));
    }

    public class AddSignerRequest
    {
        public required string EnvelopeId { get; set; }
        public required string Nome { get; set; }
        public required string Email { get; set; }
    }

    [HttpPost("signers")] // cria signatário no envelope
    public async Task<ActionResult<ApiResponse<string>>> AdicionarSignatario([FromBody] AddSignerRequest req)
    {
        var signerId = await _clicksign.AdicionarSignatarioAsync(req.EnvelopeId, req.Nome, req.Email);
        if (signerId == null) return StatusCode(502, ApiResponse<string>.ErrorResponse("Falha ao criar signatário", 502));
        return Ok(ApiResponse<string>.SuccessResponse(signerId, "Signatário criado"));
    }

    public class RequirementQualRequest
    {
        public required string EnvelopeId { get; set; }
        public required string DocumentId { get; set; }
        public required string SignerId { get; set; }
        public string Role { get; set; } = "sign";
    }

    [HttpPost("requirements/qualificacao")] // agree + role
    public async Task<ActionResult<ApiResponse<bool>>> CriarRequisitoQualificacao([FromBody] RequirementQualRequest req)
    {
        var ok = await _clicksign.CriarRequisitoQualificacaoAsync(req.EnvelopeId, req.DocumentId, req.SignerId, req.Role);
        if (!ok) return StatusCode(502, ApiResponse<bool>.ErrorResponse("Falha ao criar requisito de qualificação", 502));
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Requisito de qualificação criado"));
    }

    public class RequirementAuthRequest
    {
        public required string EnvelopeId { get; set; }
        public required string DocumentId { get; set; }
        public required string SignerId { get; set; }
        public string Auth { get; set; } = "email";
    }

    [HttpPost("requirements/autenticacao")] // provide_evidence + auth
    public async Task<ActionResult<ApiResponse<bool>>> CriarRequisitoAutenticacao([FromBody] RequirementAuthRequest req)
    {
        var ok = await _clicksign.CriarRequisitoAutenticacaoAsync(req.EnvelopeId, req.DocumentId, req.SignerId, req.Auth);
        if (!ok) return StatusCode(502, ApiResponse<bool>.ErrorResponse("Falha ao criar requisito de autenticação", 502));
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Requisito de autenticação criado"));
    }

    [HttpPatch("envelopes/{id}/ativar")] // status running
    public async Task<ActionResult<ApiResponse<bool>>> AtivarEnvelope(string id)
    {
        var ok = await _clicksign.AtivarEnvelopeAsync(id);
        if (!ok) return StatusCode(502, ApiResponse<bool>.ErrorResponse("Falha ao ativar envelope", 502));
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Envelope ativado"));
    }

    [HttpPost("envelopes/{id}/notifications")] // dispara notificação
    public async Task<ActionResult<ApiResponse<bool>>> NotificarEnvelope(string id)
    {
        var ok = await _clicksign.DispararNotificacoesAsync(id);
        if (!ok) return StatusCode(502, ApiResponse<bool>.ErrorResponse("Falha ao notificar envelope", 502));
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Notificações enviadas"));
    }
}


