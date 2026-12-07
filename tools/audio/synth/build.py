#!/usr/bin/env python3
"""Build Nucleo's synthesised audio set into Assets/Audio/ (adapted from The Pilgrim's Penance build.py).

Usage (from the repo root):
    tools/audio/build.sh                      # everything (creates the venv with numpy on first run)
    tools/audio/build.sh step drip            # only entries whose name contains one of the words

Output is WAV only (16-bit PCM). Sfx and Voice: 44.1 kHz mono. Music: 22.05 kHz stereo. Ambience: 22.05 kHz mono.
Music and Ambience are rendered at 44.1 kHz and halved with a circular low-pass so the loops stay seamless; 22.05 kHz keeps
the whole set under ~25 MB (44.1 kHz stereo would be ~45 MB). No Ogg: libsndfile's Vorbis encoder crashed here.
Every clip is loudness-normalised (BS.1770: momentary max for one-shots, integrated for loops), true peak <= -1 dBTP.
All audio is synthesised by code: no samples, no generative AI.
"""
import os
import sys
import time
import traceback
import zlib
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

try:
    import numpy as np
except ImportError:
    sys.exit("numpy is required: run tools/audio/build.sh (it creates the venv)")

import dsp  # noqa: E402
import gen_sfx as S  # noqa: E402
import gen_voice as V  # noqa: E402
import gen_music as M  # noqa: E402
import gen_new as N  # noqa: E402
import gen_bosses as B  # noqa: E402
import gen_criaturas as C  # noqa: E402
import gen_jefes_musica as JM  # noqa: E402
import gen_jefes_sfx as J  # noqa: E402
import gen_zonas_musica as ZM  # noqa: E402
import gen_agua_sfx as A  # noqa: E402
import gen_mundo_sfx as W  # noqa: E402
import gen_mundo_vivo as MV  # noqa: E402
import gen_jefes_intro as JI  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(REPO, "Assets", "Audio")

# Loudness targets (LUFS). One-shots: max momentary. Loops: integrated.
T_BIG, T_ACT, T_STEP, T_SOFT, T_UI, T_VOICE, T_DRIP = -17.0, -19.0, -23.0, -26.0, -26.0, -24.0, -30.0
T_PHRASE = -19.0  # one spoken phrase per dialogue line: as loud as an action sfx (peaks land near -6..-9 dBFS)
T_MUSIC, T_PROLOGUE, T_AMB, T_LOOP = -20.0, -22.0, -29.0, -26.0

E = []  # (folder, name, fn, target, mode, loop)


def add(folder, name, fn, target, mode="momentary", loop=False):
    E.append((folder, name, fn, target, mode, loop))


for v in range(3):
    add("Sfx", f"step_stone_{v+1}", lambda v=v: S.step_stone(v), T_STEP)
add("Sfx", "jump", S.jump, T_ACT)
add("Sfx", "land", S.land, T_ACT)
add("Sfx", "land_heavy", S.land_heavy, T_BIG)
add("Sfx", "punch_swing", S.punch_swing, T_ACT)
add("Sfx", "punch_hit", S.punch_hit, T_ACT)
add("Sfx", "wall_break", S.wall_break, T_BIG)
add("Sfx", "ram", S.ram, T_ACT)
add("Sfx", "charge_loop", S.charge_loop, T_LOOP, "integrated", True)
add("Sfx", "purify_slam", S.purify_slam, T_BIG)
add("Sfx", "crust_dissolve", S.crust_dissolve, T_ACT)
add("Sfx", "resist", S.resist, T_ACT)
add("Sfx", "deep_reject", S.deep_reject, T_ACT)
for v in range(2):
    add("Sfx", f"climb_{v+1}", lambda v=v: S.climb(v), T_SOFT)
