# Spike C için örnek model: 6 m × 4 m tek katlı betonarme kutu (4 duvar, 1 döşeme, 4 kolon), IFC4.
# Kendi ürettiğimiz model olduğu için lisans sorunu yok; ileride "Rev A" test modeli olarak kullanılabilir.
import sys
import numpy as np
import ifcopenshell, ifcopenshell.api
from ifcopenshell.api import root, unit, context, project, spatial, geometry, aggregate

f = ifcopenshell.api.run("project.create_file", version="IFC4")
proj = root.create_entity(f, ifc_class="IfcProject", name="Ornek Bina")
unit.assign_unit(f)
model3d = context.add_context(f, context_type="Model")
body = context.add_context(f, context_type="Model", context_identifier="Body", target_view="MODEL_VIEW", parent=model3d)
site = root.create_entity(f, ifc_class="IfcSite", name="Arsa")
bina = root.create_entity(f, ifc_class="IfcBuilding", name="A Blok")
kat = root.create_entity(f, ifc_class="IfcBuildingStorey", name="Zemin Kat")
aggregate.assign_object(f, relating_object=proj, products=[site])
aggregate.assign_object(f, relating_object=site, products=[bina])
aggregate.assign_object(f, relating_object=bina, products=[kat])

def yerlestir(el, x, y, z=0.0, aci=0.0):
    m = np.eye(4); c, s = np.cos(aci), np.sin(aci)
    m[:3, :3] = [[c, -s, 0], [s, c, 0], [0, 0, 1]]; m[:3, 3] = [x, y, z]
    geometry.edit_object_placement(f, product=el, matrix=m)

L, W, H, t = 6.0, 4.0, 3.0, 0.2
duvarlar = [("D1", 0, 0, 0, L), ("D2", L, 0, np.pi / 2, W), ("D3", L, W, np.pi, L), ("D4", 0, W, -np.pi / 2, W)]
for ad, x, y, aci, uz in duvarlar:
    d = root.create_entity(f, ifc_class="IfcWall", name=ad)
    rep = geometry.add_wall_representation(f, context=body, length=uz, height=H, thickness=t)
    geometry.assign_representation(f, product=d, representation=rep)
    yerlestir(d, x, y, 0, aci); spatial.assign_container(f, relating_structure=kat, products=[d])

doseme = root.create_entity(f, ifc_class="IfcSlab", name="DS1")
rep = geometry.add_slab_representation(f, context=body, depth=0.15,
        polyline=[(0.0, 0.0), (L, 0.0), (L, W), (0.0, W)])
geometry.assign_representation(f, product=doseme, representation=rep)
yerlestir(doseme, 0, 0, H); spatial.assign_container(f, relating_structure=kat, products=[doseme])

for i, (x, y) in enumerate([(0, 0), (L, 0), (L, W), (0, W)], 1):
    k = root.create_entity(f, ifc_class="IfcColumn", name=f"S{i}")
    rep = geometry.add_profile_representation(f, context=body,
            profile=f.createIfcRectangleProfileDef("AREA", None, None, 0.3, 0.3), depth=H)
    geometry.assign_representation(f, product=k, representation=rep)
    yerlestir(k, x, y, 0); spatial.assign_container(f, relating_structure=kat, products=[k])

f.write(sys.argv[1])
for e in f.by_type("IfcElement"):
    print(e.is_a(), e.Name, e.GlobalId)
