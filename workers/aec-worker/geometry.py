"""IFC geometrisinden hacim, alan ve kalıp alanı.

Kalıp kuralı: betonarme elemanın yan ve alt yüzleri kalıplanır; üst yüzler ve temelin zemine oturan altı
kalıplanmaz; başka bir betonarme elemana değen (veya içine giren) yüzey düşülür. Kuralın resmi metni
bulunamadığı için .NET tarafındaki ölçü profili "doğrulanmamış" olarak işaretlenir.
"""
from __future__ import annotations

import math
import multiprocessing
from dataclasses import dataclass, field

import ifcopenshell
import ifcopenshell.geom
import ifcopenshell.util.element
import numpy as np
from shapely import STRtree
from shapely.geometry import LineString, MultiPolygon, Polygon, box
from shapely.ops import polygonize, unary_union

CONCRETE_CLASSES = ("IfcFooting", "IfcColumn", "IfcBeam", "IfcSlab", "IfcWall", "IfcStair", "IfcStairFlight", "IfcRamp", "IfcRampFlight", "IfcPile", "IfcMember")
NON_CONCRETE_HINTS = ("tuğla", "tugla", "brick", "gazbeton", "bims", "ytong", "alçı", "gypsum", "steel", "çelik", "celik", "wood", "ahşap", "ahsap", "timber")
# Beton adı geçmiyorsa betonarme sayılmayan malzemeler (ör. betonun altındaki yalıtım katmanı elemanı betonarme olmaktan çıkarmaz).
OTHER_MATERIAL_HINTS = ("metal", "alumin", "alümin", "lumber", "plywood", "kontrplak", "insulation", "yalıtım")
CONTACT_EPS = 0.002  # m; bu kadar aralık da temas sayılır
UP = 0.7071  # normalin düşey bileşeni bundan büyükse yüz yataydır (45°)


@dataclass
class Solid:
    product: object
    vertices: np.ndarray
    triangles: np.ndarray
    normals: np.ndarray
    areas: np.ndarray
    lo: np.ndarray
    hi: np.ndarray
    volume: float | None
    is_concrete: bool
    openings: list[float] = field(default_factory=list)


def analyze(model: ifcopenshell.file) -> list[dict]:
    solids = _solids(model)
    concrete = [s for s in solids if s.is_concrete]
    tree = STRtree([box(*s.lo[:2], *s.hi[:2]) for s in concrete]) if concrete else None
    result = []
    for s in solids:
        up, down, side = s.normals[:, 2] > UP, s.normals[:, 2] < -UP, np.abs(s.normals[:, 2]) <= UP
        side_area, side_normal = _one_side(s, side)
        result.append({
            "globalId": s.product.GlobalId,
            "volume": _round(s.volume),
            "surfaceArea": _round(float(s.areas.sum())),
            "sideArea": _round(side_area),
            "topArea": _round(float(s.areas[up].sum())),
            "bottomArea": _round(float(s.areas[down].sum())),
            "formworkArea": _round(_formwork(s, concrete, tree)) if s.is_concrete else None,
            "openingAreas": [_round(a) for a in _openings(model, s, side_normal)],
            "min": [_round(v) for v in s.lo],
            "max": [_round(v) for v in s.hi],
            "isClosed": s.volume is not None,
        })
    return sorted(result, key=lambda r: r["globalId"])


def _settings() -> ifcopenshell.geom.settings:
    settings = ifcopenshell.geom.settings()
    settings.set("use-world-coords", True)
    return settings


def _solids(model: ifcopenshell.file) -> list[Solid]:
    # Donatı çubuğu gibi parçalar metraja girmez (IfcReader da okumaz); gerçek modelde sayıları binleri bulur.
    products = [e for e in model.by_type("IfcElement")
                if not e.is_a("IfcFeatureElement") and not e.is_a("IfcElementComponent") and e.Representation]
    if not products:
        return []
    iterator = ifcopenshell.geom.iterator(_settings(), model, max(1, min(4, multiprocessing.cpu_count() - 1)), include=products)
    solids = []
    if not iterator.initialize():
        return solids
    while True:
        shape = iterator.get()
        solid = _solid(model.by_id(shape.id), shape.geometry)
        if solid:
            solids.append(solid)
        if not iterator.next():
            return solids


