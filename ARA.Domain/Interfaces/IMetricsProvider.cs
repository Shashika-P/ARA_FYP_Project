using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Interfaces
{
    public interface IMetricsProvider
    {
        // The Domain doesn't care if this comes from Prometheus, Datadog, or a text file.
        // It just wants the CPU Usage for a specific tenant.
        Task<double> GetTenantCpuUsagePercentageAsync(string tenantId);

        // We might also need the Request Rate to feed the ML model
        Task<double> GetTenantRequestRateAsync(string tenantId);
    }
}
