import json
from pathlib import Path

import ifcopenshell
import ifcopenshell.api.material
import ifcopenshell.guid
import pytest
from fastapi.testclient import TestClient

import app as worker
import oracle

DATA = Path(__file__).parents[2] / "datasets" / "ifc"
client = TestClient(worker.app)


@pytest.fixture(scope="module")
def results():
    out = {}
    for rev in "AB":
        path = DATA / f"bina_rev{rev}.ifc"
        names = {e.GlobalId: e.Name for e in ifcopenshell.open(str(path)).by_type("IfcElement")}
        response = client.post("/analyze", content=path.read_bytes())
        assert response.status_code == 200
        body = response.json()
        out[rev] = body, {names[e["globalId"]]: e for e in body["elements"]}
    return out


@pytest.mark.parametrize("rev, name, expected", [
    ("A", "S-Z-1", 4 * 0.40 * 2.85 - 2 * 0.25 * 0.35),            # köşe kolonu, iki kiriş değiyor
    ("A", "S-Z-6", 4 * 0.40 * 2.85 - 4 * 0.25 * 0.35),            # orta kolon, dört kiriş
    ("B", "S-Z-6", 4 * 0.60 * 2.85 - 4 * 0.25 * 0.35),
    ("A", "K-Z-1", 4.6 * (0.25 + 2 * 0.35)),                      # alt + iki yan; uçlar kolona, üst döşemeye değiyor
    ("A", "T-6", 4 * 1.6 * 0.5),                                  # yalnız yanlar; alt zemine oturuyor
    ("A", "DS-Z", 15.4 * 9.4 + 2 * (15.4 + 9.4) * 0.15            # alt + kenar − kiriş ve kolon üstleri
     - 9 * 4.6 * 0.25 - 8 * 4.1 * 0.25 - 12 * 0.40 * 0.40),
])
def test_kalip_alani_elle_hesapla_ayni(results, rev, name, expected):
    assert results[rev][1][name]["formworkArea"] == pytest.approx(expected, abs=1e-4)


def test_duvar_net_alani_ve_bosluklari(results):
    wall = results["A"][1]["D-Z-2"]
    assert wall["sideArea"] == pytest.approx(4.6 * 2.5 - 1.8, abs=1e-4)
    assert wall["openingAreas"] == [pytest.approx(1.8, abs=1e-4)]
    assert wall["formworkArea"] is None  # tuğla duvar kalıplanmaz


def test_geometri_hacmi_modeldeki_miktarla_ayni(results):
    for rev, (_, elements) in results.items():
        model = ifcopenshell.open(str(DATA / f"bina_rev{rev}.ifc"))
        checked = 0
        for quantity in model.by_type("IfcQuantityVolume"):
            if quantity.Name != "NetVolume":
                continue
            element_quantity = next(i for i in model.get_inverse(quantity) if i.is_a("IfcElementQuantity"))
            element = element_quantity.DefinesOccurrence[0].RelatedObjects[0]
            assert elements[element.Name]["volume"] == pytest.approx(quantity.VolumeValue, rel=1e-5), element.Name
            checked += 1
        assert checked > 100


def test_ice_giren_kiris_kolondan_dusulur():
    """Revit'te birleştirilmemiş kiriş kolonun içine kadar uzanır; o kısım yine kalıplanmaz."""
    model = _two_boxes(beam_start=0.0)
    areas = {e["globalId"]: e["formworkArea"] for e in worker.geometry.analyze(model)}
    column, beam = model.by_type("IfcColumn")[0], model.by_type("IfcBeam")[0]
    # Kiriş kolon ekseninden başlıyor (0,20 m içeride): görünen boy 3,8 m; uçta serbest kesit yüzü de kalıplanır.
    assert areas[beam.GlobalId] == pytest.approx(3.8 * (0.25 + 2 * 0.4) + 0.25 * 0.4, abs=0.01)
    assert areas[column.GlobalId] == pytest.approx(4 * 0.4 * 3 - 0.25 * 0.4 + 0.16, abs=0.01)


def test_donati_cubugu_islenmez_ve_yalitim_betonarme_sayilmaz():
    model = _two_boxes(beam_start=0.2)
    column, beam = model.by_type("IfcColumn")[0], model.by_type("IfcBeam")[0]
    model.create_entity("IfcReinforcingBar", GlobalId=ifcopenshell.guid.new(), ObjectPlacement=beam.ObjectPlacement, Representation=beam.Representation)
    ifcopenshell.api.material.assign_material(
        model, products=[beam], material=ifcopenshell.api.material.add_material(model, name="Aluminum"))
    areas = {e["globalId"]: e["formworkArea"] for e in worker.geometry.analyze(model)}
    assert areas.keys() == {column.GlobalId, beam.GlobalId}
    assert areas[beam.GlobalId] is None


def test_eksik_bilgili_model_dusuk_skor_alir():
    model = _two_boxes(beam_start=0.2)
    readiness = worker.readiness.check(model)
    by_name = {c["name"]: c for c in readiness["checks"]}
    assert readiness["score"] == 0
    assert len(by_name["Malzeme"]["failed"]) == 2


def test_bozuk_dosya_422():
    assert client.post("/analyze", content=b"bu bir IFC degil").status_code == 422


def test_kayitli_ornekler_guncel(results):
    """.NET testleri bu iki dosyayı kullanır; servis veya model değişince: python oracle.py"""
    for rev in "AB":
        saved = json.loads((DATA / f"bina_rev{rev}.analysis.json").read_text("utf-8"))
        for old, new in zip(saved["elements"], results[rev][0]["elements"], strict=True):
            for key, value in old.items():  # işletim sistemleri arasında son hanede fark olabilir
                assert new[key] == (pytest.approx(value, abs=1e-5) if key not in ("globalId", "isClosed") else value), old["globalId"]
        assert saved["readiness"] == results[rev][0]["readiness"]
    assert json.loads((DATA / "ifcdiff_A_B.json").read_text("utf-8")) == oracle.diff()


def _two_boxes(beam_start: float) -> ifcopenshell.file:
    import numpy as np
    from ifcopenshell.api import context, geometry, project, root, unit

    f = project.create_file(version="IFC4")
    root.create_entity(f, ifc_class="IfcProject")
    unit.assign_unit(f, length={"is_metric": True, "raw": "METERS"})
    body = context.add_context(f, context_type="Model", context_identifier="Body", target_view="MODEL_VIEW",
                               parent=context.add_context(f, context_type="Model"))

    def add(ifc_class, x, dx, dy, z, dz):
        e = root.create_entity(f, ifc_class=ifc_class)
        profile = f.createIfcRectangleProfileDef("AREA", None, None, dx, dy)
        geometry.assign_representation(f, product=e, representation=geometry.add_profile_representation(f, context=body, profile=profile, depth=dz))
        m = np.eye(4)
        m[:3, 3] = [x + dx / 2, 0, z]
        geometry.edit_object_placement(f, product=e, matrix=m)

    add("IfcColumn", -0.2, 0.4, 0.4, 0.0, 3.0)
    add("IfcBeam", beam_start, 4.0 - beam_start, 0.25, 2.6, 0.4)
    return f
