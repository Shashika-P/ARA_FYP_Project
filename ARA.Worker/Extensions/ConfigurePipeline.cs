using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Worker.Extensions
{
    public static class ConfigurePipeline
    {
        public static IHost UseWorkerPipeline(this IHost host)
        {
            // Best Practice: Create a scope to resolve services for initialization
            using var scope = host.Services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

            logger.LogInformation("ARA Worker Pipeline configured successfully.");

            // Future: Add logic here to validate Prometheus connection on startup?
            // Future: Add logic to 'Warm Up' the ML model?

            return host;
        }
    }
}
