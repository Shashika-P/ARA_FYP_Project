#!/bin/bash

echo "=========================================="
echo "  PHASE A: Final Thesis Experiments"
echo "  (Comparing Granularity: Global ML vs ARA ML)"
echo "=========================================="

# Function to run experiment
run_experiment() {
    local MODE=$1
    local OUTPUT=$2
    
    echo "------------------------------------------------"
    echo "Running $MODE experiment -> Saving to $OUTPUT"
    echo "------------------------------------------------"
    
    # Update Worker config
    cat > ARA.Worker/appsettings.json << INNEREOF
{
  "Logging": {"LogLevel": {"Default": "Information"}},
  "AllowedHosts": "*",
  "ResearchSettings": {
    "Mode": "$MODE",
    "TrainingMode": false
  },
  "ResilienceStrategies": {
    "Baseline": {
      "EnableCircuitBreaker": false, 
      "EnableMLDetection": false, 
      "EnableIsolation": false, 
      "CPUThreshold": 80.0
    },
    "Global": {
      "EnableCircuitBreaker": true, 
      "EnableMLDetection": true,    // GLOBAL USES ML
      "EnableIsolation": false,     // BUT BLOCKS EVERYONE
      "CPUThreshold": 15.0, 
      "RestorationThreshold": 10.0
    },
    "ARA": {
      "EnableCircuitBreaker": false, 
      "EnableMLDetection": true,    // ARA USES ML
      "EnableIsolation": true,      // AND BLOCKS SPECIFIC TENANT
      "CPUThreshold": 80.0, 
      "RestorationThreshold": 70.0
    }
  },
  "Prometheus": {"Url": "http://localhost:9090"},
  "MLEngine": {"Url": "http://ara-ml-engine:8000"} 
}
INNEREOF
    
    # Rebuild Worker
    eval $(minikube docker-env)
    docker build -t ara-worker:latest -f ARA.Worker/Dockerfile . > /dev/null 2>&1
    kubectl delete pod -l app=ara-worker --ignore-not-found > /dev/null 2>&1
    kubectl wait --for=condition=ready pod -l app=ara-worker --timeout=120s > /dev/null 2>&1
    
    # Port Forward Fix
    pkill -f "kubectl port-forward"
    kubectl port-forward svc/victim-service 5000:80 > /dev/null 2>&1 &
    PF_PID=$!
    sleep 5
    
    # Run K6
    sed -i 's/localhost:8080/localhost:5000/g' load-test.js
    k6 run load-test.js --out csv=$OUTPUT
    
    kill $PF_PID
    echo "✓ $MODE experiment complete"
}

# --- RENAMED FILES FOR CLARITY ---
run_experiment "Baseline" "thesis_baseline.csv"
run_experiment "Global"   "thesis_global_ml.csv"
run_experiment "ARA"      "thesis_ara_ml.csv"

echo "ALL DONE"
# Zip with the NEW names
zip thesis_final_data.zip thesis_baseline.csv thesis_global_ml.csv thesis_ara_ml.csv
