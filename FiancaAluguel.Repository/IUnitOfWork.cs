using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Repository;

public interface IUnitOfWork : IDisposable
{
    IRealStateAgencyRepository RealStateAgencies { get; }
    IAnaliseScoreRepository AnalisesScore { get; }
    IPlanoFiancaRepository PlanosFianca { get; }
    IRepository<Requisitante> Requisitantes { get; }
    IRepository<DadosComplementaresImovel> DadosComplementares { get; }
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
