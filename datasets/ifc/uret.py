"""Örnek betonarme bina: üç katlı çerçeve, iki revizyon. Kendi üretimimiz (CC BY 4.0).

Kullanım: python uret.py            -> bina_revA.ifc ve bina_revB.ifc dosyalarını bu klasöre yazar
Aynı girdiyle her çalıştırmada aynı GlobalId'ler oluşur; dosyalar yeniden üretilebilir.

Rev A → Rev B:
  * Zemin kat D-Z-3 duvarı silindi
  * Zemin kat S-Z-6 kolonu 40×40 → 60×60 büyüdü (komşu kiriş ve duvarlar buna göre kısaldı)
  * 1. kat D-1-1 duvarına bir pencere eklendi
  * 2. kat K-2-1 kirişi silinip aynı yere yeniden çizildi: ölçüsü aynı, GlobalId'si farklı
"""
import sys
import uuid
from pathlib import Path

import ifcopenshell
import ifcopenshell.guid
import numpy as np
from ifcopenshell.api import aggregate, context, feature, geometry, material, project, pset, root, spatial, type as tip_api, unit

X = [0.0, 5.0, 10.0, 15.0]
Y = [0.0, 4.5, 9.0]
KAT_H, DOSEME, KIRIS_H, KIRIS_B, TEMEL_H = 3.0, 0.15, 0.50, 0.25, 0.50
KOLON, DUVAR = 0.40, 0.20
KATLAR = [("Z", "Zemin Kat", 0.0), ("1", "1. Kat", KAT_H), ("2", "2. Kat", 2 * KAT_H)]
PENCERE = (1.5, 1.2, 0.9)  # en, yükseklik, denizlik


