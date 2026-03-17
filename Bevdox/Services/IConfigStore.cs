using Bevdox.Models;

namespace Bevdox.Services;

public interface IConfigStore
{
    string ConfigPath { get; }
    Task<BevdoxConfig> LoadAsync(CancellationToken ct = default);
    Task SaveAsync(BevdoxConfig config, CancellationToken ct = default);
}
