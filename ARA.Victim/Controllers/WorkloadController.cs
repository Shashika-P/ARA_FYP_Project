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

        [HttpGet("heavy-process")]
        public IActionResult HeavyProcess([FromHeader(Name = "x-tenant-id")] string tenantId)
        {
            var stopwatch = Stopwatch.StartNew();
            tenantId = tenantId ?? "unknown";
            
            _logger.LogInformation("[HEAVY-PROCESS] Started for tenant: {TenantId}", tenantId);
            
            // CPU BURNER: 750K iterations
            double result = 0.0;
            const int iterations = 750000;
            
            for (int i = 0; i < iterations; i++)
            {
                result += Math.Sqrt(i) * Math.Sin(i * 0.001) + Math.Cos(i * 0.001);
            }
            
            stopwatch.Stop();
            
            _logger.LogInformation(
                "[HEAVY-PROCESS] Completed for tenant: {TenantId} | Duration: {Duration}ms",
                tenantId, stopwatch.ElapsedMilliseconds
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

        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });
        }
    }
}