def uret(rev: str) -> ifcopenshell.file:
    b = rev == "B"
    f = project.create_file(version="IFC4")
    kok = {}

    def yeni(sinif, ad, anahtar=None, **kw):
        e = root.create_entity(f, ifc_class=sinif, name=ad, **kw)
        e.GlobalId = guid(anahtar or f"{sinif}/{ad}")
        kok[ad] = e
        return e

    proje = yeni("IfcProject", "Örnek Betonarme Bina")
    unit.assign_unit(f, length={"is_metric": True, "raw": "METERS"})
    govde = context.add_context(
        f, context_type="Model", context_identifier="Body", target_view="MODEL_VIEW",
        parent=context.add_context(f, context_type="Model"))
    arsa, bina = yeni("IfcSite", "Arsa"), yeni("IfcBuilding", "A Blok")
    aggregate.assign_object(f, relating_object=proje, products=[arsa])
    aggregate.assign_object(f, relating_object=arsa, products=[bina])
    beton = material.add_material(f, name="C30/37", category="concrete")
    tugla = material.add_material(f, name="Tuğla 19 cm", category="brick")
    kat_nesneleri = {}
    for kod, ad, kot in [("T", "Temel", -TEMEL_H), *KATLAR]:
        k = yeni("IfcBuildingStorey", ad)
        k.Elevation = kot
        yerlestir(f, k, 0, 0, kot)
        aggregate.assign_object(f, relating_object=bina, products=[k])
        kat_nesneleri[kod] = k
    tipler = {}

    def eleman(sinif, ad, kat, x, y, z, dx, dy, dz, tip, mat, qto, anahtar=None, predefined=None):
        """Köşesi (x, y, z)'de olan dikdörtgen prizma."""
        e = yeni(sinif, ad, anahtar, predefined_type=predefined)
        profil = f.createIfcRectangleProfileDef("AREA", None, None, float(dx), float(dy))
        geometry.assign_representation(
            f, product=e, representation=geometry.add_profile_representation(f, context=govde, profile=profil, depth=float(dz)))
        yerlestir(f, e, x + dx / 2, y + dy / 2, z)
        spatial.assign_container(f, relating_structure=kat_nesneleri[kat], products=[e])
        if tip not in tipler:
            tipler[tip] = yeni(sinif + "Type", tip)
            if hasattr(tipler[tip], "PredefinedType"):
                tipler[tip].PredefinedType = predefined or "NOTDEFINED"
        tip_api.assign_type(f, related_objects=[e], relating_type=tipler[tip])
        material.assign_material(f, products=[e], material=mat)
        if mat is beton:
            pset.edit_pset(f, pset=pset.add_pset(f, product=e, name="Pset_ConcreteElementGeneral"),
                           properties={"StrengthClass": "C30/37"})
        ad_qto, degerler = qto
        pset.edit_qto(f, qto=pset.add_qto(f, product=e, name=ad_qto), properties={k: round(float(v), 6) for k, v in degerler.items()})
        return e

    # Temel: her kolonun altında tekil temel
    for i, (x, y) in enumerate([(x, y) for y in Y for x in X], 1):
        en = 1.6
        eleman("IfcFooting", f"T-{i}", "T", x - en / 2, y - en / 2, -TEMEL_H, en, en, TEMEL_H, "Tekil Temel 160x160x50", beton,
               ("Qto_FootingBaseQuantities", {"Length": en, "Width": en, "Height": TEMEL_H, "GrossVolume": en * en * TEMEL_H, "NetVolume": en * en * TEMEL_H}),
               predefined="PAD_FOOTING")

    for kod, _, kot in KATLAR:
        boyut = {}
        kolon_h = KAT_H - DOSEME
        for i, (x, y) in enumerate([(x, y) for y in Y for x in X], 1):
            a = 0.60 if b and kod == "Z" and i == 6 else KOLON
            boyut[x, y] = a
            eleman("IfcColumn", f"S-{kod}-{i}", kod, x - a / 2, y - a / 2, kot, a, a, kolon_h, f"Kolon {a * 100:.0f}x{a * 100:.0f}", beton,
                   ("Qto_ColumnBaseQuantities", {"Length": kolon_h, "CrossSectionArea": a * a, "OuterSurfaceArea": 4 * a * kolon_h,
                                                 "GrossVolume": a * a * kolon_h, "NetVolume": a * a * kolon_h}), predefined="COLUMN")
        # Kirişler kolon yüzleri arasında, döşemenin altında
        sarkan = KIRIS_H - DOSEME
        z = kot + KAT_H - KIRIS_H
        no = 0
        aciklik = [(X[i], y, X[i + 1], y) for y in Y for i in range(3)] + [(x, Y[j], x, Y[j + 1]) for x in X for j in range(2)]
        for x1, y1, x2, y2 in aciklik:
            no += 1
            p, q = boyut[x1, y1] / 2, boyut[x2, y2] / 2
            boy = (x2 - x1) + (y2 - y1) - p - q
            yatay = y1 == y2
            kose = (x1 + p, y1 - KIRIS_B / 2, boy, KIRIS_B) if yatay else (x1 - KIRIS_B / 2, y1 + p, KIRIS_B, boy)
            hacim = boy * KIRIS_B * sarkan
            eleman("IfcBeam", f"K-{kod}-{no}", kod, kose[0], kose[1], z, kose[2], kose[3], sarkan, "Kiriş 25x50", beton,
                   ("Qto_BeamBaseQuantities", {"Length": boy, "CrossSectionArea": KIRIS_B * sarkan, "OuterSurfaceArea": 2 * (KIRIS_B + sarkan) * boy,
                                               "GrossVolume": hacim, "NetVolume": hacim}),
                   anahtar="IfcBeam/K-2-1/yeniden" if b and kod == "2" and no == 1 else None, predefined="BEAM")
            # Dış aksların altına dolgu duvar
            dis = (yatay and y1 in (Y[0], Y[-1])) or (not yatay and x1 in (X[0], X[-1]))
            if not dis:
                continue
            ad = f"D-{kod}-{no}"
            if b and ad == "D-Z-3":
                continue
            h = KAT_H - KIRIS_H
            pencereler = [boy / 2] if no in (2, 8) else []
            if b and ad == "D-1-1":
                pencereler = [boy / 2]
            brut, bosluk = boy * h, len(pencereler) * PENCERE[0] * PENCERE[1]
            kose = (x1 + p, y1 - DUVAR / 2, boy, DUVAR) if yatay else (x1 - DUVAR / 2, y1 + p, DUVAR, boy)
            duvar = eleman("IfcWall", ad, kod, kose[0], kose[1], kot, kose[2], kose[3], h, "Tuğla Duvar 20", tugla,
                           ("Qto_WallBaseQuantities", {"Length": boy, "Width": DUVAR, "Height": h, "GrossSideArea": brut, "NetSideArea": brut - bosluk,
                                                       "GrossVolume": brut * DUVAR, "NetVolume": (brut - bosluk) * DUVAR}), predefined="PARTITIONING")
            for ort in pencereler:
                en, yuk, denizlik = PENCERE
                bosluk_e = yeni("IfcOpeningElement", f"B-{ad[2:]}")
                pencere = yeni("IfcWindow", f"P-{ad[2:]}")
                pencere.OverallWidth, pencere.OverallHeight = en, yuk
                for e, kalinlik in ((bosluk_e, DUVAR + 0.2), (pencere, 0.08)):
                    olcu = (en, kalinlik) if yatay else (kalinlik, en)
                    geometry.assign_representation(f, product=e, representation=geometry.add_profile_representation(
                        f, context=govde, profile=f.createIfcRectangleProfileDef("AREA", None, None, *olcu), depth=yuk))
                    mx, my = (kose[0] + ort, y1) if yatay else (x1, kose[1] + ort)
                    yerlestir(f, e, mx, my, kot + denizlik)
                feature.add_feature(f, feature=bosluk_e, element=duvar)
                feature.add_filling(f, opening=bosluk_e, element=pencere)
                spatial.assign_container(f, relating_structure=kat_nesneleri[kod], products=[pencere])
        # Döşeme kolonların ve kirişlerin üstüne oturur
        tasma = KOLON / 2
        en, boy = X[-1] + 2 * tasma, Y[-1] + 2 * tasma
        eleman("IfcSlab", f"DS-{kod}", kod, -tasma, -tasma, kot + KAT_H - DOSEME, en, boy, DOSEME, "Döşeme 15 cm", beton,
               ("Qto_SlabBaseQuantities", {"Width": DOSEME, "Perimeter": 2 * (en + boy), "GrossArea": en * boy, "NetArea": en * boy,
                                           "GrossVolume": en * boy * DOSEME, "NetVolume": en * boy * DOSEME}), predefined="FLOOR")

    # İlişki kayıtlarının kimlikleri de sabit olsun ki dosya her üretimde aynı çıksın
    adlar = {e.GlobalId for e in kok.values()}
    for i, e in enumerate(sorted((e for e in f.by_type("IfcRoot") if e.GlobalId not in adlar), key=lambda e: e.id())):
        e.GlobalId = guid(f"{e.is_a()}#{i}")
    f.header.file_name.name = f"bina_rev{rev}.ifc"
    f.header.file_name.time_stamp = "2026-12-23T00:00:00"
    return f


def guid(anahtar: str) -> str:
    return ifcopenshell.guid.compress(uuid.uuid5(uuid.NAMESPACE_URL, "https://github.com/gokselsensoy/HakedisTakip/" + anahtar).hex)


def yerlestir(f, e, x, y, z):
    m = np.eye(4)
    m[:3, 3] = [x, y, z]
    geometry.edit_object_placement(f, product=e, matrix=m)


if __name__ == "__main__":
    klasor = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    for rev in "AB":
        m = uret(rev)
        m.write(str(klasor / f"bina_rev{rev}.ifc"))
        print(rev, len(m.by_type("IfcElement")), "eleman")
