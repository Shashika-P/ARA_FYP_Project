using ARA.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace ARA.Infrastructure.Adapters
{
    public class PrometheusMetricsProvider : IMetricsProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PrometheusMetricsProvider> _logger;

        // This query sums up CPU usage for all pods belonging to the 'victim' service, grouped by tenant.
        // Note: 'x_tenant_id' matches the label added by our Istio configuration or Traffic Generator.
        // Note the double curly braces {{ }} around the PromQL labels
        private const string CpuQueryTemplate = "sum(rate(container_cpu_usage_seconds_total{{pod=~'victim-service.*',container!='istio-proxy'}}[1m])) * 100";

        private const string RequestRateQueryTemplate = "sum(rate(istio_requests_total{{destination_service_name='victim-service',request_header_x_tenant_id='{0}',reporter='destination'}}[1m]))";


        public PrometheusMetricsProvider(HttpClient httpClient, IConfiguration config, ILogger<PrometheusMetricsProvider> logger)
        {
            _httpClient = httpClient;
            _logger = logger;

            // Best Practice: Load Base Address from appsettings.json
            // Default to localhost for Minikube testing
            var baseAddress = config["Prometheus:Url"] ?? "http://localhost:9090";
            _httpClient.BaseAddress = new Uri(baseAddress);
        }

        public async Task<double> GetTenantCpuUsagePercentageAsync(string tenantId)
        {
            // 1. Construct the PromQL query
            var query = string.Format(CpuQueryTemplate, tenantId);

            // 2. Execute the query
            return await ExecutePromQueryAsync(query);
        }

        public async Task<double> GetTenantRequestRateAsync(string tenantId)
        {
            var query = string.Format(RequestRateQueryTemplate, tenantId);
            return await ExecutePromQueryAsync(query);
        }

        private async Task<double> ExecutePromQueryAsync(string promQl)
        {
            try
            {
                // Prometheus API format: /api/v1/query?query=...
                var url = $"/api/v1/query?query={Uri.EscapeDataString(promQl)}";

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();

                // 3. Parse the specific Prometheus JSON format
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.GetProperty("status").GetString() != "success")
                {
                    _logger.LogWarning("Prometheus returned non-success status.");
                    return 0;
                }

                var results = root.GetProperty("data").GetProperty("result");

                // If no data found (array is empty), it means 0 usage
                if (results.GetArrayLength() == 0) return 0;

                // Prometheus returns: "value": [ <timestamp>, "<metric_value>" ]
                var valueString = results[0].GetProperty("value")[1].GetString();

                if (double.TryParse(valueString, out double value))
                {
                    return value;
                }

                return 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to query Prometheus. Query: {Query}", promQl);
                // Return 0 on failure to prevent crashing the loop (Resilience)
                return 0;
            }
        }
    }
}
