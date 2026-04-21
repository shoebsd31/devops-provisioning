using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ProvisioningCopilot.Infrastructure.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddProvisioningInfrastructure(builder.Configuration);
builder.Services.AddApplicationInsightsTelemetryWorkerService();

await builder.Build().RunAsync();
