#!/usr/bin/env python3
"""Self-test of the room lint in salas_lib.py: one tiny room per bug class, plus a clean room that must stay silent.

Run by tools/design/check_rooms.sh (python3 -I tools/design/test_salas_lib.py). Each fixture is the smallest grid that
reproduces a bug the developer reported more than once, so a lint change that stops catching it fails here.
"""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import salas_lib  # noqa: E402
from salas_lib import Room, lint_static, lint_plan  # noqa: E402

KEYS = {"PURIFICAR", "LIANAS"}


def room(rid, w=30, h=14):
    """A closed box: floor at row 11 (rows 1..10 air), doors left and right on the floor."""
    r = Room(rid, rid, w, h)
    r.carve(1, 1, w - 2, 10)
    r.door_side("L", 8, 10, "1").door_side("R", 8, 10, "2")
    return r


def checks(rid, plan=None):
    found = [c for c, _ in lint_static(rid)]
    found += [c for r, c, _ in lint_plan(plan or [(rid, KEYS)]) if r == rid]
    return found


class LintTest(unittest.TestCase):
    def setUp(self):
        salas_lib.ROOMS.clear()
        salas_lib.ACCEPT.clear()

    def test_clean_room_is_silent(self):
        r = room("OK")
        r.fill(14, 1, 15, 10, "c")                          # crust column floor to ceiling, guards door 2
        r.carve(20, 11, 23, 11, "X").fill(20, 12, 23, 12)  # 4-wide thorn pit: jumpable
        r.carve(5, 11, 8, 13).fill(6, 1, 7, 13, "v").door_side("B", 5, 8, "3")   # vines from the ceiling into a shaft
        r.save({})
        self.assertEqual(checks("OK"), [])

    def test_vine_rising_from_floor_hole_ends_in_air(self):   # G12, G5, G7, G11 before the fix
        r = room("V")
        r.carve(5, 11, 8, 13).fill(6, 9, 7, 13, "v").door_side("B", 5, 8, "3")
        r.save({})
        self.assertIn("liana-al-aire", checks("V"))

    def test_floating_crust_square(self):                    # G4 crust, B5 pillar
        r = room("C")
        r.fill(14, 6, 16, 10, "c")
        r.save({})
        self.assertIn("bloqueo-sin-anclar", checks("C"))

    def test_ceiling_vein_lining_is_anchored(self):          # G1 / B5 deep veins on the ceiling
        r = room("D")
        r.fill(10, 1, 16, 2, "D")
        r.save({})
        self.assertNotIn("bloqueo-sin-anclar", checks("D"))

    def test_forced_damage_on_wide_thorns(self):             # B5 tunnel thorns without the dash
        r = room("X")
        r.carve(10, 11, 19, 11, "X").fill(10, 12, 19, 12)  # 10 wide: no jump crosses it
        r.save({})
        self.assertIn("daño-forzado", checks("X"))

    def test_thorns_on_the_walking_row_under_a_low_ceiling(self):   # thorns on the floor of a 5 m tunnel
        r = room("T")
        r.fill(10, 1, 25, 4)
        r.carve(14, 10, 20, 10, "X")
        r.save({})
        self.assertIn("daño-forzado", checks("T"))

    def test_ledge_inside_vine_shaft(self):                  # the 'platform in the middle of the vines'
        r = room("L")
        r.fill(12, 1, 13, 10, "v").put(12, 5, "#").put(13, 5, "#")
        r.save({})
        self.assertIn("repisa-en-liana", checks("L"))

    def test_loose_shelf_beside_vines(self):
        r = room("S")
        r.fill(12, 1, 13, 10, "v").put(14, 5, "#")
        r.save({})
        self.assertIn("repisa-en-liana", checks("S"))

    def test_purposeless_crust_and_thorns(self):             # B3: corruption that adds nothing
        r = room("P")
        r.fill(18, 1, 24, 4).fill(20, 1, 22, 3, "c")         # crust in a sealed pocket: purifying it opens nothing
        r.fill(26, 1, 28, 7).carve(27, 2, 27, 3, "X")        # thorns sealed inside rock: no path goes near
        r.save({})
        self.assertIn("corrupción-sin-propósito", checks("P"))

    def test_rest_altar_with_enemy_or_thorns(self):          # G4, B4 before decision 2026-12-03 (rest rooms)
        r = room("R")
        r.put(5, 10, "S").put(20, 10, "g")
        r.save({})
        self.assertIn("descanso-con-peligro", checks("R"))
        q = room("Q")
        q.put(5, 10, "S")
        q.save({})
        self.assertNotIn("descanso-con-peligro", checks("Q"))

    def test_boss_room_that_gives_needs_an_altar(self):     # roadmap 0k: M3, F6, L8, R9 never gave their power
        r = room("J")
        r.put(15, 12, "B")
        r.save({}, gives=["CARGA"], boss=True)
        self.assertIn("jefe-sin-altar", checks("J"))
        k = room("H")
        k.put(15, 12, "B").put(20, 12, "K")
        k.save({}, gives=["CARGA"], boss=True)
        self.assertNotIn("jefe-sin-altar", checks("H"))
        n = room("Z")
        n.put(15, 12, "B")
        n.save({}, boss=True)                                # N2 gives nothing: no altar needed
        self.assertNotIn("jefe-sin-altar", checks("Z"))

    def test_accept_silences_a_check(self):
        r = room("A")
        r.fill(14, 6, 16, 10, "c")
        r.save({}, accept={"bloqueo-sin-anclar": "a test"})
        kept, accepted = salas_lib.lint([("A", KEYS)])
        self.assertEqual([c for _, c, _ in kept], [])
        self.assertEqual([c for _, c, _ in accepted], ["bloqueo-sin-anclar"])

    # ---- Lagos Turquesa (lagos-turquesa.md, "Modelo del validador")
    def lake(self, rid):
        """Floor at row 11 on both shores, a 14-wide deep pool (rows 11-15) between them."""
        r = Room(rid, rid, 30, 20)
        r.carve(1, 1, 28, 10).door_side("L", 8, 10, "1").door_side("R", 8, 10, "2")
        r.carve(8, 11, 21, 15, "~")
        return r

    def test_deep_water_is_a_wall_without_agua(self):       # LD1: the pool closes the way until the Manantial
        self.lake("W").save({})
        self.assertNotIn("2", salas_lib.analyse("W", KEYS)["1"][0])
        self.assertIn("2", salas_lib.analyse("W", KEYS | {"AGUA"})["1"][0])

    def test_submerged_mushroom_needs_setas_and_agua(self):  # LD5: the ledge 6 rows above the water
        r = self.lake("M")
        r.fill(22, 6, 28, 10).carve(22, 1, 28, 5).door_side("R", 8, 10, "#").door_side("R", 3, 5, "2")
        r.put(18, 15, "m")
        r.save({})
        for keys, reach in ((KEYS | {"AGUA"}, False), (KEYS | {"SETAS"}, False), (KEYS | {"AGUA", "SETAS"}, True)):
            self.assertEqual("2" in salas_lib.analyse("M", keys)["1"][0], reach, keys)

    def test_strong_current_needs_a_calm_column(self):       # LD4: no one-way water passage
        r = self.lake("U")
        r.fill(12, 11, 12, 15, "^")
        r.save({})
        self.assertNotIn("corriente-sin-columna", checks("U"))   # the pool beside it is calm water
        q = Room("V", "V", 20, 20)
        q.carve(1, 1, 18, 10).door_side("L", 8, 10, "1").carve(9, 11, 10, 18, "^")
        q.save({})
        self.assertIn("corriente-sin-columna", [c for c, _ in lint_static("V")])


    # ---- TREPAR (wall jump) and LANZAR (thrown stone), mundo C
    def test_trepar_climbs_a_single_wall(self):              # K6 Torre del viento: a shaft with nothing but walls
        r = Room("TW", "TW", 12, 30)
        r.carve(1, 1, 10, 27).door_side("B", 3, 4, "1").door_side("T", 3, 4, "2")
        r.fill(1, 26, 10, 27).carve(3, 26, 4, 28)            # a floor with the bottom door in it
        r.save({})
        self.assertNotIn("2", salas_lib.analyse("TW", KEYS)["1"][0])
        self.assertIn("2", salas_lib.analyse("TW", KEYS | {"TREPAR"})["1"][0])

    def test_lanzar_opens_a_high_node(self):                 # B6: the node plugging a niche in the ceiling
        r = room("HN")
        r.fill(1, 1, 28, 7).carve(14, 6, 15, 7, "n").carve(10, 3, 17, 5).put(11, 5, "K")   # low ceiling, node, niche
        r.put(14, 10, "m")                                   # a mushroom under the node launches into the niche
        r.save({})
        self.assertNotIn("K", salas_lib.analyse("HN", KEYS | {"SETAS"})["1"][1])
        self.assertIn("K", salas_lib.analyse("HN", KEYS | {"SETAS", "LANZAR"})["1"][1])


