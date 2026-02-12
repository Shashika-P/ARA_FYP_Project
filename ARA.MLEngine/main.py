from fastapi import FastAPI
from pydantic import BaseModel
import joblib
import pandas as pd

# 1. Load the Brain
model = joblib.load('ara_brain.pkl')
app = FastAPI()

# 2. Define Input Format
class MetricInput(BaseModel):
    cpu_usage: float
    request_rate: float

@app.get("/")
def home():
    return {"status": "ARA Brain Online"}

@app.post("/predict")
def predict(metrics: MetricInput):
    # Match the column names from training!
    input_df = pd.DataFrame([[metrics.cpu_usage, metrics.request_rate]], 
                           columns=['CpuUsage', 'RequestRate'])
    
    # Get probability [0=Normal, 1=Anomaly]
    probability = model.predict_proba(input_df)[0][1]
    
    return {
        "is_anomaly": bool(probability > 0.8),  # 80% Confidence Threshold
        "confidence": float(probability)
    }