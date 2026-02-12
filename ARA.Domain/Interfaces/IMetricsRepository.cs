using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Interfaces
{
    public interface IMetricsRepository
    {
        Task SaveMetricAsync(string tenantId, double cpuUsage, double requestRate, bool isAnomaly);
    }
}