class VineModelTest(unittest.TestCase):
    """The validator plays vines like the game (recorrido en juego 2026-12-04, S7): the climb centres the body on the
    vine, a jump off a vine is the 85 % one of GiantMotor.StepClimb, and a ceiling door needs the feet in its row."""

    def setUp(self):
        salas_lib.ROOMS.clear()
        salas_lib.ACCEPT.clear()

    def test_vine_jump_comes_from_the_game_numbers(self):
        # giant-motor.json jumpHeight 2.3 m, the vine factor 0.85 in GiantMotor.cs: 1.66 m, 1 row mid-vine, 2 from
        # the top (the feet climb to its top edge first), 4.5 m across + the 2-cell body's spare 0.7 m: 5 cells
        rise, reach, wall, head = salas_lib._vine_jump()
        self.assertAlmostEqual(rise, 2.3 * 0.85 * 0.85, places=3)
        self.assertEqual((int(rise), int(rise + 1.0), reach), (1, 2, 5))
        self.assertAlmostEqual(head, 0.7, places=3)

    def _door_over_vine(self, vine_cols):
        r = room("T", h=14)
        r.door_side("T", 6, 9, "3")
        r.fill(vine_cols[0], 1, vine_cols[1], 10, "v")
        r.save({})
        return salas_lib.analyse("T", KEYS)["1"][0]

    def test_vine_beside_a_ceiling_door_does_not_reach_it(self):   # S7 before the fix: roots at cols 10-11
        self.assertNotIn("3", self._door_over_vine((10, 11)))

    def test_vine_under_a_ceiling_door_reaches_it(self):           # S7 after the fix: roots at cols 8-9
        self.assertIn("3", self._door_over_vine((8, 9)))

    def test_standing_under_a_high_ceiling_door_is_not_leaving(self):
        r = room("H", h=14)
        r.door_side("T", 6, 9, "3").fill(1, 6, 9, 6)        # a ledge 5 rows under the door: a jump stops short
        r.fill(10, 6, 12, 10, "v")
        r.save({})
        self.assertNotIn("3", salas_lib.analyse("H", KEYS)["1"][0])

    def test_thin_vine_under_a_door_edge_does_not_climb_through(self):   # B6: a 1-wide vine at the door's edge
        r = room("B", h=14)
        r.door_side("T", 6, 9, "3")
        r.fill(9, 1, 9, 10, "v")                              # centred, the 1.3 m body overlaps col 10 (rock above)
        r.fill(10, 1, 12, 1)
        r.save({})
        self.assertNotIn("3", salas_lib.analyse("B", KEYS)["1"][0])

    def _pillar_from_vine(self, x0):
        r = room("P", h=14)
        r.fill(3, 4, 4, 10, "v")                               # vine cols 3-4, top at row 4: the body hangs at x=3
        r.fill(x0, 6, x0 + 4, 10)                              # a pillar, top at row 6 (stand at y=5)
        r.save({})
        seen = {}
        salas_lib.analyse("P", KEYS, seen_out=seen)
        return any(y == 5 and x0 - 1 <= x <= x0 + 4 for x, y in seen["1"])

    def test_vine_jump_reaches_five_cells(self):
        self.assertTrue(self._pillar_from_vine(9))

    def test_vine_jump_does_not_reach_six_cells(self):
        self.assertFalse(self._pillar_from_vine(10))

    def _ledge_from_vine_top(self, top):
        r = room("R", h=14)
        r.fill(3, 6, 4, 10, "v")                               # vine top at row 6: the body hangs at (3, 6)
        r.fill(7, top, 10, 10)                                 # a pillar 3 cells away, its top at row `top`
        r.save({})
        seen = {}
        salas_lib.analyse("R", KEYS, seen_out=seen)
        return any(y == top - 1 for x, y in seen["1"] if 6 <= x <= 10)

    def test_vine_top_jump_rises_two_rows(self):             # 1.66 m from the vine's top edge: 2 rows up
        self.assertTrue(self._ledge_from_vine_top(5))

    def test_vine_top_jump_does_not_rise_three_rows(self):   # a floor jump would not either (2.3 m)
        self.assertFalse(self._ledge_from_vine_top(4))

if __name__ == "__main__":
    unittest.main(verbosity=1)
