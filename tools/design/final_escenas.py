#!/usr/bin/env python3
"""Writes the two ending scripts (Assets/Nucleo/Data/final-escena.json, final-b-escena.json) from the storyboard of
2026-12-07 (design/narrativa/final.md): A1-A8 and B1-B6, each vignette alive (Orin's clips from orin-anim.json, the
golem's held poses from golem-anim.json, the light and the core changing within the shot). Run from the repo root."""
import json

HEAD = {"speaker": "loc:final.speaker", "lineBase": 1.2, "linePerChar": 0.07, "skipHold": 1, "skipLock": 1, "skipHide": 2,
        "skipFade": 0.6, "endBlack": 0.3, "arrivalFade": 1.2, "textDelay": 0.8, "autoAdvance": 0,
        "letterbox": {"px": 40, "inSeconds": 0.5, "outSeconds": 0.8, "hudSeconds": 0.4}}


def cam(x, y, zoom, push=0.6):
    return {"mode": "fixed", "x": x, "x2": x, "y": y, "zoom": zoom, "push": push}


def black(id_, secs, cues=()):
    return {"id": id_, "room": "", "seconds": secs, "camera": cam(0, -1, 0, 0), "cues": list(cues)}


def actor(who, x, face, pose="stand", prop="", z=0.0):
    return {"who": who, "x": x, "z": z, "face": face, "pose": pose, "prop": prop}


def prop(kind, x, value=0.0, z=0.0, y=0.0):
    return {"kind": kind, "x": x, "y": y, "z": z, "value": value}


def cue(at, who, what="", x=0.0, value=0.0, text=""):
    return {"at": at, "who": who, "id": "", "what": what, "x": x, "value": value, "text": text}


def line(key, at=0.0):
    return cue(at, "line", text="loc:" + key)


def shot(id_, room, secs, camera, actors=(), props=(), cues=(), light=""):
    return {"id": id_, "room": room, "seconds": secs, "fadeIn": 0.6, "fadeOut": 0.5, "light": light, "camera": camera,
            "hold": True, "bars": "", "chain": "", "actors": list(actors), "props": list(props), "cues": list(cues)}


def gap(id_):
    return black(id_, 0.3)


