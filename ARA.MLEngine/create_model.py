import joblib
from sklearn.ensemble import RandomForestClassifier
import numpy as np

# Create simple trained model
X = np.array([[50, 100], [90, 200], [30, 80]])
y = np.array([0, 1, 0])  # 0=normal, 1=anomaly

model = RandomForestClassifier(n_estimators=10, random_state=42)
model.fit(X, y)

joblib.dump(model, 'ara_brain.pkl')
print("Model created: ara_brain.pkl")
