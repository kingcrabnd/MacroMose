using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace MacroMose.App.Services;

public sealed class AppInfoService : IAppInfoService
{
    public AppInfoService(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        AppName = configuration["App:Name"] ?? "MacroMose";
        Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
    }

    public string AppName { get; }

    public string Version { get; }
}