add("Sfx", "hurt", S.hurt, T_ACT)
add("Sfx", "death", S.death, T_BIG)
add("Sfx", "rest", S.rest, T_ACT)
add("Sfx", "altar_pickup", S.altar_pickup, T_ACT)
add("Sfx", "altar_fade", S.altar_fade, T_ACT)
add("Sfx", "hatch_break", S.hatch_break, T_BIG)
add("Sfx", "boss_slam", S.boss_slam, T_BIG)
add("Sfx", "boss_shockwave", S.boss_shockwave, T_ACT)
add("Sfx", "boss_rain_warning", S.boss_rain_warning, T_ACT)
add("Sfx", "crystal_fall", S.crystal_fall, T_ACT)
add("Sfx", "node_break", S.node_break, T_BIG)
add("Sfx", "boss_defeat", S.boss_defeat, T_BIG)
add("Sfx", "gate_close", S.gate_close, T_BIG)
add("Sfx", "gate_open", S.gate_open, T_ACT)
add("Sfx", "door_transition", S.door_transition, T_SOFT)
for v in range(3):
    add("Sfx", f"drip_{v+1}", lambda v=v: S.drip(v), T_DRIP)
add("Sfx", "ui_open", S.ui_open, T_UI)
add("Sfx", "ui_move", S.ui_move, T_UI - 2)
add("Sfx", "ui_confirm", S.ui_confirm, T_UI)
# Orin's heartbeat murmur: 4 LU under the old spoken phrases, a subtle mark at the start of each line.
for v in range(len(V.FRIEND_STATEMENTS)):
    add("Voice", f"voice_friend_{v+1:02d}", lambda v=v: V.voice_friend(v), T_PHRASE - 4)
for v in range(len(V.FRIEND_QUESTIONS)):
    add("Voice", f"voice_friend_q_{v+1:02d}", lambda v=v: V.voice_friend_question(v), T_PHRASE - 4)
for v in range(3):
    add("Voice", f"voice_giant_{v+1:02d}", lambda v=v: V.voice_giant(v), T_VOICE)
add("Ambience", "cave_drone", M.cave_drone, T_AMB, "integrated", True)
add("Ambience", "water_flow", M.water_flow, T_AMB + 1, "integrated", True)
add("Ambience", "corruption_hum", M.corruption_hum, T_AMB, "integrated", True)
add("Ambience", "night_village", M.night_village, T_AMB, "integrated", True)
add("Music", "theme_grieta", M.theme_grieta, T_MUSIC, "integrated", True)
add("Music", "boss_guardian", M.boss_guardian, T_MUSIC, "integrated", True)
add("Music", "prologue_theme", M.prologue_theme, T_PROLOGUE, "integrated", True)
add("Music", "ending_theme", M.ending_theme, T_PROLOGUE, "integrated", True)
add("Music", "ending_theme_gris", M.ending_theme_gris, T_PROLOGUE, "integrated", True)

# Added by the mix pass (design/audio/mezcla.md section 4): enemy tells -21 (T_ACT-2) played at 0.5-0.6 -> -25 in game;
# enemy_defeat -19 at 0.6 -> -23.4; glyph_wake -22; heart_bloom -19; regen_tick -26; seed_spit -21;
# cart_roll -23; camp_fire -31 integrated; title_night as the other beds; theme_bosque like theme_grieta.
T_TELL, T_CAMP = T_ACT - 2, -31.0
for nm in ("polilla", "brote", "escarabajo", "raiz", "enjambre"):
    add("Sfx", f"tell_{nm}", getattr(N, f"tell_{nm}"), T_TELL)
add("Sfx", "seed_spit", N.seed_spit, T_TELL)
add("Sfx", "enemy_defeat", N.enemy_defeat, T_ACT)
add("Sfx", "glyph_wake", N.glyph_wake, -22.0)
add("Sfx", "heart_bloom", N.heart_bloom, T_ACT)
add("Sfx", "regen_tick", N.regen_tick, T_SOFT)
# Heart stones (design/sistemas/piedras-de-corazon.md 8): the loose stone is a soft cue, the completed heart an action.
add("Sfx", "heart_stone", N.heart_stone, T_SOFT)
add("Sfx", "heart_stone_full", N.heart_stone_full, T_ACT)
# Amber (design/sistemas/economia-y-mejoras.md 2, 11.1): a drop is a soft cue (three pitches), the chunk broken an action.
for v in range(3):
    add("Sfx", f"amber_pick_{v+1}", lambda v=v: N.amber_pick(v), T_SOFT)
