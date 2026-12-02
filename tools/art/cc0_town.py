#!/usr/bin/env python3
"""The village's buildings from modelled CC0 kits -> Assets/Art/Models/Town/*.obj.txt (design/arte/nivel-de-estilo.md,
rule 6; design/arte/auditoria-arte-programado.md, section 4.1).

  * Street houses (Medio): composed only from pieces of the Quaternius Medieval Village MegaKit, Standard (CC0): walls of
    uneven brick or plaster with their modelled timber frame, the kit's tiled roofs and brick gables, chimneys, windows,
    shutters, doors and vines. The kit colours with textures; Nucleo recolours by group, so every face goes to a group
    by its material (MI_*). The timbering, the roof tiles and the window frames are geometry in this kit, so they
    survive the recolour; only the brick pattern (a texture) is lost.
  * Back houses, church tower and lab tower (Fondo): whole buildings of KayKit Medieval Hexagon (Kay Lousberg, CC0),
    coloured from one gradient atlas, so each face is sampled in the atlas and put in a group by its colour.

Groups (biome materials "house.<group>" / "farHouse.<group>" in pueblo.json):
  town_beam town_plaster town_stone town_roof town_soffit town_glow town_glass town_doorLit town_dark town_ivy town_wood
  town_lab
Notes read by the game: "# chimney x y z" (smoke, PrologueSets), "# bell x y z", "# pulley x y z".

  * The town gate towers over the side doors of the open-sky village rooms (P2, P3): square towers stacked from
    Kenney Castle Kit 2.0 storeys (CC0), one model per height so no storey repeats next to an identical one.
  * The lab tower (Fondo): a squat Castle Kit tower, no balcony, turquoise window storey (lab_tower).

Usage: python3 -I tools/art/cc0_town.py <MegaKit folder with OBJ/> <KayKit folder with Assets/obj/> <out folder>
                                       [<Castle Kit folder with "Models/OBJ format">]
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from png_min import read_png  # noqa: E402

MEGA = {
    "MI_WoodTrim": "town_beam", "MI_WoodTrim_Wear": "town_beam", "MI_Plaster": "town_plaster",
    "MI_Brick": "town_stone", "MI_UnevenBrick": "town_stone", "MI_RockTrim": "town_stone", "MI_RedBrick": "town_stone",
    "MI_RoundTiles": "town_roof", "MI_WindowGlass": "town_glass", "MI_Vine": "town_ivy", "MI_MetalOrnaments": "town_dark",
}


def load_obj(path):
    """(vertices, uvs, faces) with faces = (material, [(v index, uv index)])."""
    v, vt, faces, mat = [], [], [], None
    for line in open(path):
        p = line.split()
        if not p:
            continue
        if p[0] == "v":
            v.append(tuple(float(x) for x in p[1:4]))
        elif p[0] == "vt":
            vt.append((float(p[1]), float(p[2])))
        elif p[0] == "usemtl":
            mat = p[1]
        elif p[0] == "f":
            idx = [q.split("/") for q in p[1:]]
            faces.append((mat, [(int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1) for a in idx]))
    return v, vt, faces


class Mesh:
    """Faces grouped by material, in OBJ space (y up, the camera-facing side is +z)."""
    def __init__(self, credit):
        self.groups, self.notes, self.credit = {}, [], credit

    def add(self, src, group_of, rot=0.0, offset=(0, 0, 0), scale=(1, 1, 1), remap=None):
        """Adds a kit piece turned by `rot` degrees about y (+z goes to +x at 90), scaled, then moved. `group_of(mat,
        uvs)` names each face's group; `remap` swaps groups for this piece (a lit window's glass, say)."""
        v, vt, faces = src
        c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
        pts_all = []
        for mat, f in faces:
            g = group_of(mat, [vt[t] for _, t in f if t >= 0])
            if g is None:
                continue
            if remap:
                g = remap.get(g, g)
            pts = []
            for i, _ in f:
                x, y, z = v[i][0] * scale[0], v[i][1] * scale[1], v[i][2] * scale[2]
                pts.append((x * c + z * s + offset[0], y + offset[1], -x * s + z * c + offset[2]))
            self.groups.setdefault(g, []).append(pts)
            pts_all += pts
        return pts_all

    def quad(self, g, pts):
        """A flat quad seen from both sides."""
        self.groups.setdefault(g, []).append(list(pts))
        self.groups[g].append(list(reversed(pts)))

    def write(self, path, name):
        out, verts, body = [f"# {name}: {self.credit}, regrouped for Nucleo by tools/art/cc0_town.py", f"o {name}"] + self.notes, [], []
        for m in sorted(self.groups):
            body.append(f"usemtl {m}")
            for pts in self.groups[m]:
                ids = []
                for p in pts:
                    verts.append(p)
                    ids.append(len(verts))
                body.append("f " + " ".join(str(i) for i in ids))
        out += ["v %.4f %.4f %.4f" % p for p in verts] + body
        open(path, "w").write("\n".join(out) + "\n")


def mega_group(mat, _uvs):
    return MEGA.get(mat, "town_beam")


# ------------------------------------------------------------------------------------------------ MegaKit street houses
STOREY, MOD = 3.0, 2.0      # the kit's wall module: 2 m wide, 3 m tall, its outer face on z = 0 facing +z


def mega_house(lib, spec, seed):
    """A house `w` modules wide (2 m each), `d` deep, of `floors` storeys. `front[f]` names the front module of each
    cell per storey, bottom first: "door", "win" (wide window), "thin" (thin window) or "wall". Ground floor of uneven
    brick when `brick`, upper floors plaster with the kit's timber frame. A tiled roof with its ridge along x (the front
    slope faces the street), brick gables on the sides, an optional chimney and vines under the eaves."""
    w, d, floors, brick, front, chimney, vines = spec
    m = Mesh("Quaternius Medieval Village MegaKit (CC0, quaternius.com)")
    W, D = w * MOD, d * MOD
    k = seed * 7
    for f in range(floors):
        stone = brick and f == 0
        base = "Wall_UnevenBrick" if stone else "Wall_Plaster"
        y = f * STOREY
        for i in range(w):
            x = -W / 2 + MOD * (i + 0.5)
            kind = front[f][i]
            if kind == "door":
                m.add(lib(base + "_Door_Round"), mega_group, 0, (x, y, D / 2))
                lit = (seed + i) % 3 != 1
                if lit:
                    # the door stands open: warm light inside, no leaf (a swung leaf read as a slab in front) (design/arte/pueblo.md, section 5)
                    m.quad("town_doorLit", [(x - 0.55, y, D / 2 - 0.12), (x + 0.55, y, D / 2 - 0.12),
                                            (x + 0.55, y + 2.3, D / 2 - 0.12), (x - 0.55, y + 2.3, D / 2 - 0.12)])
                else:
                    m.add(lib("Door_1_Round"), mega_group, 0, (x - 0.53, y, D / 2 - 0.05))
            elif kind in ("win", "thin"):
                wall = base + ("_Window_Wide_Round" if kind == "win" else "_Window_Thin_Round")
                m.add(lib(wall), mega_group, 0, (x, y, D / 2))
                k = (k * 1103515245 + 12345) & 0x7FFFFFFF
                lit = (k >> 8) % 8 < 3          # 30-40 % of the windows lit (pueblo.md, section 5)
                win = "Window_Wide_Round1" if kind == "win" else "Window_Thin_Round1"
                m.add(lib(win), mega_group, 0, (x, y, D / 2), remap={"town_glass": "town_glow" if lit else "town_glass"})
                if kind == "win" and (k >> 12) % 3 == 0:
                    m.add(lib("WindowShutters_Wide_Round_Open"), mega_group, 0, (x, y, D / 2))
            else:
                m.add(lib(base + "_Straight"), mega_group, 0, (x, y, D / 2))
            m.add(lib(base + "_Straight"), mega_group, 180, (x, y, -D / 2))
        for j in range(d):
            z = -D / 2 + MOD * (j + 0.5)
            side = "Wall_UnevenBrick_Window_Wide_Round" if (stone and j == d - 1 and seed % 2) else base + "_Straight"
            m.add(lib(side), mega_group, 90, (W / 2, y, z))
            m.add(lib(base + "_Straight"), mega_group, -90, (-W / 2, y, z))
            if "Window" in side:
                m.add(lib("Window_Wide_Round1"), mega_group, 90, (W / 2, y, z))
        # the brick corner is modelled brick by brick (1800 faces): only on the two street corners
        for cx, cz, r in ((W / 2, D / 2, 0), (-W / 2, D / 2, -90), (W / 2, -D / 2, 90), (-W / 2, -D / 2, 180)):
            corner = "Corner_Exterior_Brick" if stone and cz > 0 else "Corner_Exterior_Wood"
            m.add(lib(corner), mega_group, r, (cx, y, cz))
    # a stone plinth at ground level round the street face and the sides (the kit's exterior border), so the house
    # stands on the ground instead of on its bare wall foot
    for i in range(w):
        m.add(lib("Prop_ExteriorBorder_Straight%d" % (1 + (seed + i) % 2)), mega_group, 0, (-W / 2 + MOD * (i + 0.5), 0, D / 2))
    for j in range(d):
        z = -D / 2 + MOD * (j + 0.5)
        m.add(lib("Prop_ExteriorBorder_Straight%d" % (1 + (seed + j) % 2)), mega_group, 90, (W / 2, 0, z))
        m.add(lib("Prop_ExteriorBorder_Straight%d" % (2 - (seed + j) % 2)), mega_group, -90, (-W / 2, 0, z))
    top = floors * STOREY
    # roof: the kit's "<span>x<length>" piece has its ridge along z; turned 90 its ridge runs along the street
    roof = lib(f"Roof_RoundTiles_{D:.0f}x{W:.0f}")
    pts = m.add(roof, mega_group, 90, (0, top, 0))
    eave = min(p[1] for p in pts)
    for sgn in (1, -1):
        m.add(lib(f"Roof_Front_Brick{D:.0f}"), mega_group, 90 * sgn, (sgn * W / 2, top, 0))
    if chimney is not None:
        cx = -W / 2 + MOD * (chimney + 0.5)
        cp = m.add(lib("Prop_Chimney"), mega_group, 0, (cx, top + 0.6, -D / 4))
        ty = max(p[1] for p in cp)
        m.notes.append("# chimney %.3f %.3f %.3f" % (cx, ty, -D / 4))
    # vines hanging from the eaves over the street face, never two alike (kit pieces 1, 2, 4, 5, 6, 9)
    names = ["Prop_Vine1", "Prop_Vine2", "Prop_Vine4", "Prop_Vine5", "Prop_Vine6", "Prop_Vine9"]
    for n in range(vines):
        x = -W / 2 + 0.6 + (W - 1.2) * ((seed * 0.37 + n * 0.61) % 1.0)
        m.add(lib(names[(seed + n * 2) % len(names)]), mega_group, 0, (x, top - 0.05, D / 2 + 0.12))
    m.notes.append("# eave %.3f" % eave)
    return m


MEGA_HOUSES = {
    # name: (modules wide, deep, storeys, brick ground floor, front per storey, chimney cell, vines)
    "a": (3, 2, 2, True, [["door", "win", "wall"], ["win", "wall", "thin"]], 2, 2),
    "b": (2, 2, 2, False, [["door", "thin"], ["thin", "win"]], None, 1),
    "c": (4, 2, 2, True, [["thin", "door", "wall", "win"], ["win", "thin", "win", "wall"]], 3, 2),
    "d": (3, 3, 2, True, [["wall", "door", "thin"], ["win", "thin", "win"]], 0, 1),
    "e": (2, 2, 2, True, [["win", "door"], ["thin", "thin"]], 1, 1),
    "f": (4, 2, 2, False, [["win", "door", "wall", "thin"], ["thin", "wall", "win", "win"]], None, 2),
}


# ------------------------------------------------------------------------------------------------ KayKit back buildings
class Atlas:
    """KayKit's gradient atlas: a face's group comes from its colour (red roofs, brown timber, light plaster, grey
    stone, dark openings, yellow lit windows)."""
    def __init__(self, png):
        self.w, self.h, self.rows = read_png(png)

    def group(self, _mat, uvs):
        if not uvs:
            return "town_stone"
        u = sum(a for a, _ in uvs) / len(uvs)
        t = sum(b for _, b in uvs) / len(uvs)
        x = min(self.w - 1, max(0, int((u % 1.0) * self.w)))
        y = min(self.h - 1, max(0, int((1.0 - (t % 1.0)) * self.h)))
        r, g, b = [c / 255.0 for c in self.rows[y][x][:3]]
        mx, mn = max(r, g, b), min(r, g, b)
        sat = (mx - mn) / mx if mx > 0 else 0.0
        if mx < 0.2:
            return "town_dark"
        if r > 0.6 and g > 0.5 and b < 0.35 and sat > 0.45:
            return "town_glow"
        if r == mx and sat > 0.6:
            return "town_roof"
        if b == mx and sat > 0.3:
            return "town_glass"
        if g == mx and sat > 0.3:
            return "town_ivy"
        if r == mx and sat > 0.2:
            return "town_beam" if mx < 0.62 else "town_wood"
        return "town_plaster" if mx > 0.72 else "town_stone"


KAY_BUILDINGS = {
    # name: (KayKit buildings/red/<file>.obj parts, a note line or None)
    "house-k1": (["building_home_A_red"], None),
    "house-k2": (["building_home_B_red"], None),
    "house-k3": (["building_tavern_red"], None),
    "house-k4": (["building_blacksmith_red"], None),
    "house-k5": (["building_market_red"], None),
    "belltower": (["building_church_red"], "bell"),
}


def kay_building(kay, atlas, parts, note, mega_lib):
    m = Mesh("KayKit Medieval Hexagon Pack (Kay Lousberg, CC0, www.kaylousberg.com)")
    pts = []
    for p in parts:
        p, dy = p if isinstance(p, tuple) else (p, 0.0)
        pts += m.add(load_obj(os.path.join(kay, "Assets", "obj", "buildings", "red", p + ".obj")), atlas.group, offset=(0, dy, 0))
    if note == "pulley":
        # the village's only turquoise window (pueblo.md, P2 stretch 1): the MegaKit's thin window, its glass town_lab,
        # set into the tower's street face under the top
        top = max(p[1] for p in pts)
        yw = top * 0.62
        zf = max(p[2] for p in pts if abs(p[1] - yw) < 0.12 and abs(p[0]) < 0.15)
        m.add(mega_lib("Window_Thin_Round1"), mega_group, 0, (0.0, yw - 0.13, zf + 0.005), (0.11, 0.11, 0.11),
              remap={"town_glass": "town_lab"})
    if note:
        ys = [p[1] for p in pts]
        top = max(ys)
        # the bell hangs in the upper quarter; the pulley arm leaves the lab tower's top on the street side
        if note == "bell":
            # the bell hangs on the street face of the church's tower, under its spire
            peak = max(pts, key=lambda p: p[1])
            yb = top * 0.68
            near = [p for p in pts if abs(p[1] - yb) < 0.08 and abs(p[0] - peak[0]) < 0.12]
            zb = max(p[2] for p in near) + 0.03 if near else peak[2]
            m.notes.append("# bell %.3f %.3f %.3f" % (peak[0], yb, zb))
        else:
            m.notes.append("# pulley 0.450 %.3f 0.000" % (top * 0.85))
    return m


# ------------------------------------------------------------------------------------------------ Castle Kit gate towers
class CastleAtlas(Atlas):
    """Kenney Castle Kit's atlas: stone in warm tones (three values by brightness), dark slits, blue roofs, brown wood."""
    def group(self, _mat, uvs):
        if not uvs:
            return "town_stone"
        u = sum(a for a, _ in uvs) / len(uvs)
        t = sum(b for _, b in uvs) / len(uvs)
        x = min(self.w - 1, max(0, int((u % 1.0) * self.w)))
        y = min(self.h - 1, max(0, int((1.0 - (t % 1.0)) * self.h)))
        r, g, b = [c / 255.0 for c in self.rows[y][x][:3]]
        if max(r, g, b) < 0.33:
            return "town_dark"
        if b > r:
            return "town_roof"
        if r - b < 0.25 and r < 0.75:
            return "town_beam"
        lum = 0.3 * r + 0.59 * g + 0.11 * b
        # the kit's main course sits at lum 0.70-0.78: it is the mid stone, not the shade (it read as a dark slab)
        return "town_stoneLight" if lum > 0.84 else ("town_stone" if lum > 0.665 else "town_stoneDark")


