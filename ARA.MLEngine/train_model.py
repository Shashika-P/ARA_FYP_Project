import pandas as pd
import joblib
from sklearn.ensemble import RandomForestClassifier
from sklearn.model_selection import train_test_split
from sklearn.metrics import classification_report
import io

print("1. Loading Data...")

# Method: Read file into memory, filtering out bad lines manually
valid_lines = []
with open('training_data.csv', 'r') as f:
    # Read the header
    header = next(f)
    valid_lines.append(header)
    
    # Read the rest, keeping only lines with exactly 4 commas (5 columns)
    for line in f:
        if line.count(',') == 4:
            valid_lines.append(line)

print(f"   Cleaned data. Kept {len(valid_lines)} valid rows.")

# Load into Pandas
df = pd.read_csv(io.StringIO(''.join(valid_lines)))

# 2. Prepare Features (X) and Target (y)
# We use CPU and Rate to predict if it is an Anomaly
X = df[['CpuUsage', 'RequestRate']]
y = df['IsAnomaly']

# 3. Train the Brain
print("2. Training Random Forest Model...")
X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.2, random_state=42)

model = RandomForestClassifier(n_estimators=100, random_state=42)
model.fit(X_train, y_train)

# 4. Evaluate (Did it learn?)
print("3. Model Performance Report:")
predictions = model.predict(X_test)
print(classification_report(y_test, predictions))

# 5. Save the Brain
print("4. Saving model to disk...")
joblib.dump(model, 'ara_brain.pkl')
print("   SUCCESS: 'ara_brain.pkl' created.")