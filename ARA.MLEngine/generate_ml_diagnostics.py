import pandas as pd
import numpy as np
import matplotlib.pyplot as plt
import seaborn as sns
from sklearn.model_selection import train_test_split
from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import confusion_matrix, roc_curve, auc, classification_report
import os

# 1. Load Data
try:
    df = pd.read_csv('training_data.csv')
    print("Data Loaded Successfully.")
except Exception as e:
    print("READ ERROR:", e)
    exit()

# Features and Labels
X = df[['CpuUsage', 'RequestRate']] # Adjust column names to match your CSV exactly
y = df['IsAnomaly'] # Adjust column name (e.g., 'IsIsolated' or 'Label')

# Split (Simulating the test environment)
X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.3, random_state=42)

# Train Model (Or load your existing pkl)
clf = RandomForestClassifier(n_estimators=100, random_state=42)
clf.fit(X_train, y_train)
y_pred = clf.predict(X_test)
y_prob = clf.predict_proba(X_test)[:, 1]

# --- PLOT 1: CONFUSION MATRIX ---
# Addresses: "Show False Positives vs False Negatives"
cm = confusion_matrix(y_test, y_pred)
plt.figure(figsize=(6, 5))
sns.heatmap(cm, annot=True, fmt='d', cmap='Blues', cbar=False)
plt.title('ML Confusion Matrix', fontsize=14)
plt.xlabel('Predicted Label')
plt.ylabel('True Label')
plt.savefig('ml_confusion_matrix.png')
print("Saved ml_confusion_matrix.png")

# --- PLOT 2: FEATURE IMPORTANCE ---
# Addresses: "What features did you use?"
importances = clf.feature_importances_
indices = np.argsort(importances)

plt.figure(figsize=(8, 4))
plt.title('Feature Importance (Random Forest)')
plt.barh(range(len(indices)), importances[indices], color='#2ca02c', align='center')
plt.yticks(range(len(indices)), [X.columns[i] for i in indices])
plt.xlabel('Relative Importance')
plt.savefig('ml_feature_importance.png')
print("Saved ml_feature_importance.png")

# --- PLOT 3: ROC CURVE ---
# Addresses: "Model Diagnostics"
fpr, tpr, _ = roc_curve(y_test, y_prob)
roc_auc = auc(fpr, tpr)

plt.figure(figsize=(8, 6))
plt.plot(fpr, tpr, color='darkorange', lw=2, label=f'ROC curve (area = {roc_auc:.2f})')
plt.plot([0, 1], [0, 1], color='navy', lw=2, linestyle='--')
plt.xlim([0.0, 1.0])
plt.ylim([0.0, 1.05])
plt.xlabel('False Positive Rate')
plt.ylabel('True Positive Rate')
plt.title('Receiver Operating Characteristic (ROC)')
plt.legend(loc="lower right")
plt.savefig('ml_roc_curve.png')
print("Saved ml_roc_curve.png")