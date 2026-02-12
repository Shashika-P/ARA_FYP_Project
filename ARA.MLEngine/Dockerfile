FROM python:3.11-slim

WORKDIR /app

# Install dependencies
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# Copy the Brain and Code
COPY main.py .
COPY ara_brain.pkl .

# Run the server
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "80"]