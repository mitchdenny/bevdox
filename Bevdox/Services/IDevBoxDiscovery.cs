using Bevdox.Models;

namespace Bevdox.Services;

public interface IDevBoxDiscovery
{
    Task<List<DevBoxInstance>> DiscoverAsync(IProgress<string>? progress = null, CancellationToken ct = default);
}
