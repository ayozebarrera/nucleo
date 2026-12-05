#!/usr/bin/env python3
"""Writes design/mapa/mundo-c.html: the room plan of world C (decision 2026-12-03, map A/B/C: "dos flancos y un
pozo"). Built rooms are drawn cell by cell where the doors put them (mapa_layout.py), so their real cave shape shows;
proposed rooms (La Sima, Aguas muertas, La Cornisa, El Pozo, Ruinas, Núcleo and the moved Lagos rooms) are drawn as
dashed outlines at the size and place this file gives them. Emits a picture of the plan, never a verdict.

Usage: python3 tools/design/mundo_plan.py
"""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "design"))
import mapa_layout as ml  # noqa: E402

# Where each built zone's own layout sits in the world (mapa_completo.py). The lagos hang off B11 (L11 at its door 2).
OFFSETS = {"pueblo": (-170, 0), "grieta": (0, 0), "bosque": (265, 54), "lagos": None}
ZONES = {
    "P": ("El Pueblo", "#d9a85b"), "G": ("La Grieta", "#7cbf6a"), "B": ("Bosque hundido", "#3f9b5e"),
    "L": ("Lagos turquesa", "#45c6cf"), "S": ("La Sima", "#8f7fd6"), "M": ("Aguas muertas", "#6fa79a"),
    "K": ("La Cornisa", "#c9c9d8"), "H": ("El Pozo del gigante", "#e0c060"), "R": ("Ruinas del gigante", "#b8a888"),
    "N": ("El Núcleo", "#d0509e"), "F": ("Los Hornos del gigante", "#e0874a"),
}
# Built rooms the plan removes or moves (drawn crossed out, with the reason).
GONE = {
    "L9": "Pasa a Aguas muertas como M5 (la chimenea queda bajo la poza de B9, donde tiene que estar).",
    "L10": "Se mueve: deja sitio a L8 a la derecha de L5. Sigue colgando de la puerta de glifos de L3.",
}

# Proposed rooms: id, name, x, y, w, h, needs (to get in/through), gives, note.
P = []


def room(rid, name, x, y, w, h, needs="", gives="", note="", shape="r"):
    P.append(dict(id=rid, name=name, x=x, y=y, w=w, h=h, needs=needs, gives=gives, note=note, shape=shape))


# ---------------------------------------------------------------- La Sima: west of the Bosque, up to the Grieta
room("S1", "Boca de la sima", 92, 23, 14, 40, "LIANAS para subir", "MURO:S1",
     "Pozo bajo G3. Arriba, una pared agrietada que solo se rompe desde aquí: atajo Bosque → Grieta (G1 y el amigo "
     "a dos salas).")
room("S2", "Raíces colgantes", 106, 60, 60, 16, "LIANAS", "veta nueva (por decidir)",
     "Bóveda ancha de lianas colgadas sobre un vacío; se cruza de liana en liana.", shape="e")
room("S3", "Grieta del eco", 166, 62, 12, 56, "LIANAS + SETAS para subir; bajar es caer",
     "", "Pozo alto y fino: repisas en zigzag a 2 m y setas en las paredes. La primera vez se baja.")
room("S4", "Nido de raíz", 120, 118, 46, 20, "", "enemigo nuevo de la zona",
     "Cámara del enemigo propio de La Sima (por diseñar).", shape="e")
room("S5", "Puente de raíz", 178, 112, 122, 8, "", "",
     "Pasillo largo y bajo bajo el Bosque: una raíz enorme hace de puente sobre la nada.")
room("S6", "Bóveda baja", 300, 96, 68, 14, "", "",
     "Entra al Bosque por el refugio B13: así se descubre La Sima, desde el Bosque, a mitad de zona.")
room("S7", "Fondo de la sima", 130, 138, 24, 32, "AGUA (poza turbia)", "",
     "Poza de agua turbia que baja a Aguas muertas.")
# ---------------------------------------------------------------- Aguas muertas: long and flat under the Bosque
room("M0", "Canal negro", 60, 62, 12, 108, "AGUA", "",
     "Sigue al lago oscuro de G10 hacia abajo (antes su canal iba a L3, que está al otro lado del mundo).")
room("M1", "Charca negra", 60, 171, 60, 20, "AGUA", "", "Donde se juntan el canal de G10 y la poza de La Sima.", shape="e")
room("M2", "Galería larga", 121, 180, 140, 10, "AGUA", "", "Pasillo inundado muy largo y bajo.")
room("M3", "El Ahogado (jefe)", 256, 168, 40, 50, "AGUA", "LANZAR",
     "Jefe de Aguas muertas, en un pozo hondo: da Lanzar (purificar a distancia). Está en la otra punta del mundo respecto a los Lagos, a dos salas de casa por el canal de G10.", shape="e")