def _solid(product, geometry) -> Solid | None:
    vertices = np.array(geometry.verts, dtype=float).reshape(-1, 3)
    triangles = np.array(geometry.faces, dtype=int).reshape(-1, 3)
    if not len(triangles):
        return None
    # Aynı noktadaki köşeler birleştirilir; kapalılık denetimi buna dayanır.
    _, first, inverse = np.unique(np.round(vertices, 6), axis=0, return_index=True, return_inverse=True)
    vertices, triangles = vertices[first], inverse.reshape(-1)[triangles]
    a, b, c = (vertices[triangles[:, i]] for i in range(3))
    cross = np.cross(b - a, c - a)
    double = np.linalg.norm(cross, axis=1)
    keep = double > 1e-12
    triangles, cross, double, a, b, c = triangles[keep], cross[keep], double[keep], a[keep], b[keep], c[keep]
    if not len(triangles):
        return None
    signed = float(np.einsum("ij,ij->i", a, np.cross(b, c)).sum() / 6)
    normals = cross / double[:, None] * (1 if signed >= 0 else -1)
    return Solid(product, vertices, triangles, normals, double / 2, vertices.min(axis=0), vertices.max(axis=0),
                 abs(signed) if _is_closed(triangles) else None, _is_concrete(product))


def _is_closed(triangles: np.ndarray) -> bool:
    """Her kenar iki yönde eşit sayıda geçiyorsa yüzey kapalıdır; değilse hacim anlamsızdır."""
    edges = np.concatenate([triangles[:, [0, 1]], triangles[:, [1, 2]], triangles[:, [2, 0]]])
    n = int(triangles.max()) + 1
    forward = np.sort(edges[:, 0].astype(np.int64) * n + edges[:, 1])
    backward = np.sort(edges[:, 1].astype(np.int64) * n + edges[:, 0])
    return bool(np.array_equal(forward, backward))


def _is_concrete(product) -> bool:
    if not any(product.is_a(c) for c in CONCRETE_CLASSES):
        return False
    names = " ".join(m.Name or "" for m in ifcopenshell.util.element.get_materials(product) if hasattr(m, "Name")).lower()
    if any(h in names for h in NON_CONCRETE_HINTS):
        return False
    # Malzemesi bilinmeyen duvar ve genel çubuk betonarme varsayılmaz: dolgu duvar veya çelik olabilir.
    known = any(h in names for h in ("beton", "concrete", "c16", "c20", "c25", "c30", "c35", "c40", "c45", "c50"))
    if not known and any(h in names for h in OTHER_MATERIAL_HINTS):
        return False
    return known or not (product.is_a("IfcWall") or product.is_a("IfcMember"))


def _one_side(s: Solid, side: np.ndarray) -> tuple[float, np.ndarray | None]:
    """Duvar gibi elemanın tek yüz alanı: en çok alanın baktığı yatay yön ve ona bakan yüzler."""
    if not side.any():
        return 0.0, None
    normals, areas = s.normals[side], s.areas[side]
    totals = [float(areas[normals @ n > 0.98].sum()) for n in _distinct(normals)]
    best = int(np.argmax(totals))
    return totals[best], _distinct(normals)[best]


def _distinct(normals: np.ndarray) -> np.ndarray:
    return np.unique(np.round(normals, 3), axis=0)


def _openings(model, s: Solid, normal) -> list[float]:
    """Elemandaki her boşluğun, elemanın ana yüzüne dik bakışta alanı."""
    relations = getattr(s.product, "HasOpenings", None) or ()
    if not relations or normal is None:
        return []
    areas = []
    for relation in relations:
        opening = relation.RelatedOpeningElement
        try:
            geometry = ifcopenshell.geom.create_shape(_settings(), opening).geometry
        except RuntimeError:
            continue
        solid = _solid(opening, geometry)
        if solid:
            areas.append(float(sum(a * max(0.0, float(n @ normal)) for a, n in zip(solid.areas, solid.normals))))
    return areas


