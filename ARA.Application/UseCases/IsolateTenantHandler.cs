using ARA.Domain.Entities;
using ARA.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration; // Required
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace ARA.Application.UseCases
{
    public class PredictionResponse
    {
        public bool is_anomaly { get; set; }
        public double confidence { get; set; }
        public string recommended_action { get; set; }
    }

    public class IsolateTenantHandler
    {
        private readonly ITenantRepository _tenantRepository;
        private readonly IMetricsProvider _metricsProvider;
        private readonly IServiceMesh _serviceMesh;
        private readonly IMetricsRepository _metricsRepo;
        private readonly ILogger<IsolateTenantHandler> _logger;
        private readonly HttpClient _httpClient;

        // Settings from Configuration
        private readonly string _researchMode;
        private readonly bool _trainingMode; // Now dynamic!

        public IsolateTenantHandler(
            ITenantRepository tenantRepository,
            IMetricsProvider metricsProvider,
            IServiceMesh serviceMesh,
            IMetricsRepository metricsRepo,
            ILogger<IsolateTenantHandler> logger,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _tenantRepository = tenantRepository;
            _metricsProvider = metricsProvider;
            _serviceMesh = serviceMesh;
            _metricsRepo = metricsRepo;
            _logger = logger;
            _httpClient = httpClientFactory.CreateClient();

            // Read Settings
            _researchMode = configuration["ResearchSettings:Mode"] ?? "ARA";

            // Safe parsing for boolean flag
            if (!bool.TryParse(configuration["ResearchSettings:TrainingMode"], out _trainingMode))
            {
                _trainingMode = false; // Default to false if missing/invalid
            }

            _logger.LogWarning($"*** SYSTEM STARTUP | Mode: {_researchMode} | Training: {_trainingMode} ***");
        }

        public async Task HandleAsync(string tenantId)
        {
            // 1. MONITOR
            var cpu = await _metricsProvider.GetTenantCpuUsagePercentageAsync(tenantId);
            var rate = await _metricsProvider.GetTenantRequestRateAsync(tenantId);
            bool shouldIsolate = false;
            string decisionReason = "Normal";

            // 2. DECIDE
            switch (_researchMode)
            {
                case "Baseline":
                    shouldIsolate = false;
                    decisionReason = "Baseline (No Action)";
                    break;

                case "Global":
                    if (cpu > 80.0)
                    {
                        shouldIsolate = true;
                        decisionReason = "Global Circuit Breaker (CPU Critical)";
                    }
                    break;

                case "ARA":
                default:
                    try
                    {
                        var payload = new { cpu_usage = cpu, request_rate = rate };
                        var response = await _httpClient.PostAsJsonAsync("http://localhost:8000/predict", payload);

                        if (response.IsSuccessStatusCode)
                        {
                            var prediction = await response.Content.ReadFromJsonAsync<PredictionResponse>();
                            if (prediction != null && prediction.is_anomaly && prediction.confidence > 0.8)
                            {
                                shouldIsolate = true;
                                decisionReason = $"ML Anomaly (Conf: {prediction.confidence:P0})";
                            }
                        }
                        else
                        {
                            if (cpu > 80.0)
                            {
                                shouldIsolate = true;
                                decisionReason = "Fallback (ML Unavailable)";
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"ML Error: {ex.Message}");
                        if (cpu > 80.0)
                        {
                            shouldIsolate = true;
                            decisionReason = "Fallback (ML Error)";
                        }
                    }
                    break;
            }

            // 3. HARVEST DATA (Dynamic Switch)
            if (_trainingMode)
            {
                await _metricsRepo.SaveMetricAsync(tenantId, cpu, rate, shouldIsolate);
            }

            // 4. ACT
            var tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant == null) tenant = new Tenant(tenantId, "Unknown");
            string actionTaken = "None";

            if (shouldIsolate)
            {
                if (tenant.Status != TenantStatus.Isolated)
                {
                    _logger.LogWarning($"ISOLATING Tenant {tenantId} | Reason: {decisionReason}");
                    tenant.Isolate();
                    await _serviceMesh.ApplyIsolationPolicyAsync(tenantId);
                    await _tenantRepository.UpdateAsync(tenant);
                    actionTaken = "ISOLATED";
                }
                else
                {
                    actionTaken = "Already Isolated";
                }
            }
            else
            {
                if (tenant.Status == TenantStatus.Isolated && cpu < 40.0)
                {
                    _logger.LogInformation($"RESTORING Tenant {tenantId} | Load normalized.");
                    tenant.Restore();
                    await _serviceMesh.RemoveIsolationPolicyAsync(tenantId);
                    await _tenantRepository.UpdateAsync(tenant);
                    actionTaken = "RESTORED";
                }
            }

            // 5. LOG SUMMARY
            if (actionTaken != "None" && actionTaken != "Already Isolated")
            {
                _logger.LogInformation($"[DECISION] Tenant: {tenantId} | Mode: {_researchMode} | Action: {actionTaken}");
            }
        }
    }
}