using ARA.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Infrastructure.Adapters
{
    public class CsvMetricsRepository : IMetricsRepository
    {
        private readonly string _filePath;

        public CsvMetricsRepository()
        {
            // Saves to the folder where you run 'dotnet run'
            _filePath = Path.Combine(Directory.GetCurrentDirectory(), "training_data.csv");
        }

        public async Task SaveMetricAsync(string tenantId, double cpuUsage, double requestRate, bool isAnomaly)
        {
            // 1. Prepare the row
            // Format: Timestamp,TenantId,CpuUsage,RequestRate,Label
            // Label: 1 if Anomaly (Bad), 0 if Normal (Good)
            var label = isAnomaly ? 1 : 0;
            var line = $"{DateTime.UtcNow:O},{tenantId},{cpuUsage:F2},{requestRate:F2},{label}";

            // 2. Write to file
            // Note: In a high-scale production app, we would buffer this. 
            // For a research prototype, direct append is perfect.
            if (!File.Exists(_filePath))
            {
                await File.AppendAllLinesAsync(_filePath, new[] { "Timestamp,TenantId,CpuUsage,RequestRate,IsAnomaly" });
            }

            await File.AppendAllLinesAsync(_filePath, new[] { line });
        }
    }
}
