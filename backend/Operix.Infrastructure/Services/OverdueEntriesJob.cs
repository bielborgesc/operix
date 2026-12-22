using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class OverdueEntriesJob(IServiceScopeFactory scopeFactory, ILogger<OverdueEntriesJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IFinancialEntryRepository>();
                await repo.UpdateOverdueAsync(DateTime.UtcNow.Date, stoppingToken);
                logger.LogInformation("Overdue financial entries updated.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to update overdue financial entries.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
