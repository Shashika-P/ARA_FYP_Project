$ErrorActionPreference = "Continue"

Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║   PHASE A: CPU BURNER + REALISTIC THRESHOLDS (15%)        ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""
Write-Host "Configuration:" -ForegroundColor Yellow
Write-Host "  • CPU Burner: ACTIVE (750K iterations per request)" -ForegroundColor White
Write-Host "  • Global Threshold: 15% CPU → Block ALL traffic" -ForegroundColor White
Write-Host "  • ARA Threshold: 80% CPU → Isolate tenant_B only" -ForegroundColor White
Write-Host "  • ARA Restoration: 70% CPU → Release innocent tenants" -ForegroundColor White
Write-Host ""

# Create logs directory
New-Item -Path "logs" -ItemType Directory -Force | Out-Null

# -----------------------------------------------------------------------------
# PREFLIGHT CHECKS
# -----------------------------------------------------------------------------
Write-Host "[PREFLIGHT] Checking infrastructure..." -ForegroundColor Yellow

try {
    $response = Invoke-WebRequest -Uri "http://127.0.0.1:9090/api/v1/query?query=up" -Method GET -TimeoutSec 2 -UseBasicParsing -ErrorAction Stop
    Write-Host "  ✓ Prometheus: ONLINE" -ForegroundColor Green
}
catch {
    Write-Host "  ! Prometheus: Cannot verify (will use fallback)" -ForegroundColor Magenta
}

try {
    $response = Invoke-WebRequest -Uri "http://127.0.0.1:8000/" -Method GET -TimeoutSec 2 -UseBasicParsing -ErrorAction Stop
    Write-Host "  ✓ ML Engine: ONLINE" -ForegroundColor Green
}
catch {
    Write-Host "  ! ML Engine: Cannot verify (will use fallback)" -ForegroundColor Magenta
}

try {
    $response = Invoke-WebRequest -Uri "http://127.0.0.1:5000/workload/health" -Method GET -TimeoutSec 2 -UseBasicParsing -ErrorAction Stop
    Write-Host "  ✓ Victim Service: ONLINE" -ForegroundColor Green
}
catch {
    Write-Host "  ! Victim Service: Cannot verify" -ForegroundColor Magenta
}

# Verify CPU burner is working
try {
    Write-Host "`n[VERIFICATION] Testing CPU burner endpoint..." -ForegroundColor Yellow
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $null = Invoke-WebRequest -Uri "http://127.0.0.1:5000/workload/heavy-process" -Method GET -TimeoutSec 5 -UseBasicParsing -ErrorAction Stop
    $stopwatch.Stop()
    $duration = $stopwatch.ElapsedMilliseconds
    
    if ($duration -gt 50) {
        Write-Host "  ✓ CPU Burner: WORKING ($duration ms per request)" -ForegroundColor Green
    } else {
        Write-Host "  ! CPU Burner: Response too fast ($duration ms)" -ForegroundColor Yellow
        Write-Host "    May need to rebuild Docker image with new controller" -ForegroundColor Yellow
    }
}
catch {
    Write-Host "  ✗ CPU Burner: ENDPOINT NOT ACCESSIBLE!" -ForegroundColor Red
    Write-Host "    Make sure victim-service pod is running and port-forward is active" -ForegroundColor Red
}

Write-Host ""

# -----------------------------------------------------------------------------
# EXPERIMENT FUNCTION
# -----------------------------------------------------------------------------
function Run-Experiment {
    param (
        [string]$Name,
        [string]$Mode,
        [string]$K6Output
    )

    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "EXPERIMENT: $Name" -ForegroundColor Cyan
    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    # Update Worker appsettings.json to use the specified mode
    Write-Host "  [1/5] Configuring Worker for $Mode mode..." -ForegroundColor Yellow
    
    $configPath = "ARA.Worker\appsettings.json"
    $config = Get-Content $configPath -Raw | ConvertFrom-Json
    $config.ResearchSettings.Mode = $Mode
    $config | ConvertTo-Json -Depth 10 | Set-Content $configPath
    
    Write-Host "       ✓ Worker configured for $Mode" -ForegroundColor Green

    # Rebuild Worker Docker image
    Write-Host "  [2/5] Rebuilding Worker image..." -ForegroundColor Yellow
    $buildOutput = docker build -t ara-worker:latest -f ARA.Worker/Dockerfile . 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Host "       ✗ Build failed!" -ForegroundColor Red
        return
    }
    Write-Host "       ✓ Image rebuilt" -ForegroundColor Green

    # Reload into Minikube
    Write-Host "  [3/5] Loading image into Minikube..." -ForegroundColor Yellow
    minikube image load ara-worker:latest 2>&1 | Out-Null
    Write-Host "       ✓ Image loaded" -ForegroundColor Green

    # Restart Worker pod
    Write-Host "  [4/5] Restarting Worker pod..." -ForegroundColor Yellow
    kubectl delete pod -l app=ara-worker --ignore-not-found | Out-Null
    Start-Sleep -Seconds 5
    kubectl wait --for=condition=ready pod -l app=ara-worker --timeout=60s 2>&1 | Out-Null
    Write-Host "       ✓ Worker restarted" -ForegroundColor Green

    # Run K6 load test
    Write-Host "  [5/5] Launching K6 load test (5 minutes)..." -ForegroundColor Yellow
    Write-Host "        Output file: $K6Output" -ForegroundColor Gray
    Write-Host ""
    
    k6 run load-test.js --out csv=$K6Output

    Write-Host ""
    Write-Host "  ✓ Experiment completed" -ForegroundColor Green
    Write-Host ""
    
    Start-Sleep -Seconds 3
}

