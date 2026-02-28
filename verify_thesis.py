import pandas as pd
import sys

def analyze_file(filename, mode_name):
    print(f"\n================ {mode_name} ================")
    try:
        # Load the raw data
        df = pd.read_csv(filename)
        
        # Filter for the duration metric only
        # (K6 CSV structure usually has metric_name, metric_value, and scenario/tags)
        if 'metric_name' in df.columns:
            df = df[df['metric_name'] == 'http_req_duration']
        
        # Group by TENANT (The Scenario Name)
        # This separates the Victim (A) from the Attacker (B)
        results = df.groupby('scenario')['metric_value'].mean()
        
        # Convert milliseconds to Seconds
        results = results / 1000.0
        
        print(f"{'TENANT':<15} | {'AVG LATENCY'}")
        print("-" * 30)
        
        for tenant, latency in results.items():
            # Highlight the Innocent Tenant (A)
            prefix = ">> " if "tenant_A" in tenant else "   "
            print(f"{prefix}{tenant:<12} | {latency:.4f} s")
            
    except Exception as e:
        print(f"Error: {e}")

# Run the Audit
print("AUDITING THESIS DATA...")
analyze_file('thesis_baseline.csv', 'BASELINE (No ML)')
analyze_file('thesis_global_ml.csv', 'GLOBAL (Block All)')
analyze_file('thesis_ara_ml.csv', 'ARA (Smart Isolation)')
