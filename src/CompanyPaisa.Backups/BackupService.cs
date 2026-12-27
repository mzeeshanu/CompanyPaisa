using CompanyPaisa.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Backups;

/// <summary>Looks every so often whether the day's backups are there.</summary>
internal sealed class BackupService(DatabaseBackup backup, IOptions<BackupOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Not while the site is starting: it is loading its data then.
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.Value.CheckEveryMinutes));
        try
        {
            do await backup.RunAsync(stoppingToken); while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}

public static class DependencyInjection
{
    /// <summary>Daily backups (settings: Backups). The host adds the store (IDeletableBlobStore) and the sources; nothing runs unless enabled.</summary>
    /// <returns>Whether backups are on.</returns>
    public static bool AddDatabaseBackups(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<BackupOptions>(configuration, BackupOptions.SectionName);
        services.AddSingleton<BackupStatus>();
        if (!configuration.GetValue<bool>($"{BackupOptions.SectionName}:{nameof(BackupOptions.Enabled)}")) return false;
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<DatabaseBackup>();
        services.AddSingleton<DatabaseRestore>();
        services.AddHostedService<BackupService>();
        return true;
    }
}
