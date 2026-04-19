using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class OverdueEntriesJob(IServiceScopeFactory scopeFactory, ILogger<OverdueEntriesJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IFinancialEntryRepository>();
                await repo.UpdateOverdueAsync(stoppingToken);
                logger.LogInformation("Lançamentos vencidos atualizados.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao atualizar lançamentos vencidos.");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