# ---------------------------------------------------------------- ending A: sacrifice (~50 s)
A = dict(HEAD, music="ending_theme", shots=[
    black("A0-negro", 1.5, [cue(0, "music", "set", value=2, text="ending_theme")]),
    # A1 N3: kneeling, chest to the altar; the roots (from the floor and the far wall) tense toward him on each beat;
    # his core goes from amber to white
    shot("A1-encajado", "N3", 5, cam(19.4, 4.3, 16, 0.8),
         [actor("giant", 19.55, 1, "kneel")],
         cues=[cue(0, "room", "corrupt"), cue(0, "altar", "wake"), cue(0, "altar", "lean", value=1.5),
               cue(0.6, "sound", "play", 20.5, 0.8, "altar_pickup"),
               cue(0.8, "giant", "core", 3.6, 1.0, "fffbe3")]),
    gap("A1b"),
    # A2 N3: the wave; the roots come apart into motes from the tip back to the rock; colour back; the body goes still,
    # stone with its moss (the core goes out)
    shot("A2-ola", "N3", 6, cam(18.6, 4.2, 13, 0.8),
         [actor("giant", 19.55, 1, "kneel")],
         cues=[cue(0, "room", "corrupt"), cue(0, "altar", "wake"), cue(0, "altar", "lean", value=2.5),
               cue(0, "giant", "core", 0.05, 1.0, "fffbe3"),
               cue(0.5, "room", "wave", 20.5, 40, "motes"), cue(0.5, "sound", "play", 20.5, 0.9, "purify_slam"),
               cue(0.9, "altar", "clear"), cue(1.0, "light", "alba", value=1.8),
               cue(2.2, "giant", "core", 2.6, 0.0, "f5b45c")]),
    gap("A2b"),
    # A3 G1: the camp; Orin with his back to us by the lantern; the colour comes down the walls; he turns slowly and
    # looks down
    shot("A3-color", "G1", 5, cam(16.7, 4.5, 20, 0.6),
         [actor("friend", 16.4, 1, "stand", "lantern-ground")],
         cues=[cue(0, "room", "corrupt"), cue(0, "friend", "play", value=1, text="backTurned"),
               cue(0.3, "room", "wave", 28, 40, "motes"), cue(0.3, "sound", "play", 28, 0.4, "purify_slam"),
               cue(1.7, "friend", "play", value=1, text="turnLookDown"), line("final.line.1", 0.4)], light="alba"),
    gap("A3b"),
    # A4 G1, close: the camp's altar beats with Musgo's light; Orin kneels and brings his hand near, never touching
    shot("A4-altar", "G1", 5, cam(28.1, 4.15, 21, 0.5),
         [actor("friend", 27.25, 1, "crouch")],
         cues=[cue(0, "altar", "glow", text="f2d27a"), cue(0.5, "friend", "play", value=1, text="reachShy"),
               line("final.line.2")], light="alba"),
    gap("A4b"),
    # A5 P2, from the road: the light arrives, the roots on the house fronts come apart, the lanterns light one by one
    shot("A5-pueblo", "P2", 6, cam(40, 7, -8, 1.0),
         cues=[cue(0, "room", "corrupt"), cue(0, "room", "roots-grown"), cue(0, "room", "lamps-on", 1.6, 4.0),
               cue(0.6, "room", "wave", 40, 95, "motes"), cue(0.9, "room", "roots-clear", 0.0, 3.5),
               # the night lifts: the sky warms to the morning, the moon and stars set, the haze goes gold
               cue(0.8, "room", "sky", 3.2, 0, "5aa9de,a2d4ef,f2d27a,f5b45c,a6784b,e89ab0,f2d27a"),
               cue(2.2, "room", "moon-set"), cue(0.8, "light", "amanecer", value=3.0)]),
    gap("A5b"),
    # A6 G1: Orin seated beside Musgo's place, empty and grown with grass; he wipes his face with his sleeve
    shot("A6-libre", "G1", 5, cam(15.3, 4.3, 20, 0.5),
         [actor("friend", 14.5, 1, "sit")], [prop("grass", 16.1, 1.5)],
         cues=[cue(1.0, "friend", "play", value=1, text="wipeFace"), line("final.a.free")], light="alba"),
    gap("A6b"),
    # A7 G1, close: Orin runs his fingers along the drawings of the memories hung on the cord
    shot("A7-dibujos", "G1", 5, cam(11.9, 4.9, 20, 0.5),
         [actor("friend", 12.7, -1, "stand")],
         cues=[cue(0.2, "friend", "play", value=1, text="touchCord"), cue(0.9, "friend", "walk", 11.9, 0.22),
               line("final.chose")], light="alba"),
    gap("A7b"),
    # A8 G1: Orin sits with his back against the altar beating beside him; he closes his eyes. The picture stays.
    shot("A8-compania", "G1", 6, cam(27.9, 4.2, 20, 0.6),
         [actor("friend", 27.55, -1, "sit")],
         cues=[cue(0, "altar", "glow", text="f2d27a"), cue(0.6, "friend", "play", value=1, text="leanBack"),
               line("final.a.end", 0.3)], light="alba"),
    black("A9-negro", 1.5),
])