# ---------------------------------------------------------------- Kalıp


def _formwork(s: Solid, concrete: list[Solid], tree: STRtree) -> float:
    neighbours = [concrete[i] for i in tree.query(box(*(s.lo[:2] - CONTACT_EPS), *(s.hi[:2] + CONTACT_EPS)))]
    neighbours = [o for o in neighbours if o is not s and np.all(o.lo <= s.hi + CONTACT_EPS) and np.all(o.hi >= s.lo - CONTACT_EPS)]
    on_ground = s.product.is_a("IfcFooting")
    total = 0.0
    for normal, offset, face in _planar_faces(s):
        if normal[2] > UP or (on_ground and normal[2] < -UP):
            continue
        u, v = _basis(normal)
        covered = [_section(o, normal, offset + CONTACT_EPS, u, v) for o in neighbours]
        covered = [c for c in covered if c is not None and not c.is_empty]
        total += face.difference(unary_union(covered)).area if covered else face.area
    return total


def _planar_faces(s: Solid):
    """Aynı düzlemdeki üçgenleri birleştirir: (dış normal, düzlemin uzaklığı, düzlem koordinatında çokgen)."""
    offsets = np.einsum("ij,ij->i", s.normals, s.vertices[s.triangles[:, 0]])
    groups: dict[tuple, list[int]] = {}
    for i, key in enumerate(map(tuple, np.round(np.column_stack([s.normals, offsets]), 3))):
        groups.setdefault(key, []).append(i)
    for indexes in groups.values():
        normal, offset = s.normals[indexes[0]], float(offsets[indexes[0]])
        u, v = _basis(normal)
        triangles = [Polygon(np.column_stack([p @ u, p @ v])) for p in s.vertices[s.triangles[indexes]]]
        yield normal, offset, unary_union([t for t in triangles if t.area > 1e-10])


def _basis(normal: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    helper = np.array([0.0, 0.0, 1.0]) if abs(normal[2]) < 0.9 else np.array([1.0, 0.0, 0.0])
    u = np.cross(helper, normal)
    u /= np.linalg.norm(u)
    return u, np.cross(normal, u)


def _section(o: Solid, normal: np.ndarray, offset: float, u: np.ndarray, v: np.ndarray):
    """Komşu elemanın verilen düzlemdeki kesiti. Yüzün hemen dışında komşu varsa orası temas yüzeyidir."""
    distance = o.vertices @ normal - offset
    if distance.min() >= 0 or distance.max() <= 0:
        return None
    # Tam düzleme düşen köşe kesişimi belirsiz yapar; milimetrenin binde biri kaydırılır.
    distance = np.where(np.abs(distance) < 1e-9, 1e-9, distance)
    above = distance[o.triangles] > 0
    crossing = above.any(axis=1) & ~above.all(axis=1)
    segments = []
    for triangle in o.triangles[crossing]:
        d = distance[triangle]
        points = []
        for i in range(3):
            j = (i + 1) % 3
            if d[i] * d[j] < 0:
                p, q = o.vertices[triangle[i]], o.vertices[triangle[j]]
                point = p + (q - p) * (d[i] / (d[i] - d[j]))
                points.append((round(float(point @ u), 7), round(float(point @ v), 7)))
        if len(points) == 2 and points[0] != points[1]:
            segments.append(LineString(points))
    if not segments:
        return None
    rings = list(polygonize(unary_union(segments)))
    return MultiPolygon([r for r in rings if _inside(r.representative_point(), segments)]) if rings else None


def _inside(point, segments) -> bool:
    """Tek-çift kuralı: delikli kesitte (kutu profil) iç boşluk sayılmaz."""
    x, y, crossings = point.x, point.y, 0
    for segment in segments:
        (x1, y1), (x2, y2) = segment.coords
        if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1):
            crossings += 1
    return crossings % 2 == 1


def _round(value):
    return None if value is None or not math.isfinite(value) else round(float(value), 6) + 0.0
