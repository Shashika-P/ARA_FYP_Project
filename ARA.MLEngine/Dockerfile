FROM python:3.10-slim

WORKDIR /app

# Install dependencies
RUN pip install --no-cache-dir \
    fastapi==0.104.1 \
    uvicorn==0.24.0 \
    scikit-learn==1.3.2 \
    joblib==1.3.2 \
    pandas==2.1.3 \
    pydantic==2.5.0

# Copy application files
COPY main.py .
COPY ara_brain.pkl .

# Expose port
EXPOSE 8000

# Run FastAPI with Uvicorn
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
