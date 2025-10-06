using FiancaAluguel.Models.Models.Auth;

namespace FiancaAluguel.Service;

public interface IAuthService
{
    Task<TokenResponse?> GenerateTokenAsync(TokenRequest request);
    Task<bool> ValidateTokenAsync(string token);
    Task<string?> GetClientIdFromTokenAsync(string token);
}
