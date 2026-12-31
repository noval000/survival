"""Mobile input contract. Unity's CheckMobileBuildActionLayout exercises actual Rect values."""
import itertools
from pathlib import Path
import re
import unittest


GAME = Path(__file__).resolve().parents[1] / 'IslandSurvival/Assets/_Game'
SCRIPTS = GAME / 'Scripts'


class MobilePlacementTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controls = (SCRIPTS / 'Player/MobileControls.cs').read_text(encoding='utf-8')
        cls.builder = (SCRIPTS / 'Player/HouseBuilder.cs').read_text(encoding='utf-8')
        cls.inventory = (SCRIPTS / 'Player/PlayerInventory.cs').read_text(encoding='utf-8')
        cls.hud = (SCRIPTS / 'UI/GameplayHud.cs').read_text(encoding='utf-8')

    def test_build_and_station_share_attack_and_rotation_targets(self):
        for source, place, rotate in (
            (self.builder, 'PlaceRect', 'RotateRect'),
            (self.inventory, 'StationRect', 'StationRotateRect'),
        ):
            for prop, action in ((place, 'Attack'), (rotate, 'Rotate')):
                target = source.split('private Rect ' + prop + ' =>', 1)[1].split(';', 1)[0]
                self.assertIn('MobileControls.ToGuiSafeArea(MobileControls.Layout.' + action + ', Screen.height)', target)
                self.assertIn(prop + '.Contains(', source)
            self.assertEqual(source.count('HudArtwork.Placement(' + place + ', ' + rotate + ','), 1)
        self.assertIn('DrawAction(layout.Attack, "attack"', self.controls)
        self.assertNotIn('ConstructionArtwork.Command(PlaceRect', self.builder)

    def test_confirm_rechecks_validity_before_spending(self):
        self.assertIn('CanConfirm => Placing && valid && preview && preview.activeSelf', self.builder)
        self.assertIn('if (confirm && CanConfirm) Place();', self.builder)
        place = self.builder.split('private void Place()', 1)[1].split('private GameObject Model(', 1)[0]
        self.assertLess(place.index('Refresh();'), place.index('!valid || !preview.activeSelf'))
        self.assertLess(place.index('!valid || !preview.activeSelf'), place.index('inventory.SpendWood('))
        self.assertIn('if (lastBuildTouchFrame == Time.frameCount) return true;', self.builder)
        self.assertIn('if (stationTouchFrame == Time.frameCount) return true;', self.inventory)
        self.assertIn('stationValid && stationGhost && Equipped == ghostKind', self.inventory)

    def test_same_contact_cannot_become_an_attack(self):
        start = self.controls.split('if (layout.Attack.Contains(point))', 1)[1]
        self.assertLess(start.index('if (replacingAttack || attackId >= 0) continue;'), start.index('attackId = id;'))
        self.assertIn('if (!StillHeld(attackId) || replacingAttack) attackId = -1;', self.controls)
        late = self.controls.split('private void LateUpdate()', 1)[1].split('private void OnGUI()', 1)[0]
        for marker in ('!GameplayInputBlocked', '!builder.Active', '!inventory.StationPlacementActive'):
            self.assertLess(late.index(marker), late.index('gatherer.Gather();'))
        self.assertIn('PickupRect.Contains(point)', self.inventory)

    def test_thumb_targets_clear_belt_across_safe_areas(self):
        # Read the anchor offsets and safe areas from the actual C# definitions.
        anchors = re.findall(r'(\w+) = Around\(new Vector2\(edge \+ inward \* (\.\d+)f, '
                             r'safe.yMin \+ unit \* (\.\d+)f\), (\w+)Size \* \.5f\)', self.controls)
        self.assertEqual({name for name, *_ in anchors}, {'Jump', 'Sprint', 'Attack', 'Rotate'})
        devices = self.hud.split('private static Rect[] ControlSafeAreas() => new[]', 1)[1].split('};', 1)[0]
        areas = [tuple(map(float, s.replace('f', '').split(','))) for s in re.findall(r'new Rect\(([^)]+)\)', devices)]
        self.assertGreaterEqual(len(areas), 23)
        factors = {name: float(f) for name, f in re.findall(
            r'float (\w+)Size = Mathf.Max\(\w+, unit \* (\.\d+)f \* Scale\);', self.controls)}
        self.assertEqual(set(factors), {"attack", "jump", "utility"})
        slot = float(re.search(r'cell = Mathf.Min\(Unit \* (\.\d+)f', self.hud)[1])
        for (x, y, w, h), scale, mirror in itertools.product(areas, (.75, 1, 1.4), (False, True)):
            unit = min(h, w * .75)
            size = {'attack': max(min(52, .166 * unit), factors['attack'] * scale * unit),
                    'utility': max(min(44, .138 * unit), factors['utility'] * scale * unit),
                    'jump': max(min(52, .166 * unit), factors['jump'] * scale * unit)}
            # Use the entire maximum belt region, including label and queue.
            belt = min(unit * (slot * 6 + .012 * 5), w - 2 * unit * .416)
            rects = [(x + (w - belt) / 2, y, x + (w + belt) / 2, y + unit * (slot + .135))]
            # The right-hand piece picker ends at .617 of GUI height and must
            # never cover a tap, even with left-handed controls or maximum scale.
            rects.append((x + w * .789, y + h * .383, x + w * .99, y + h * .797))
            joystick = x + w - unit * .23 if mirror else x + unit * .23
            rects.append((joystick - unit * .175, y + unit * .025, joystick + unit * .175, y + unit * .375))
            self.assertLessEqual(rects[-1][3], rects[1][1])
            for name, dx, dy, key in anchors:
                cx = x + (float(dx) * unit if mirror else w - float(dx) * unit)
                cy = y + float(dy) * unit
                r = size[key] / 2
                self.assertTrue(x + r <= cx <= x + w - r and y + r <= cy <= y + h - r)
                for left, bottom, right, top in rects:
                    self.assertTrue(cx + r <= left or cx - r >= right or cy + r <= bottom or cy - r >= top,
                                    (name, w, h, mirror, scale))
                rects.append((cx - r, cy - r, cx + r, cy + r))

    def test_glyphs_and_editor_preview(self):
        art = (SCRIPTS / 'UI/IslandArt.cs').read_text(encoding='utf-8')
        for action in ('hit', 'place', 'turn', 'jump', 'run'):
            strokes = art.split('case "thumb_' + action + '":', 1)[1].split('break;', 1)[0]
            paths = re.findall(r'Stroke\((.*?)\);', strokes)
            self.assertTrue(paths)
            for path in paths:
                width, *points = map(float, path.replace('f', '').split(','))
                self.assertGreater(width, 0)
                self.assertEqual(len(points) % 2, 0)
                self.assertTrue(all(0 <= p <= 24 for p in points))
        preview = (GAME / 'Editor/GameplayHudPreview.cs').read_text(encoding='utf-8')
        self.assertIn('HudArtwork.Placement(GuiRect(controls.Attack), GuiRect(controls.Rotate), !obstructed)', preview)
        self.assertIn('EditorPrefs.GetBool(TouchKey, true)', preview)
