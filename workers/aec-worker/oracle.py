"""Karşılaştırma verisi: iki revizyonun servis çıktısı ve ifcdiff'in bulduğu farklar.

.NET'teki revizyon karşılaştırması bu dosyalara karşı sınanır. Yeniden üretmek için: python oracle.py
"""
import contextlib
import io
import json
from pathlib import Path

import ifcdiff
import ifcopenshell

DATA = Path(__file__).parents[2] / "datasets" / "ifc"


def diff() -> dict:
    old, new = (ifcopenshell.open(str(DATA / f"bina_rev{rev}.ifc")) for rev in "AB")
    # "property" kullanılmaz: özellik setlerini STEP satır numarasıyla birlikte karşılaştırıp her elemanı değişmiş sayıyor (0.9.0).
    comparison = ifcdiff.IfcDiff(old, new, relationships=["attributes", "geometry", "type", "container"])
    with contextlib.redirect_stdout(io.StringIO()):
        comparison.diff()
    # Bizim karşılaştırmamız boşlukları ayrı eleman saymaz; duvarın net alanında görünürler.
    def elements(ids, model):
        return sorted(i for i in ids if model.by_guid(i).is_a("IfcElement") and not model.by_guid(i).is_a("IfcFeatureElement"))
    return {
        "added": elements(comparison.added_elements, new),
        "deleted": elements(comparison.deleted_elements, old),
        "changed": elements(comparison.change_register, new),
    }


if __name__ == "__main__":
    import app

    for rev in "AB":
        result = app.run(str(DATA / f"bina_rev{rev}.ifc"))
        result["milliseconds"] = 0
        (DATA / f"bina_rev{rev}.analysis.json").write_text(json.dumps(result, ensure_ascii=False, indent=1) + "\n", "utf-8", newline="\n")
    (DATA / "ifcdiff_A_B.json").write_text(json.dumps(diff(), indent=1) + "\n", "utf-8", newline="\n")
