FROM python:3.13-slim
WORKDIR /app
COPY requirements.txt ./
RUN pip install --no-cache-dir -r requirements.txt
COPY app.py geometry.py readiness.py metraj-hazirlik.ids ./
USER nobody
EXPOSE 8000
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s \
  CMD ["python", "-c", "import urllib.request; urllib.request.urlopen('http://localhost:8000/health', timeout=4)"]
# Tek işçi: her model yüzlerce MB bellek isteyebilir, uygulama da modelleri sırayla gönderir.
CMD ["uvicorn", "app:app", "--host", "0.0.0.0", "--port", "8000"]
