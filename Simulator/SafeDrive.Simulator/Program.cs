using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SafeDrive.Simulator.Api;
using SafeDrive.Simulator.Runner;

var builder = Host.CreateApplicationBuilder(args);

var baseUrl = builder.Configuration["SafeDriveApi:BaseUrl"];

if (string.IsNullOrWhiteSpace(baseUrl))
    throw new InvalidOperationException(
        "SafeDrive API Base URL is missing.");

builder.Services.AddHttpClient<ISimulatorApiClient, SimulatorApiClient>(
    client =>
    {
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(30);
    });
builder.Services.AddSingleton<SimulationRunner>();

using var host = builder.Build();