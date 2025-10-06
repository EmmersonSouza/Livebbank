using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Repository;

/// <summary>
/// Interface para repositório de análises de score
/// </summary>
public interface IAnaliseScoreRepository : IRepository<AnaliseScore>
{
    /// <summary>
    /// Obtém análise por ID incluindo requisitantes
    /// </summary>
    Task<AnaliseScore?> GetByIdWithRequisitantesAsync(long id);

    /// <summary>
    /// Obtém análises por status
    /// </summary>
    Task<IEnumerable<AnaliseScore>> GetByStatusAsync(StatusAprovacao status);

    /// <summary>
    /// Obtém análises por tipo de análise
    /// </summary>
    Task<IEnumerable<AnaliseScore>> GetByTipoAnaliseAsync(TipoRequisitante tipo);
}