room("M4", "Remanso de raíces", 291, 182, 98, 14, "AGUA", "", "Raíces del Bosque colgando dentro del agua.")
room("M5", "Chimenea", 390, 150, 14, 46, "AGUA (corriente fuerte hacia arriba)", "",
     "La antigua L9: sube a la poza de B9 (se purifica la estera desde abajo).")
room("M6", "Lago muerto", 405, 188, 148, 12, "AGUA", "", "Agua quieta y oscura; sale a la galería L13 y a los Lagos.")
# ---------------------------------------------------------------- Lagos moved
room("L8", "Serpiente de cristal (jefa)", 776, 196, 64, 26, "AGUA + SETAS + CARGA (raíces profundas L6 → L7)", "FUERZA",
     "A la derecha de L12. El atajo de cristal con L5 (LD6) se cae: L7 y L8 ya quedan a una sala.", shape="e")
room("L10", "Cueva de ecos", 651, 236, 40, 20, "LEER + AGUA", "FRAGMENTO", "Bajo L6, por la puerta de glifos.", shape="e")
# ---------------------------------------------------------------- Los Hornos del gigante: the forge, between the Cornisa and the Lagos
room("F1", "Boca del horno", 560, 96, 50, 16, "SETAS + LANZAR (nodo alto del techo de B6)", "",
     "Entrada desde el Corazón del bosque: el nodo alto de B6 deja de ser un nicho y abre la forja.")
room("F2", "El tiro de la fragua", 610, 10, 14, 100, "", "",
     "Pozo alto con corrientes de aire caliente hacia arriba (como las del agua, sin poder nuevo).")
room("F3", "Fragua", 624, 36, 90, 32, "", "", "Taller del pueblo de piedra: yunques, crisoles, gólems a medio hacer.", shape="e")
room("F4", "Cinta de piedra", 714, 60, 120, 8, "", "", "Pasillo largo y bajo: una cinta que mueve bloques.")
room("F5", "Moldes de los gólems", 834, 26, 60, 40, "", "FRAGMENTO",
     "El molde del que salió el gigante: aquí se cuenta qué es.", shape="e")
room("F6", "El Capataz (jefe)", 760, 72, 64, 28, "", "CARGA", "Jefe de los Hornos: da Carga profunda.")
room("F7", "Escoria", 640, 90, 60, 14, "", "", "")
room("F8", "Embudo de escoria", 700, 100, 12, 26, "LANZAR (nodo alto sobre el Manantial)", "",
     "Baja a L4: segunda entrada, desde los Lagos.")
room("F9", "Respiradero", 894, 6, 16, 70, "", "",
     "Sube hacia La Cornisa (se baja desde K4; subir pide el salto por paredes). Se asoma al Pozo.")
# ---------------------------------------------------------------- La Cornisa: the east cliff, Grieta → Ruinas
room("K1", "Salida al vacío", 304, -30, 140, 8, "FUERZA (pared reforzada en G12)", "",
     "Desde el Mirador (G12), una cornisa al aire libre: el primer cielo desde el Pueblo.")
room("K2", "Ermita del ascensor", 444, -40, 40, 24, "", "descanso", "Descanso y vista del Pozo a lo lejos.", shape="e")
room("K3", "Cornisa alta", 484, -30, 230, 6, "", "", "Larga y fina; viento que empuja.")
room("K4", "Puente roto", 714, -38, 60, 16, "SETAS", "", "Se salta el hueco con setas en la pared.")
room("K5", "Cornisa del pozo", 774, -30, 172, 6, "", "", "Termina en el brocal: se ve el Pozo bajar.")
room("K6", "La torre sin escalera", 990, -36, 16, 140, "", "TREPAR (salto por paredes)",
     "Final de La Cornisa: una torre de viento con la reliquia del salto por paredes; dentro, un ascensor de piedra.")
room("K7", "Repisas del viento", 1006, 98, 60, 14, "LIANAS", "", "")
room("K8", "El ascensor de contrapeso", 1066, 104, 16, 90, "PURIFICAR", "",
     "Baja hasta el tejado del Último Centinela (R9): atajo Ruinas ↔ Grieta.")
# ---------------------------------------------------------------- El Pozo del gigante: only at the end
room("H1", "Brocal", 946, -22, 42, 14, "LANZAR + los 4 recuerdos", "",
     "El sello del Pozo: se ve desde La Cornisa todo el juego; se abre al final.", shape="e")
