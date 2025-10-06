using FiancaAluguel.DataAccess;
using FiancaAluguel.Models.Models.Scoring;
using Microsoft.EntityFrameworkCore;

namespace FiancaAluguel.Repository;

/// <summary>
/// Implementação do repositório de planos de fiança
/// </summary>
public class PlanoFiancaRepository : Repository<PlanoFianca>, IPlanoFiancaRepository
{
    public PlanoFiancaRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Obtém planos ativos
    /// </summary>
    public async Task<IEnumerable<PlanoFianca>> GetPlanosAtivosAsync()
    {
        return await _dbSet
            .Where(p => p.Ativo)
            .OrderBy(p => p.Tipo)
            .ToListAsync();
    }

    /// <summary>
    /// Obtém plano por tipo
    /// </summary>
    public async Task<PlanoFianca?> GetByTipoAsync(TipoPlano tipo)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.Tipo == tipo && p.Ativo);
    }
}
