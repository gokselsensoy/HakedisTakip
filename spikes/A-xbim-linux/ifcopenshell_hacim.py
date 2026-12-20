# Spike A (devam): Aynı IFC duvarının hacmini Linux'ta IfcOpenShell geometri motoruyla hesaplar.
import platform, sys, time
import ifcopenshell, ifcopenshell.geom, ifcopenshell.util.shape

dosya = sys.argv[1]
model = ifcopenshell.open(dosya)
solid = model.by_type("IfcExtrudedAreaSolid")[0]
ayar = ifcopenshell.geom.settings()
t = time.perf_counter()
shape = ifcopenshell.geom.create_shape(ayar, solid)
hacim = ifcopenshell.util.shape.get_volume(shape)
ms = (time.perf_counter() - t) * 1000
print(f"OS: {platform.platform()} | IfcOpenShell {ifcopenshell.version}")
print(f"Hacim: {hacim:.4f} m3 (beklenen 3.0000) — {ms:.0f} ms")
print("SONUÇ: ÇALIŞTI" if abs(hacim - 3.0) < 1e-6 else "SONUÇ: HACİM YANLIŞ")
