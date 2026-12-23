"""aec-worker: IFC dosyasının geometrisini ve metraja hazırlığını ölçen iç servis (ADR-003).

Dış ağa açılmaz; yalnız .NET uygulaması çağırır. İş kuralı ve kalıcı veri taşımaz.
"""
import os
import tempfile
import time

import ifcopenshell
from fastapi import FastAPI, HTTPException, Request
from fastapi.concurrency import run_in_threadpool

import geometry
import readiness

MAX_BYTES = int(os.environ.get("MAX_IFC_BYTES", 200 * 1024 * 1024))
app = FastAPI(title="aec-worker", docs_url=None, redoc_url=None, openapi_url=None)


@app.get("/health")
def health():
    return {"status": "ok", "ifcopenshell": ifcopenshell.version}


@app.post("/analyze")
async def analyze(request: Request):
    """Gövde: ham IFC dosyası."""
    path = None
    try:
        with tempfile.NamedTemporaryFile(suffix=".ifc", delete=False) as file:
            path, size = file.name, 0
            async for chunk in request.stream():
                size += len(chunk)
                if size > MAX_BYTES:
                    raise HTTPException(413, "IFC dosyası çok büyük.")
                file.write(chunk)
        return await run_in_threadpool(run, path)
    finally:
        if path:
            os.unlink(path)


def run(path: str) -> dict:
    started = time.perf_counter()
    try:
        model = ifcopenshell.open(path)
    except Exception as error:  # ifcopenshell farklı sürümlerde farklı hata türleri atar
        raise HTTPException(422, "IFC dosyası okunamadı.") from error
    if not isinstance(model, ifcopenshell.file):
        raise HTTPException(422, "IFC dosyası okunamadı.")
    elements = geometry.analyze(model)
    return {
        "schema": model.schema,
        "elements": elements,
        "readiness": readiness.check(model),
        "milliseconds": round((time.perf_counter() - started) * 1000),
    }
