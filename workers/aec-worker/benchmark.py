"""Dosya boyutuna göre okuma süresi ve bellek. Örnek binanın kat sayısı artırılarak büyük model üretilir.

python benchmark.py                                 -> yalnız worker (süre ve en yüksek bellek)
python benchmark.py --api http://localhost:5229     -> ek olarak uygulamada yüklemeden "hazır" olana kadar geçen süre;
                                                       demo firmasına geçici bir model ekler ve sonunda siler
"""
import argparse
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import httpx
import psutil

BURASI = Path(__file__).parent
sys.path.insert(0, str(BURASI.parent.parent / "datasets" / "ifc"))
KATLAR = (3, 12, 36)


def model_uret(kat: int, klasor: Path) -> Path:
    import uret
    uret.KATLAR = [(str(i), f"{i}. Kat", i * uret.KAT_H) for i in range(kat)]
    yol = klasor / f"{kat}_kat.ifc"
    uret.uret("A").write(str(yol))
    return yol


def worker_olc(yol: Path) -> tuple[int, float, float]:
    """Ayrı süreçte çalışır ki bellek ölçümüne önceki model karışmasın."""
    kod = "import sys, app; r = app.run(sys.argv[1]); print(len(r['elements']), r['milliseconds'])"
    p = psutil.Popen([sys.executable, "-c", kod, str(yol)], cwd=BURASI, stdout=subprocess.PIPE, text=True)
    en_yuksek = 0
    while p.poll() is None:
        try:
            # Windows'ta venv python'u asıl yorumlayıcıyı alt süreç olarak açar.
            en_yuksek = max(en_yuksek, sum(x.memory_info().rss for x in [p, *p.children(recursive=True)]))
        except psutil.NoSuchProcess:
            pass
        time.sleep(0.02)
    if p.returncode:
        raise SystemExit("Ölçüm süreci hata verdi.")
    eleman, ms = p.stdout.read().split()
    return int(eleman), int(ms) / 1000, en_yuksek / 1024**2


def uygulama_olc(istemci: httpx.Client, model: str, yol: Path) -> float:
    basla = time.perf_counter()
    yanit = istemci.post(f"/api/takeoff/models/{model}/revisions", data={"label": yol.stem}, files={"file": (yol.name, yol.read_bytes())})
    yanit.raise_for_status()
    while True:
        m = next(m for m in istemci.get("/api/takeoff/models").json() if m["id"] == model)
        r = next(r for r in m["revisions"] if r["id"] == yanit.json())
        if r["status"] in ("Ready", "Failed"):
            if r["status"] == "Failed" or r["geometryStatus"] != "Done":
                raise SystemExit(f"Model okunamadı: {r['error']} {r['geometryStatus']}")
            return time.perf_counter() - basla
        time.sleep(0.1)


if __name__ == "__main__":
    ayrac = argparse.ArgumentParser()
    ayrac.add_argument("--api")
    api = ayrac.parse_args().api
    istemci = model = None
    if api:
        istemci = httpx.Client(base_url=api, timeout=120)
        istemci.post("/api/auth/demo", json={"role": "Admin"}).raise_for_status()
        proje = istemci.get("/api/projects").json()["items"][0]["id"]
        yanit = istemci.post("/api/takeoff/models", json={"projectId": proje, "name": f"Benchmark {time.time():.0f}"})
        yanit.raise_for_status()
        model = yanit.json()
    try:
        with tempfile.TemporaryDirectory() as klasor:
            print("| Eleman | Dosya | Worker süresi | Worker belleği |" + (" Uygulamada toplam |" if api else ""))
            print("|---:|---:|---:|---:|" + ("---:|" if api else ""))
            for kat in KATLAR:
                yol = model_uret(kat, Path(klasor))
                eleman, sure, bellek = worker_olc(yol)
                satir = f"| {eleman} | {yol.stat().st_size / 1024**2:.1f} MB | {sure:.1f} sn | {bellek:.0f} MB |"
                print(satir + (f" {uygulama_olc(istemci, model, yol):.1f} sn |" if api else ""), flush=True)
    finally:
        if model:
            istemci.delete(f"/api/takeoff/models/{model}")
