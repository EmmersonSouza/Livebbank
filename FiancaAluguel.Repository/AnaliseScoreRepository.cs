using FiancaAluguel.DataAccess;
using FiancaAluguel.Models.Models.Scoring;
using Microsoft.EntityFrameworkCore;

namespace FiancaAluguel.Repository;

/// <summary>
/// Implementação do repositório de análises de score
/// </summary>
public class AnaliseScoreRepository : Repository<AnaliseScore>, IAnaliseScoreRepository
{
    private readonly ApplicationDbContext _context;

    public AnaliseScoreRepository(ApplicationDbContext context) : base(context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Obtém análise por ID incluindo requisitantes
    /// </summary>
    public async Task<AnaliseScore?> GetByIdWithRequisitantesAsync(long id)
    {
        return await _context.AnalisesScore
            .Include(a => a.Requisitantes)
            .Include(a => a.PlanoSelecionado)
            .Include(a => a.DadosComplementares)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    /// <summary>
    /// Obtém análises por status
    /// </summary>
    public async Task<IEnumerable<AnaliseScore>> GetByStatusAsync(StatusAprovacao status)
    {
        return await _context.AnalisesScore
            .Include(a => a.Requisitantes)
            .Where(a => a.Status == status)
            .OrderByDescending(a => a.DataAnalise)
            .ToListAsync();
    }

    /// <summary>
    /// Obtém análises por tipo de análise
    /// </summary>
    public async Task<IEnumerable<AnaliseScore>> GetByTipoAnaliseAsync(TipoRequisitante tipo)
    {
        return await _context.AnalisesScore
            .Include(a => a.Requisitantes)
            .Where(a => a.TipoAnalise == tipo)
            .OrderByDescending(a => a.DataAnalise)
            .ToListAsync();
    }
}