add("Sfx", "amber_recover", N.amber_recover, T_ACT)
# Achievements (design/sistemas/logros.md): the notice is a soft cue, like the loose heart stone.
add("Sfx", "ach_unlock", N.ach_unlock, T_SOFT)
add("Sfx", "cart_roll", N.cart_roll, T_STEP)
add("Ambience", "camp_fire", N.camp_fire, T_CAMP, "integrated", True)
add("Ambience", "title_night", N.title_night, T_AMB, "integrated", True)
add("Music", "theme_bosque", N.theme_bosque, T_MUSIC, "integrated", True)

# The told prologue's own sounds (design/narrativa/prologo-escena.md, "Falta"): chain_rattle and stone_roll soft (they sit
# under the friend's voice), chain_drop / bars_lift / door_slam as action cues, door_close as a step-level detail played
# in flurries (limited in audio-mix.json), bell_toll -22 (far off, low-passed), village_dusk as the other beds.
add("Sfx", "chain_rattle", N.chain_rattle, T_SOFT)
add("Sfx", "chain_drop", N.chain_drop, T_ACT)
add("Sfx", "bars_lift", N.bars_lift, T_ACT)
for v in range(3):
    add("Sfx", f"door_close_{v+1}", lambda v=v: N.door_close(v), T_STEP)
add("Sfx", "door_slam", N.door_slam, T_TELL)
add("Sfx", "bell_toll", N.bell_toll, -22.0)
# Recogerse (design/sistemas/recogerse.md 3.10): the mote is soft, the deny barely audible.
add("Sfx", "core_gain", N.core_gain, T_SOFT)
add("Sfx", "core_full", N.core_full, T_ACT)
add("Sfx", "recogerse_loop", N.recogerse_loop, T_ACT)
add("Sfx", "recogerse_heal", N.recogerse_heal, T_ACT)
add("Sfx", "recogerse_break", N.recogerse_break, T_ACT)
add("Sfx", "ui_deny", N.ui_deny, T_UI - 4)
# Pisotón (design/sistemas/pisoton.md 3.9): windup and drop are soft cues, the contacts are actions.
add("Sfx", "stomp_windup", N.stomp_windup, T_SOFT)
add("Sfx", "stomp_drop", N.stomp_drop, T_SOFT)
add("Sfx", "stomp_bounce", N.stomp_bounce, T_ACT)
add("Sfx", "stomp_land", N.stomp_land, T_ACT)
add("Sfx", "stomp_break", N.stomp_break, T_ACT)
add("Sfx", "stone_roll", N.stone_roll, T_STEP)
add("Ambience", "village_dusk", N.village_dusk, T_AMB, "integrated", True)

# One theme per boss, two intensities (gen_bosses.py): phase 1 at T_MUSIC like the zone themes, phase 2 1.5 dB hotter.
# Each pair shares grid and phase-1 layers, so NucleoAudio switches at the same playback position (on the beat).
T_BOSS2 = T_MUSIC + 1.5
add("Music", "boss_guardian_2", B.boss_guardian_2, T_BOSS2, "integrated", True)
add("Music", "boss_guardiana", B.boss_guardiana, T_MUSIC, "integrated", True)
add("Music", "boss_guardiana_2", B.boss_guardiana_2, T_BOSS2, "integrated", True)
# The other bosses' themes (gen_jefes_musica.py): same levels; La Sombra has a third phase another 1.5 dB hotter.
for nm in ("serpiente", "capataz", "centinela", "ahogado", "sombra"):
    add("Music", f"boss_{nm}", getattr(JM, f"boss_{nm}"), T_MUSIC, "integrated", True)
    add("Music", f"boss_{nm}_2", getattr(JM, f"boss_{nm}_2"), T_BOSS2, "integrated", True)
