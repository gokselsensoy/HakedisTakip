"""Revit'in IFC2x3 ihracına benzeyen küçük dosya (kendi üretimimiz, CC BY 4.0): uzunluklar mm, miktar kümesi "BaseQuantities",
malzeme ve beton sınıfı tipte, poz kodu sınıflandırmada, GlobalId'ler sabit."""
import uuid
from pathlib import Path

import ifcopenshell
import ifcopenshell.guid

f = ifcopenshell.file(schema="IFC2X3")
sayac = 0


def kimlik():
    global sayac
    sayac += 1
    return ifcopenshell.guid.compress(uuid.uuid5(uuid.NAMESPACE_URL, f"ifc2x3/{sayac}").hex)


kisi = f.createIfcPersonAndOrganization(f.createIfcPerson(None, "Ornek"), f.createIfcOrganization(None, "Ornek"))
gecmis = f.createIfcOwnerHistory(kisi, f.createIfcApplication(kisi.TheOrganization, "1", "uret_ifc2x3.py", "uret"), None, "ADDED", None, None, None, 0)
sifir = f.createIfcAxis2Placement3D(f.createIfcCartesianPoint((0.0, 0.0, 0.0)))
baglam = f.createIfcGeometricRepresentationContext(None, "Model", 3, 1e-5, sifir)
birimler = f.createIfcUnitAssignment([f.createIfcSIUnit(None, "LENGTHUNIT", "MILLI", "METRE"), f.createIfcSIUnit(None, "AREAUNIT", None, "SQUARE_METRE"),
                                      f.createIfcSIUnit(None, "VOLUMEUNIT", None, "CUBIC_METRE")])
proje = f.createIfcProject(kimlik(), gecmis, "IFC2x3 ornek", None, None, None, None, [baglam], birimler)


def konum(z=0.0):
    return f.createIfcLocalPlacement(None, f.createIfcAxis2Placement3D(f.createIfcCartesianPoint((0.0, 0.0, z))))


bina = f.createIfcBuilding(kimlik(), gecmis, "Bina", None, None, konum(), None, None, "ELEMENT", None, None, None)
kat = f.createIfcBuildingStorey(kimlik(), gecmis, "Normal Kat", None, None, konum(3000.0), None, None, "ELEMENT", 3000.0)
f.createIfcRelAggregates(kimlik(), gecmis, None, None, proje, [bina])
f.createIfcRelAggregates(kimlik(), gecmis, None, None, bina, [kat])


def kutu(sinif, ad, dx, dy, dz):
    profil = f.createIfcRectangleProfileDef("AREA", None, f.createIfcAxis2Placement2D(f.createIfcCartesianPoint((0.0, 0.0))), dx, dy)
    govde = f.createIfcExtrudedAreaSolid(profil, sifir, f.createIfcDirection((0.0, 0.0, 1.0)), dz)
    sekil = f.createIfcProductDefinitionShape(None, None, [f.createIfcShapeRepresentation(baglam, "Body", "SweptSolid", [govde])])
    return f.create_entity(sinif, GlobalId=kimlik(), OwnerHistory=gecmis, Name=ad, ObjectPlacement=konum(3000.0), Representation=sekil)


def miktar(eleman, uzunluk, alan, hacim):
    kume = f.createIfcElementQuantity(kimlik(), gecmis, "BaseQuantities", None, None, [
        f.createIfcQuantityLength("Length", None, None, uzunluk), f.createIfcQuantityArea("NetSideArea", None, None, alan),
        f.createIfcQuantityVolume("NetVolume", None, None, hacim)])
    f.createIfcRelDefinesByProperties(kimlik(), gecmis, None, None, [eleman], kume)


kolon = kutu("IfcColumn", "S1", 400.0, 400.0, 3000.0)
duvar = kutu("IfcWallStandardCase", "D1", 5000.0, 200.0, 3000.0)
miktar(kolon, 3000.0, 4.8, 0.48)
miktar(duvar, 5000.0, 15.0, 3.0)
f.createIfcRelContainedInSpatialStructure(kimlik(), gecmis, None, None, [kolon, duvar], kat)

sinif = f.createIfcPropertySet(kimlik(), gecmis, "Pset_ConcreteElementGeneral", None, [f.createIfcPropertySingleValue("ConcreteGrade", None, f.createIfcLabel("C35"), None)])
tip = f.createIfcColumnType(kimlik(), gecmis, "Kolon 40x40", None, None, [sinif], None, None, None, "COLUMN")
f.createIfcRelDefinesByType(kimlik(), gecmis, None, None, [kolon], tip)
f.createIfcRelAssociatesMaterial(kimlik(), gecmis, None, None, [tip], f.createIfcMaterial("Betonarme"))
tugla = f.createIfcMaterialLayerSetUsage(f.createIfcMaterialLayerSet([f.createIfcMaterialLayer(f.createIfcMaterial("Gazbeton"), 200.0, None)], None), "AXIS2", "POSITIVE", 0.0)
f.createIfcRelAssociatesMaterial(kimlik(), gecmis, None, None, [duvar], tugla)
kod = f.createIfcClassificationReference(None, "15.225.1105", "200 mm gazbeton duvar", None)
f.createIfcRelAssociatesClassification(kimlik(), gecmis, None, None, [duvar], kod)

f.header.file_name.name = "ornek_ifc2x3.ifc"
f.header.file_name.time_stamp = "2026-12-23T00:00:00"
f.write(str(Path(__file__).parent / "ornek_ifc2x3.ifc"))
