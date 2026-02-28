using ARA.Application.UseCases;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace ARA.Worker
{
    public class Worker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<Worker> _logger;

        public Worker(IServiceProvider serviceProvider, ILogger<Worker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ARA Controller started running...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var handler = scope.ServiceProvider.GetRequiredService<IsolateTenantHandler>();
                        
                        // FIXED: Match K6 tenant IDs exactly (tenant_A not tenant-A)
                        string[] monitoredTenants = { "tenant_A", "tenant_B", "tenant_C", "tenant_D", "tenant_E" };

                        foreach (var tenant in monitoredTenants)
                        {
                            await handler.HandleAsync(tenant);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in Control Loop.");
                }

                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}
