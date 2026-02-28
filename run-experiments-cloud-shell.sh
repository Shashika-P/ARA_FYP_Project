#!/bin/bash
echo "=========================================="
echo "  ARA EXPERIMENTS STARTING (CLEAN RUN)"
echo "=========================================="

run_exp() {
    MODE=$1
    OUT=$2
    echo -e "\n>>> SWITCHING TO MODE: $MODE"
    
    # 1. Update Worker mode
    kubectl exec deployment/ara-worker -- /bin/sh -c "echo '{\"ResearchSettings\":{\"Mode\":\"$MODE\"}}' > /tmp/mode.json"
    
    # 2. Restart Worker to apply new mode
    kubectl rollout restart deployment/ara-worker
    kubectl rollout status deployment/ara-worker --timeout=60s
    
    # 3. Wait for stabilization
    echo "Waiting 30s for system to stabilize..."
    sleep 30
    
    # 4. Ensure port-forwards are healthy
    pkill -f "kubectl port-forward"
    kubectl port-forward svc/victim-service 5000:80 > /dev/null 2>&1 &
    kubectl port-forward svc/prometheus 9090:9090 > /dev/null 2>&1 &
    kubectl port-forward svc/ara-ml-engine 8000:80 > /dev/null 2>&1 &
    sleep 5
    
    # 5. Run k6 Load Test
    echo "Running Load Test..."
    k6 run load-test.js --out csv=$OUT
    
    echo "✓ $MODE complete -> $OUT"
}

# Run the three thesis experiments
run_exp "Baseline" "final_baseline.csv"
run_exp "Global" "final_global.csv"
run_exp "ARA" "final_ara.csv"

echo -e "\n=========================================="
echo "  ALL EXPERIMENTS COMPLETE!"
ls -lh final_*.csv
zip final_thesis_results.zip final_*.csv
echo "=========================================="