CASTLE_TOWERS = {
    # name: storeys bottom up (the arch sits over the doorway below)
    "castle-tower-2": ["tower-square-arch", "tower-square-mid-windows", "tower-square-top"],
    "castle-tower-3": ["tower-square-arch", "tower-square-mid", "tower-square-mid-windows", "tower-square-top"],
    "castle-tower-4": ["tower-square-arch", "tower-square-mid-windows", "tower-square-mid", "tower-square-mid-open", "tower-square-top"],
    "castle-tower-5": ["tower-square-arch", "tower-square-mid", "tower-square-mid-windows", "tower-square-mid", "tower-square-mid-open", "tower-square-top"],
}


# The laboratory's tower (pueblo.md, P2 stretch 1): a squat square stone tower of the Castle Kit with no balcony, a
# high roof, and its window storey's dark openings in town_lab, the village's only turquoise light.
LAB_TOWER = ["tower-square-base", "tower-square-mid", "tower-square-mid-windows", "tower-square-top-roof-high"]


def lab_tower(ck, atlas):
    m = Mesh("Kenney Castle Kit 2.0 (CC0, www.kenney.nl)")
    y, pts = 0.0, []
    for n in LAB_TOWER:
        remap = {"town_dark": "town_lab"} if n.endswith("windows") else None
        got = m.add(load_obj(os.path.join(ck, "Models", "OBJ format", n + ".obj")), atlas.group, offset=(0, y, 0), remap=remap)
        pts += got
        if not n.startswith("tower-square-top"):
            y = max(p[1] for p in got) - 0.01
    xs = [p[0] for p in pts]
    # the hoist arm leaves the window storey's top on the street side
    m.notes.append("# pulley %.3f %.3f 0.000" % (max(xs), y))
    return m


