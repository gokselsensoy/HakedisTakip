"""Metraj Hazırlık denetimi: modelin metraja uygun olup olmadığını IDS 1.0 kurallarıyla ölçer."""
from pathlib import Path

import ifcopenshell
import ifctester.ids

IDS_FILE = Path(__file__).parent / "metraj-hazirlik.ids"
MAX_LISTED = 200


def check(model: ifcopenshell.file) -> dict:
    ids = ifctester.ids.open(str(IDS_FILE))
    ids.validate(model)
    checks = []
    for specification in ids.specifications:
        applicable = len(specification.applicable_entities)
        failed = sorted({e.GlobalId for e in specification.failed_entities if hasattr(e, "GlobalId")})
        checks.append({
            "name": specification.name,
            "description": specification.description,
            "applicable": applicable,
            "passed": applicable - len(failed),
            "failed": failed[:MAX_LISTED],
        })
    counted = [c for c in checks if c["applicable"]]
    # Skor: uygulanabilen kuralların ortalama geçme oranı. Uygulanacak eleman yoksa skor verilmez.
    score = round(100 * sum(c["passed"] / c["applicable"] for c in counted) / len(counted)) if counted else None
    return {"score": score, "checks": checks}
