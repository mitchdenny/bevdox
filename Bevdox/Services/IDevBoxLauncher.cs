using Bevdox.Models;

namespace Bevdox.Services;

public interface IDevBoxLauncher
{
    Task LaunchAsync(DevBoxInstance instance, CancellationToken ct = default);
}
