using System.Text.Json;

namespace FiancaAluguel.Service;

public interface IClicksignService
{
    Task<string?> CriarEnvelopeAsync(string nome, CancellationToken ct = default);
    Task<string?> EnviarDocumentoPdfAsync(string envelopeId, string filename, byte[] pdfBytes, CancellationToken ct = default);
    Task<string?> AdicionarSignatarioAsync(string envelopeId, string nome, string email, CancellationToken ct = default);
    Task<bool> CriarRequisitoQualificacaoAsync(string envelopeId, string documentId, string signerId, string role, CancellationToken ct = default);
    Task<bool> CriarRequisitoAutenticacaoAsync(string envelopeId, string documentId, string signerId, string auth, CancellationToken ct = default);
    Task<bool> AtivarEnvelopeAsync(string envelopeId, CancellationToken ct = default);
    Task<bool> DispararNotificacoesAsync(string envelopeId, CancellationToken ct = default);
}


