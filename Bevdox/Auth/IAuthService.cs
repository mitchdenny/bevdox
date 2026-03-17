namespace Bevdox.Auth;

public interface IAuthService
{
    Task<string> GetTokenAsync(string scope, CancellationToken ct = default);
    Task<string> GetArmTokenAsync(CancellationToken ct = default);
    Task<string> GetDevCenterTokenAsync(CancellationToken ct = default);
}
