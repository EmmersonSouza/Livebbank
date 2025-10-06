using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Repository;

/// <summary>
/// Interface para repositório de planos de fiança
/// </summary>
public interface IPlanoFiancaRepository : IRepository<PlanoFianca>
{
    /// <summary>
    /// Obtém planos ativos
    /// </summary>
    Task<IEnumerable<PlanoFianca>> GetPlanosAtivosAsync();

    /// <summary>
    /// Obtém plano por tipo
    /// </summary>
    Task<PlanoFianca?> GetByTipoAsync(TipoPlano tipo);
}
