using Bevdox.Models;
using Bevdox.Services;
using Hex1b;
using Hex1b.Input;
using Hex1b.Layout;
using Hex1b.Widgets;

namespace Bevdox;

public sealed class BevdoxApp
{
    private readonly IConfigStore _configStore;
    private readonly IDevBoxDiscovery _discovery;
    private readonly IDevBoxLauncher _launcher;

    private BevdoxConfig _config = new();
    private List<DevBoxInstance> _sorted = [];
    private object? _focusedKey;
    private string _refreshStatus = "Starting...";
    private bool _refreshDone;
    private bool _initialized;

    private CancellationTokenSource? _cts;
    private Task<List<DevBoxInstance>>? _refreshTask;
    private Hex1bApp? _app;

    public BevdoxApp(IConfigStore configStore, IDevBoxDiscovery discovery, IDevBoxLauncher launcher)
    {
        _configStore = configStore;
        _discovery = discovery;
        _launcher = launcher;
    }

    public async Task InitializeAsync(Hex1bApp app, CancellationToken ct)
    {
        _app = app;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        _config = await _configStore.LoadAsync(_cts.Token);
        RefreshSorted();
        StartBackgroundRefresh();
        _initialized = true;
    }

    public Hex1bWidget BuildUI(RootContext ctx)
    {
        if (!_initialized)
        {
            return ctx.Text("Loading...");
        }

        // Check if background refresh completed
        if (_refreshTask is not null && _refreshDone)
        {
            _ = CompleteRefreshAsync();
        }

        return ctx.VStack(outer =>
        [
            outer.Text("Bevdox — DevBox RDP Launcher"),
            outer.Text(""),
            outer.Text(BuildStatusText()),
            outer.Text(""),
            BuildTable(outer).FillHeight(),
            outer.Text(""),
            outer.InfoBar([
                "↑↓", "Navigate",
                "Enter", "Launch",
                "R", "Reload",
                "Q", "Quit"
            ])
        ]).Fill().WithInputBindings(bindings =>
        {
            bindings.Key(Hex1bKey.Q).Global()
                .Action(_ => _app?.RequestStop(), "Quit");
            bindings.Key(Hex1bKey.R).Global()
                .Action(_ => StartBackgroundRefresh(), "Reload");
        });
    }

    private Hex1bWidget BuildTable(WidgetContext<VStackWidget> ctx)
    {
        if (_sorted.Count == 0)
        {
            return ctx.Text(_refreshTask is not null ? "  Discovering dev boxes..." : "  No Dev Box instances found.");
        }

        return ctx.Table((IReadOnlyList<DevBoxInstance>)_sorted)
            .RowKey(d => d.UniqueId)
            .Header(h =>
            [
                h.Cell("#").Width(SizeHint.Fixed(4)),
                h.Cell("Name").Width(SizeHint.Fill),
                h.Cell("Project").Width(SizeHint.Fixed(22)),
                h.Cell("State").Width(SizeHint.Fixed(14)),
                h.Cell("Location").Width(SizeHint.Fixed(18))
            ])
            .Row((r, instance, state) =>
            [
                r.Cell((_sorted.IndexOf(instance) + 1).ToString()),
                r.Cell(instance.EffectiveName),
                r.Cell(instance.ProjectName),
                r.Cell(instance.State),
                r.Cell(instance.Location)
            ])
            .Focus(_focusedKey)
            .OnFocusChanged(key => _focusedKey = key)
            .OnRowActivated(async (key, instance) => await LaunchInstanceAsync(instance))
            .FillHeight();
    }

    private string BuildStatusText()
    {
        var cacheText = "";
        if (_config.LastRefreshUtc is not null)
        {
            var ago = DateTimeOffset.UtcNow - _config.LastRefreshUtc.Value;
            cacheText = ago.TotalMinutes < 1 ? "Cache: just now" :
                ago.TotalHours < 1 ? $"Cache: {(int)ago.TotalMinutes} min ago" :
                $"Cache: {(int)ago.TotalHours}h {ago.Minutes}m ago";
        }

        var statusText = _refreshTask is not null ? $"  │ ⟳ {_refreshStatus}" : "";
        return $"  {cacheText}{statusText}";
    }

    private void StartBackgroundRefresh()
    {
        if (_cts is null) return;

        _refreshDone = false;
        _refreshStatus = "Starting...";
        var progress = new Progress<string>(s =>
        {
            _refreshStatus = s;
            _app?.Invalidate();
        });

        _refreshTask = Task.Run(async () =>
        {
            var result = await _discovery.DiscoverAsync(progress, _cts.Token);
            _refreshDone = true;
            _app?.Invalidate();
            return result;
        }, _cts.Token);
    }

    private async Task CompleteRefreshAsync()
    {
        if (_refreshTask is null) return;

        try
        {
            var freshInstances = await _refreshTask;
            _config = ConfigStore.Merge(_config, freshInstances);
            await _configStore.SaveAsync(_config, _cts?.Token ?? default);
            RefreshSorted();
        }
        catch { /* ignore refresh failures */ }

        _refreshTask = null;
        _refreshDone = false;
    }

    private async Task LaunchInstanceAsync(DevBoxInstance instance)
    {
        try
        {
            await _launcher.LaunchAsync(instance, _cts?.Token ?? default);
            _app?.RequestStop();
        }
        catch
        {
            // Stay in app on launch failure
        }
    }

    private void RefreshSorted()
    {
        _sorted = _config.Instances
            .OrderBy(i => i.EffectiveName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_sorted.Count > 0 && _focusedKey is null)
        {
            _focusedKey = _sorted[0].UniqueId;
        }
    }
}