# ---------------------------------------------------------------- ending B: return (~40 s)
B = dict(HEAD, music="ending_theme_gris", shots=[
    black("B0-negro", 1.5, [cue(0, "music", "set", value=2, text="ending_theme_gris")]),
    # B1 N3, seen from the altar: Musgo walks out toward the amber of the door; behind him the altar goes out and the
    # floor roots creep a hand's width
    shot("B1-espalda", "N3", 5, cam(14.5, 4.2, 12, 0.6),
         [actor("giant", 15.5, -1, "stand")],
         cues=[cue(0, "room", "corrupt"), cue(0, "altar", "wake"), cue(0, "altar", "lean", value=-2.0),
               cue(0.3, "giant", "walk", 6.0, 0.3), cue(0.8, "altar", "fade", value=3.5),
               cue(0.8, "sound", "play", 20.5, 0.8, "altar_fade")]),
    gap("B1b"),
    # B2 G1: Musgo comes into the camp; Orin jumps up, comes over and stops half a step away
    shot("B2-llega", "G1", 6, cam(17.2, 4.6, 16, 0.6),
         [actor("giant", 21.5, -1, "stand"), actor("friend", 14.4, 1, "sit", "lantern-ground")],
         cues=[cue(0, "room", "corrupt"), cue(0.1, "giant", "walk", 17.4, 0.3),
               cue(1.2, "friend", "stand"), cue(1.2, "friend", "play", text="startle"),
               cue(1.7, "friend", "walk", 15.5, 1.1), cue(2.75, "friend", "play", value=1, text="halt"),
               line("final.b.back", 2.0)]),
    gap("B2b"),
    # B3 G1, close: Musgo bows his head, his core beating slowly (the pose that is his look); Orin understands, lets
    # out his breath and half smiles
    shot("B3-mira", "G1", 5, cam(16.45, 4.8, 20, 0.5),
         [actor("giant", 17.3, -1, "stand"), actor("friend", 15.55, 1, "stand")],
         cues=[cue(0, "room", "corrupt"), cue(0, "giant", "period", value=2.6),
               cue(0.3, "giant", "pose", value=1.1, text="sceneBow"),
               cue(1.4, "friend", "play", value=1, text="exhale"), line("final.b.see", 1.2)]),
    gap("B3b"),
    # B4 P2, from the road: grey roots climb the house fronts, the lanterns go out one by one
    shot("B4-pueblo", "P2", 6, cam(40, 7, -8, 1.0),
         cues=[cue(0, "room", "corrupt"), cue(0, "room", "grey", value=0.9), cue(0.3, "room", "roots-climb", value=3.8),
               cue(0.8, "room", "lamps-out", value=4.4),
               # the night does not lift: the sky goes to grey stone and the light dies with the lamps
               cue(0.5, "room", "sky", 4.0, 0, "26232c,3f3b45,5f5a5c,837b75,26232c,3f3b45,5f5a5c"),
               cue(0.5, "light", "apagado", value=4.5)]),
    gap("B4b"),
    # B5 G1, close: Orin's hand on Musgo's chest; the core beats under it
    shot("B5-pecho", "G1", 5, cam(16.75, 4.6, 20, 0.5),
         [actor("giant", 17.75, -1, "stand"), actor("friend", 15.9, 1, "stand")],
         cues=[cue(0, "room", "corrupt"), cue(0, "giant", "period", value=1.9),
               cue(0.3, "friend", "reach", value=1.0), cue(0.6, "friend", "play", value=1, text="chestPress"),
               cue(0.7, "giant", "pose", value=0.9, text="sceneLookHand"), line("final.b.respect", 0.8)]),
    gap("B5b"),
    # B6 G1: Orin sits and pats the ground beside him; Musgo sits with him; the camp goes dark round them until two
    # lights are left, the lantern and the core. The picture stays.
    shot("B6-dos-luces", "G1", 7, cam(15.9, 4.45, 17, 0.6),
         [actor("giant", 17.4, -1, "stand"), actor("friend", 15.0, 1, "sit")], [prop("lantern", 14.35, z=-0.3)],
         cues=[cue(0, "room", "corrupt"), cue(0.6, "friend", "play", text="pat"),
               cue(1.9, "giant", "walk", 16.55, 0.25), cue(2.9, "giant", "situp", value=0.5),
               cue(2.2, "light", "apagado", value=4.0), cue(2.2, "room", "grey", value=0.75),
               line("final.b.place", 0.2)]),
    black("B7-negro", 1.5),
])

for path, d in (("Assets/Nucleo/Data/final-escena.json", A), ("Assets/Nucleo/Data/final-b-escena.json", B)):
    with open(path, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, indent=1, ensure_ascii=False) + "\n")
    print(path, sum(s["seconds"] for s in d["shots"]), "s")