def castle_tower(ck, atlas, storeys):
    m = Mesh("Kenney Castle Kit 2.0 (CC0, www.kenney.nl)")
    y = 0.0
    for n in storeys:
        pts = m.add(load_obj(os.path.join(ck, "Models", "OBJ format", n + ".obj")), atlas.group, offset=(0, y, 0))
        y = max(p[1] for p in pts) - 0.01
    return m


def main():
    mega, kay, out = sys.argv[1], sys.argv[2], sys.argv[3]
    cache = {}

    def lib(n):
        if n not in cache:
            cache[n] = load_obj(os.path.join(mega, "OBJ", n + ".obj"))
        return cache[n]

    os.makedirs(out, exist_ok=True)
    for k, (key, spec) in enumerate(MEGA_HOUSES.items()):
        mega_house(lib, spec, k + 1).write(os.path.join(out, f"house-{key}.obj.txt"), f"house-{key}")
    atlas = Atlas(os.path.join(kay, "Textures", "hexagons_medieval.png"))
    for name, (parts, note) in KAY_BUILDINGS.items():
        kay_building(kay, atlas, parts, note, lib).write(os.path.join(out, name + ".obj.txt"), name)
    n = len(MEGA_HOUSES) + len(KAY_BUILDINGS)
    if len(sys.argv) > 4:
        ck = sys.argv[4]
        catlas = CastleAtlas(os.path.join(ck, "Models", "OBJ format", "Textures", "colormap.png"))
        for name, storeys in CASTLE_TOWERS.items():
            castle_tower(ck, catlas, storeys).write(os.path.join(out, name + ".obj.txt"), name)
        lab_tower(ck, catlas).write(os.path.join(out, "lab-tower.obj.txt"), "lab-tower")
        n += len(CASTLE_TOWERS) + 1
    print(f"written {n} models to {out}")


if __name__ == "__main__":
    main()