add("Music", "boss_sombra_3", JM.boss_sombra_3, T_BOSS2 + 1.5, "integrated", True)
# One exploration theme per zone that borrowed another's (gen_zonas_musica.py), at the zone-theme level.
for nm in ZM.THEMES:
    add("Music", f"theme_{nm}", getattr(ZM, f"theme_{nm}"), T_MUSIC, "integrated", True)


# Own sounds for the newest creatures (gen_criaturas.py, docs/enemigos.md): tells at T_TELL like the other enemy tells,
# attacks and impacts at T_ACT, the bosses' big hits at T_BIG, quiet details (embers, the centinela's turn and tink) at
# T_STEP/T_SOFT. The wired volume in the data json brings them down to the in-game levels of the sounds they replace.
add("Sfx", "tell_murcielago", C.tell_murcielago, T_TELL)
add("Sfx", "murcielago_swoop", C.murcielago_swoop, T_TELL)
add("Sfx", "tell_escoria", C.tell_escoria, T_TELL)
add("Sfx", "escoria_hop", C.escoria_hop, T_TELL)
add("Sfx", "escoria_land", C.escoria_land, T_ACT)
add("Sfx", "escoria_embers", C.escoria_embers, T_SOFT)
add("Sfx", "centinela_turn", C.centinela_turn, T_STEP)
add("Sfx", "tell_centinela", C.tell_centinela, T_TELL)
add("Sfx", "centinela_kick", C.centinela_kick, T_ACT)
add("Sfx", "centinela_tink", C.centinela_tink, T_TELL)
add("Sfx", "tell_serpiente", C.tell_serpiente, T_TELL)
for nm in ("cross", "sweep", "spit", "lunge"):  # one tell per attack (roadmap 0t; the crossing replaced the dive, 0ac)
    add("Sfx", f"tell_serpiente_{nm}", getattr(C, f"tell_serpiente_{nm}"), T_TELL)
add("Sfx", "serpiente_dive", C.serpiente_dive, T_ACT)
add("Sfx", "serpiente_sweep", C.serpiente_sweep, T_ACT)
add("Sfx", "serpiente_spit", C.serpiente_spit, T_TELL)
add("Sfx", "capataz_raise", C.capataz_raise, T_ACT)
add("Sfx", "capataz_slam", C.capataz_slam, T_BIG)
add("Sfx", "capataz_shockwave", C.capataz_shockwave, T_ACT)
add("Sfx", "capataz_scrape", C.capataz_scrape, T_TELL)
add("Sfx", "capataz_slag_whistle", C.capataz_slag_whistle, T_TELL)
add("Sfx", "capataz_cool", C.capataz_cool, T_ACT)

