using FiancaAluguel.DataAccess;
using FiancaAluguel.Models.Models.Scoring;
using Microsoft.EntityFrameworkCore.Storage;

namespace FiancaAluguel.Repository;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    public IRealStateAgencyRepository RealStateAgencies { get; }
    public IAnaliseScoreRepository AnalisesScore { get; }
    public IPlanoFiancaRepository PlanosFianca { get; }
    public IRepository<Requisitante> Requisitantes { get; }
    public IRepository<DadosComplementaresImovel> DadosComplementares { get; }

    public UnitOfWork(
        ApplicationDbContext context,
        IRealStateAgencyRepository realStateAgencyRepository,
        IAnaliseScoreRepository analiseScoreRepository,
        IPlanoFiancaRepository planoFiancaRepository,
        IRepository<Requisitante> requisitantesRepository,
        IRepository<DadosComplementaresImovel> dadosComplementaresRepository)
    {
        _context = context;
        RealStateAgencies = realStateAgencyRepository;
        AnalisesScore = analiseScoreRepository;
        PlanosFianca = planoFiancaRepository;
        Requisitantes = requisitantesRepository;
        DadosComplementares = dadosComplementaresRepository;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
