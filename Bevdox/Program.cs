using Bevdox;
using Bevdox.Auth;
using Bevdox.Services;
using Hex1b;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<IAuthService, AuthService>();
builder.Services.AddSingleton<IConfigStore, ConfigStore>();
builder.Services.AddSingleton<IDevBoxDiscovery, DevBoxDiscovery>();
builder.Services.AddSingleton<IDevBoxLauncher, DevBoxLauncher>();
builder.Services.AddSingleton<BevdoxApp>();

using var host = builder.Build();
var bevdoxApp = host.Services.GetRequiredService<BevdoxApp>();

await using var terminal = Hex1bTerminal.CreateBuilder()
    .WithMouse()
    .WithHex1bApp((app, options) =>
    {
        _ = bevdoxApp.InitializeAsync(app, default);
        return ctx => bevdoxApp.BuildUI(ctx);
    })
    .Build();

await terminal.RunAsync();