# Own sounds for the last three bosses, the anguila and the draco (gen_jefes_sfx.py): tells at T_TELL, attacks at T_ACT,
# the big landings, emerge, stomp and defeats at T_BIG, small details (a rune going out, an orb, a glob) at T_SOFT/T_STEP.
JEFES = {
    "ultimo_shield": T_TELL, "tell_ultimo_beam_low": T_TELL, "tell_ultimo_beam_high": T_TELL, "ultimo_beam": T_ACT,
    "tell_ultimo_bash": T_TELL, "ultimo_bash": T_ACT, "tell_ultimo_leap": T_TELL, "ultimo_land": T_BIG,
    "ultimo_awaken": T_ACT, "ultimo_pillars_rise": T_ACT, "ultimo_pillar_warn": T_TELL, "ultimo_pillar_pulse": T_ACT,
    "ultimo_defeat": T_BIG, "ultimo_rune_out": T_SOFT, "ultimo_kneel": T_ACT,
    "ultimo_pillar_crack": T_ACT, "ultimo_pillar_crumble": T_ACT, "ultimo_stun": T_ACT,
    "tell_ahogado_rise": T_TELL, "ahogado_sink": T_ACT, "ahogado_emerge": T_BIG, "tell_ahogado_sweep": T_TELL,
    "ahogado_sweep": T_ACT, "tell_ahogado_spit": T_TELL, "ahogado_spit": T_TELL, "ahogado_glob": T_STEP,
    "ahogado_phase": T_ACT, "ahogado_defeat": T_BIG,
    "ahogado_hop": T_STEP, "ahogado_land": T_ACT, "tell_ahogado_stomp": T_TELL, "ahogado_stomp": T_BIG, "ahogado_slip": T_ACT,
    "tell_sombra_punch": T_TELL, "sombra_punch": T_ACT, "tell_sombra_stomp": T_TELL, "sombra_jump": T_ACT,
    "sombra_stomp": T_BIG, "tell_sombra_charge": T_TELL, "sombra_charge": T_ACT, "sombra_crash": T_BIG,
    "tell_sombra_throw": T_TELL, "sombra_throw": T_TELL, "sombra_orb": T_STEP, "tell_sombra_floor": T_TELL,
    "sombra_floor": T_ACT, "sombra_spikes": T_STEP, "sombra_phase": T_ACT, "sombra_defeat": T_BIG, "sombra_shatter": T_ACT,
    "tell_sombra_copia": T_TELL, "tell_sombra_lava": T_TELL,
    "tell_anguila": T_TELL, "anguila_dart": T_TELL, "tell_draco": T_TELL, "draco_stoop": T_TELL,
    "armor_clang": T_ACT, "crystal_head_hit": T_ACT, "serpiente_head_cue": T_TELL, "ultimo_pillar_warn_floor": T_ACT,
    "charge_ready": T_ACT, "charge_deep": T_ACT,
}
for nm, tgt in JEFES.items():
    add("Sfx", nm, getattr(J, nm), tgt)

# Own sounds for the lake crab and medusa and for the root-network travel (gen_agua_sfx.py): tells at T_TELL like the other
# enemy tells, attacks, hits and defeats at T_ACT (enemy_defeat's level), the crab's steps soft, the network's screen at
# T_UI (select at ui_move's T_UI-2), sinking and waking at T_TELL (under rest, over door_transition).
for v in range(3):
    add("Sfx", f"cangrejo_step_{v+1}", lambda v=v: A.cangrejo_step(v), T_SOFT)
AGUA = {
    "tell_cangrejo": T_TELL, "cangrejo_pinch": T_ACT, "cangrejo_shell": T_ACT, "cangrejo_hit": T_ACT,
    "cangrejo_defeat": T_ACT, "tell_medusa": T_TELL, "medusa_discharge": T_ACT, "medusa_hit": T_ACT,
    "medusa_defeat": T_ACT, "raices_open": T_UI, "raices_select": T_UI - 2, "raices_sink": T_TELL, "raices_wake": T_TELL,
}
for nm, tgt in AGUA.items():
    add("Sfx", nm, getattr(A, nm), tgt)

# The world moving on its own (gen_mundo_sfx.py, mundo.json): ambience, so under the action sounds; the distant
# ones as quiet as the drips, the heartbeat (mostly sub) a little higher so its thump is felt.
add("Sfx", "wind_gust", W.wind_gust, T_SOFT - 1)
add("Sfx", "eruption_far", W.eruption_far, T_SOFT + 2)
for v in range(3):
    add("Sfx", f"lava_bubble_{v+1}", lambda v=v: W.lava_bubble(v), T_DRIP)
    add("Sfx", f"rockfall_far_{v+1}", lambda v=v: W.rockfall_far(v), T_DRIP)
add("Sfx", "core_heartbeat", W.core_heartbeat, T_STEP)

# The bosses' shared stage (gen_jefes_intro.py, docs/enemigos.md "Entrada, muerte y barreras de los jefes"): the intro
# roars and the death boom as loud as the big hits, the burst and the barrier slam as actions, the barrier sinking softer.
JEFES_INTRO = {
    "boss_roar_stone": T_BIG, "boss_roar_beast": T_BIG, "boss_roar_shadow": T_BIG, "boss_death_boom": T_BIG,
    "boss_burst": T_ACT, "barrier_slam": T_ACT, "barrier_open": T_TELL,
}
for nm, tgt in JEFES_INTRO.items():
    add("Sfx", nm, getattr(JI, nm), tgt)