room("H2", "El Pozo", 960, -8, 14, 330, "solo se baja", "",
     "Caída larga con plataformas que se desmoronan; atraviesa las Ruinas, que se construyeron a su alrededor.")
# ---------------------------------------------------------------- Ruinas (9) and Núcleo (3): schematic
for rid, name, x, y, w, h, needs, gives, shp in [
    ("R1", "Puertas del pueblo", 841, 198, 40, 24, "FUERZA", "", "r"),
    ("R2", "Calle mayor", 882, 206, 77, 10, "FUERZA", "", "r"),
    ("R3", "Casas colgantes", 900, 160, 40, 40, "FUERZA", "", "e"),
    ("R7", "Torre", 870, 110, 16, 88, "TREPAR", "FRAGMENTO", "r"),
    ("R4", "Templo", 976, 186, 50, 44, "LEER", "", "e"),
    ("R5", "Cisterna", 920, 217, 30, 44, "CARGA", "", "r"),
    ("R6", "Plaza", 976, 232, 60, 20, "CARGA", "", "r"),
    ("R8", "Taller", 1036, 232, 40, 20, "CARGA + FUERZA", "", "r"),
    ("R9", "Último Centinela (jefe)", 1027, 196, 60, 34, "TREPAR", "MEMORIA_4", "e"),
    ("N1", "Antecámara", 927, 324, 80, 20, "", "", "r"),
    ("N2", "Corazón del mundo", 937, 345, 60, 30, "", "", "e"),
    ("N3", "Final", 952, 376, 30, 18, "", "", "r"),
]:
    room(rid, name, x, y, w, h, needs, gives, "Esquema: las Ruinas y el Núcleo aún no tienen salas diseñadas.", shape=shp)

# Links between rooms that are not side by side on the plan (dotted), with what they need.
LINKS = [("B6", "F1", "SETAS + LANZAR"), ("F8", "L4", "LANZAR"), ("K4", "F9", "caída"), ("G3", "S1", "MURO:S1 (se rompe desde S1)"), ("S6", "B13", ""), ("G10", "M0", "AGUA"),
         ("S7", "M1", "AGUA"), ("M5", "B9", "AGUA"), ("M6", "L13", "AGUA"), ("G12", "K1", "FUERZA"),
         ("K8", "R9", ""), ("H2", "N1", "")]


def built():
    rooms = []
    pos_by_zone = {}
    for zone, off in OFFSETS.items():
        data = json.load(open(os.path.join(ROOT, f"Assets/Nucleo/Data/Zones/{zone}.json"), encoding="utf-8"))
        pos = ml.layout(data)
        if off is None:  # lagos: L11's door 1 meets B11's door 2
            b = pos_by_zone["bosque"]
            bx, by, bw, bh = b["B11"]
            ox, oy = bx + bw + 1 - pos["L11"][0], by + bh - 8 - pos["L11"][1]
        else:
            ox, oy = off
        mine = {}
        for r in data["rooms"]:
            w, h = ml.size(r)
            x, y = pos[r["id"]]
            mine[r["id"]] = (x + ox, y + oy, w, h)
            runs = []
            for row, line in enumerate(r["grid"]):
                start = None
                for col, ch in enumerate(line + "#"):
                    if ch != "#" and start is None:
                        start = col
                    elif ch == "#" and start is not None:
                        runs.append((start, row, col - start))
                        start = None
            rooms.append(dict(id=r["id"], name=r["name"], zone=r["id"][0], x=x + ox, y=y + oy, w=w, h=h, runs=runs,
                              gives=sorted(set(r.get("gives") or [])), gone=GONE.get(r["id"], ""),
                              note=r.get("note", "")))
        pos_by_zone[zone] = mine
    return rooms


def main():
    rooms = built()
    for p in P:
        p.update(zone=p["id"][0], built=False)
    out = dict(built=rooms, proposed=P, links=LINKS, zones=ZONES)
    tpl = open(os.path.join(ROOT, "tools/design/mundo_plan.html"), encoding="utf-8").read()
    blob = json.dumps(out, ensure_ascii=False).replace("</", "<\\/")
    path = os.path.join(ROOT, "design/mapa/mundo-c.html")
    open(path, "w", encoding="utf-8").write(tpl.replace("__DATA__", blob))
    print(f"{path}: {len(rooms)} salas construidas, {len(P)} propuestas")


if __name__ == "__main__":
    main()
