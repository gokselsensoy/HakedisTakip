"""metraj-hazirlik.ids dosyasını üretir. Kural değişince: python build_ids.py"""
from ifctester import ids

VERSIONS = ["IFC2X3", "IFC4", "IFC4X3_ADD2"]
CONCRETE = ["IFCCOLUMN", "IFCBEAM", "IFCSLAB", "IFCFOOTING"]
QTO = {"IFCCOLUMN": "Qto_ColumnBaseQuantities", "IFCBEAM": "Qto_BeamBaseQuantities", "IFCSLAB": "Qto_SlabBaseQuantities",
       "IFCFOOTING": "Qto_FootingBaseQuantities", "IFCWALL": "Qto_WallBaseQuantities"}


def any_of(names):
    return ids.Restriction(options={"enumeration": names})


def spec(document, name, description, classes, requirement):
    s = ids.Specification(name=name, description=description, ifcVersion=VERSIONS, minOccurs=0, maxOccurs="unbounded")
    s.applicability.append(ids.Entity(name=any_of(classes) if len(classes) > 1 else classes[0]))
    s.requirements.append(requirement)
    document.specifications.append(s)


document = ids.Ids(title="Metraj Hazırlık", description="Modelden poz metrajı çıkarılabilmesi için gereken en az bilgi", version="1.0",
                   purpose="Metraj")
structural = [*CONCRETE, "IFCWALL"]
spec(document, "Kat ataması", "Her eleman bir kata bağlı olmalı", structural,
     ids.PartOf(name="IFCBUILDINGSTOREY", relation="IFCRELCONTAINEDINSPATIALSTRUCTURE", cardinality="required"))
spec(document, "Malzeme", "Her elemanın malzemesi yazılı olmalı", structural, ids.Material(cardinality="required"))
spec(document, "Beton sınıfı", "Betonarme elemanlarda Pset_ConcreteElementGeneral.StrengthClass dolu olmalı", CONCRETE,
     ids.Property(propertySet="Pset_ConcreteElementGeneral", baseName="StrengthClass", dataType="IFCLABEL", cardinality="required"))
for entity, qto in QTO.items():
    spec(document, f"Hacim: {entity}", f"{qto}.NetVolume dolu olmalı", [entity],
         ids.Property(propertySet=qto, baseName="NetVolume", dataType="IFCVOLUMEMEASURE", cardinality="required"))

if __name__ == "__main__":
    document.to_xml("metraj-hazirlik.ids")