LOOP_SR = SR_HALF = dsp.SR // 2   # Music and Ambience are stored at 22.05 kHz to keep Assets/Audio under ~25 MB


def _shape(folder, x):
    """Sfx, Voice and Ambience are mono; Music is stereo."""
    if folder == "Music":
        return x if x.ndim == 2 else np.stack([x, x], axis=1)
    return x.mean(axis=1) if x.ndim == 2 else x


def _half_rate(x):
    """Halve the sample rate of a seamless loop: circular (periodic) low-pass below 10.5 kHz, then take every 2nd sample.
    Circular so the loop seam stays sample-exact."""
    n = len(x)
    assert n % 2 == 0, "loop length must be an even number of samples"
    X = np.fft.rfft(x, axis=0)
    f = np.fft.rfftfreq(n, 1 / dsp.SR)
    g = np.clip((10800.0 - f) / 1300.0, 0.0, 1.0)  # flat to 9.5 kHz, gone by 10.8 kHz (Nyquist 11.025 kHz)
    y = np.fft.irfft(X * (g[:, None] if x.ndim == 2 else g), n, axis=0)
    return y[::2]


def _write(folder, name, x):
    d = os.path.join(OUT, folder)
    os.makedirs(d, exist_ok=True)
    path = os.path.join(d, name + ".wav")
    sr = SR_HALF if folder in ("Music", "Ambience") else dsp.SR
    dsp.write_wav(path, x, bits=16, seed=zlib.crc32(name.encode()) % 100000, sr=sr)
    return path, sr


# mundo-vivo.md A.3 / C.1: the living variant of each zone theme (as loud as its theme) and three soft one-shots.
for _z in MV.THEMES:
    add("Music", f"theme_{_z}_viva", lambda _z=_z: MV.theme_viva(_z), T_MUSIC, "integrated", True)
add("Sfx", "room_bloom", MV.room_bloom, T_SOFT)
add("Sfx", "zone_heal", MV.zone_heal, T_ACT)
add("Sfx", "chime_stones", MV.chime_stones, T_SOFT)

def render(i):
    folder, name, fn, target, mode, loop = E[i]
    t0 = time.time()
    try:
        x = _shape(folder, fn())
        y, after, tp, note = dsp.normalise(x, target, mode)
        if folder in ("Music", "Ambience"):
            y = _half_rate(y)
        path, sr = _write(folder, name, y)
        return (name, os.path.relpath(path, REPO), len(y) / sr, after, tp, note, time.time() - t0, None)
    except Exception:
        return (name, None, 0, 0, 0, "", time.time() - t0, traceback.format_exc())


def main(argv):
    filters = [a for a in argv if not a.startswith("--")]
    idx = [i for i, e in enumerate(E) if not filters or any(f in e[1] for f in filters)]
    print(f"Rendering {len(idx)} clips into {os.path.relpath(OUT, REPO)}/ ...")
    fails = 0

    def report(res):
        nonlocal fails
        name, path, dur, lufs, tp, note, secs, err = res
        if err:
            fails += 1
            print(f"  FAIL {name}\n{err}")
        else:
            print(f"  {path:48s} {dur:6.2f} s  {lufs:6.1f} LUFS  {tp:5.1f} dBTP  {secs:5.1f}s {note}")

    # Short one-shots render in parallel; long loops (each needs ~1 GB) render one at a time in this process.
    light = [i for i in idx if not E[i][5]]
    heavy = [i for i in idx if E[i][5]]
    with ProcessPoolExecutor(max_workers=min(4, os.cpu_count() or 1)) as ex:
        for res in ex.map(render, light):
            report(res)
    for i in heavy:
        report(render(i))
    total = 0
    for root, _, files in os.walk(OUT):
        total += sum(os.path.getsize(os.path.join(root, f)) for f in files if f.endswith(".wav"))
    print(f"Done. Assets/Audio total: {total / 1e6:.1f} MB. Failures: {fails}")
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
