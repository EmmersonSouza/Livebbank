using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Service;

/// <summary>
/// Interface para integração com a API da Assertiva Soluções
/// </summary>
public interface IAssertivaService
{
    /// <summary>
    /// Obtém um access_token OAuth2 do servidor da Assertiva usando Basic Auth
    /// </summary>
    /// <returns>Token de acesso (string) ou null em caso de falha</returns>
    Task<string?> ObterAccessTokenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta o score de um CPF na API da Assertiva
    /// </summary>
    /// <param name="cpf">CPF a ser consultado</param>
    /// <returns>Score obtido ou null se não encontrado</returns>
    Task<decimal?> ConsultarScoreCpfAsync(string cpf);

    /// <summary>
    /// Consulta o score de um CNPJ na API da Assertiva
    /// </summary>
    /// <param name="cnpj">CNPJ a ser consultado</param>
    /// <returns>Score obtido ou null se não encontrado</returns>
    Task<decimal?> ConsultarScoreCnpjAsync(string cnpj);

    /// <summary>
    /// Consulta o Crédito Mix PF e retorna apenas os objetos desejados
    /// </summary>
    Task<(System.Text.Json.JsonElement cadastro, System.Text.Json.JsonElement score)?> ConsultarPessoaFisicaMixAsync(string cpf, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta o Crédito Mix PJ e retorna apenas os objetos desejados
    /// </summary>
    Task<(System.Text.Json.JsonElement cadastro, System.Text.Json.JsonElement score)?> ConsultarPessoaJuridicaMixAsync(string cnpj, CancellationToken cancellationToken = default);
}