# -----------------------------------------------------------------------------
# EXPERIMENT EXECUTION
# -----------------------------------------------------------------------------

Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host "Starting experimental runs..." -ForegroundColor White
Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host ""

# Experiment 1: BASELINE
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Gray
Write-Host "║  CONTROL: Baseline (No Protection)                        ║" -ForegroundColor Gray
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Gray
Write-Host ""
Write-Host "Expected: All tenants suffer equally under attack" -ForegroundColor Yellow
Write-Host ""

Run-Experiment -Name "BASELINE - No Protection" `
               -Mode "Baseline" `
               -K6Output "evidence_baseline.csv"

# Experiment 2: GLOBAL
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Red
Write-Host "║  CRITICAL: Global Circuit Breaker (15%)                   ║" -ForegroundColor Red
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Red
Write-Host ""
Write-Host "Expected Behavior:" -ForegroundColor Yellow
Write-Host "  1. CPU spikes to 100% (CPU burner)" -ForegroundColor White
Write-Host "  2. Circuit breaker trips at 15% threshold" -ForegroundColor White
Write-Host "  3. ALL tenants blocked (collateral damage)" -ForegroundColor White
Write-Host ""
Write-Host "SUCCESS INDICATOR: http_req_failed > 50%" -ForegroundColor Yellow
Write-Host ""

Run-Experiment -Name "GLOBAL - Service-Level Circuit Breaker" `
               -Mode "Global" `
               -K6Output "evidence_global.csv"

Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host "Press Enter to continue to ARA experiment..." -ForegroundColor Yellow
$null = Read-Host
Write-Host ""

# Experiment 3: ARA
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║  VALIDATION: ARA Tenant Isolation (80%)                   ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""
Write-Host "Expected Behavior:" -ForegroundColor Yellow
Write-Host "  1. CPU spikes to 100% (CPU burner)" -ForegroundColor White
Write-Host "  2. ML detects anomaly in tenant_B" -ForegroundColor White
Write-Host "  3. Istio isolates ONLY tenant_B" -ForegroundColor White
Write-Host "  4. Innocent tenants (A,C,D,E) continue normally" -ForegroundColor White
Write-Host ""
Write-Host "SUCCESS INDICATOR: Innocent tenant success > 75%" -ForegroundColor Yellow
Write-Host ""

Run-Experiment -Name "ARA - Tenant-Aware Isolation" `
               -Mode "ARA" `
               -K6Output "evidence_ara.csv"

# -----------------------------------------------------------------------------
# COMPLETION
# -----------------------------------------------------------------------------
Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║              PHASE A EXPERIMENTS COMPLETE                  ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

# Validate generated files
$files = @("evidence_baseline.csv", "evidence_global.csv", "evidence_ara.csv")
$allFilesExist = $true

foreach ($file in $files) {
    if (Test-Path $file) {
        $size = [math]::Round((Get-Item $file).Length / 1MB, 2)
        Write-Host "  ✓ $file ($size MB)" -ForegroundColor Green
    } else {
        Write-Host "  ✗ $file NOT FOUND!" -ForegroundColor Red
        $allFilesExist = $false
    }
}

Write-Host ""

if ($allFilesExist) {
    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "NEXT STEPS:" -ForegroundColor Yellow
    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "1. Review K6 output above and verify differentiation" -ForegroundColor White
    Write-Host "2. Generate graphs: python thesis_complete_graphs.py" -ForegroundColor White
    Write-Host "3. Update thesis Chapter 5 with empirical results" -ForegroundColor White
    Write-Host ""
} else {
    Write-Host "⚠️  Some evidence files are missing. Check logs directory." -ForegroundColor Red
}

Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
