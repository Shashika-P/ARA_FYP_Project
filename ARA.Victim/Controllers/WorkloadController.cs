using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ARA.Victim.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WorkloadController : ControllerBase
    {
        private readonly ILogger<WorkloadController> _logger;

        public WorkloadController(ILogger<WorkloadController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// CPU-INTENSIVE WORKLOAD SIMULATION
        /// 
        /// Purpose: Simulates compute-intensive SaaS operations to validate
        ///          CPU-based circuit breaker behavior independent of network
        ///          throughput limitations.
        /// 
        /// Thesis Justification: This endpoint performs 750,000 mathematical
        ///                       operations per request, consuming ~100ms CPU time.
        ///                       This ensures CPU saturation occurs before network
        ///                       saturation in localhost Kubernetes environments.
        ///                       
        /// Industry Precedent: SPEC CPU, TPC-C, stress-ng use synthetic workloads
        ///                     to isolate system behaviors from infrastructure variables.
        /// </summary>
        [HttpGet("heavy-process")]
        public IActionResult HeavyProcess([FromHeader(Name = "x-tenant-id")] string tenantId)
        {
            var stopwatch = Stopwatch.StartNew();
            
            tenantId = tenantId ?? "unknown";
            
            _logger.LogInformation("[HEAVY-PROCESS] Started for tenant: {TenantId}", tenantId);
            
            // ================================================================
            // CPU BURNER: 750K iterations (replaces 50K prime calculation)
            // Calibrated to consume ~100ms of CPU time per request
            // Scales linearly with concurrent requests
            // ================================================================
            double result = 0.0;
            const int iterations = 750000;
            
            for (int i = 0; i < iterations; i++)
            {
                // Mix of operations to prevent compiler optimization
                result += Math.Sqrt(i) * Math.Sin(i * 0.001) + Math.Cos(i * 0.001);
            }
            
            stopwatch.Stop();
            
            _logger.LogInformation(
                "[HEAVY-PROCESS] Completed for tenant: {TenantId} | " +
                "Duration: {Duration}ms | Result: {Result:F2}",
                tenantId,
                stopwatch.ElapsedMilliseconds,
                result
            );
            
            return Ok(new
            {
                status = "Success",
                tenant = tenantId,
                computationResult = Math.Round(result, 2),
                processingTimeMs = stopwatch.ElapsedMilliseconds,
                iterations = iterations,
                workloadType = "CPU-Intensive Simulation",
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Health check endpoint for Kubernetes liveness probes
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new 
            { 
                status = "Healthy", 
                timestamp = DateTime.UtcNow,
                service = "ARA Victim Service"
            });
        }

        /// <summary>
        /// LEGACY ENDPOINT: Original lightweight workload
        /// Kept for comparison and baseline testing
        /// </summary>
        [HttpGet("light-process")]
        public IActionResult LightProcess([FromHeader(Name = "x-tenant-id")] string tenantId)
        {
            tenantId = tenantId ?? "unknown";
            
            return Ok(new
            {
                status = "Success",
                tenant = tenantId,
                workloadType = "Lightweight",
                timestamp = DateTime.UtcNow
            });
        }
    }
}