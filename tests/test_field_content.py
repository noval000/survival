"""Integrity checks for the same byte streams read by the Unity player."""
import gzip
import io
import re
import struct
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / "IslandSurvival/Assets/_Game"
PLAYER = GAME / "Scripts/Player"


def source(name):
    return (PLAYER / (name + ".cs")).read_text(encoding="utf-8")


class FieldContentTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        packed = GAME / "Resources/FieldModels.bytes"
        cls.meshes = {}
        cls.icons = {}
        stream = io.BytesIO(gzip.decompress(packed.read_bytes()))

        def read(fmt):
            return struct.unpack("<"+fmt, stream.read(struct.calcsize("<"+fmt)))

        magic, count = read("IH")
        if magic != 3901:
            raise ValueError("Unknown format")
        for _ in range(count):
            key = stream.read(read("B")[0]).decode("ascii")
            if key in cls.meshes:
                raise ValueError("Duplicate mesh "+key)
            x, y, z, n, faces = read("fffHH")
            v = list(struct.iter_unpack("<hhh", stream.read(n*6)))
            rgb = stream.read(n*3)
            tri = list(struct.iter_unpack("<HHH", stream.read(faces*6)))
            cls.meshes[key] = (v, rgb, tri)
            if read("?")[0]:
                cls.icons[key] = stream.read(128*128*4)
        if stream.read():
            raise ValueError("Trailing mesh data")

    def test_geometry_and_indices(self):
        self.assertEqual(len(self.meshes), 44)
        triangles = 0
        for key, (vertices, rgb, faces) in self.meshes.items():
            with self.subTest(key=key):
                self.assertGreater(len(vertices), 3)
                for axis in zip(*vertices):
                    self.assertGreater(max(axis), min(axis))
                self.assertEqual(len(rgb), len(vertices)*3)
                self.assertTrue(faces)
                self.assertTrue(all(max(tri) < len(vertices) and len(set(tri)) == 3 for tri in faces))
                triangles += len(faces)
        self.assertLessEqual(triangles, 50000)

    def test_meshes_match_locations_wearables_and_rig(self):
        locations = re.findall(r'new LocationDefinition\(\s*"(\w+)"', source("IslandLocations"))
        wear = re.findall(r'new GearDefinition\("(\w+)"', source("GearCatalog"))
        self.assertEqual((len(locations), len(wear)), (5, 8))
        required = set(locations + wear + ["field_pack", "supply_crate", "scrap_heap", "gloved_hand"])
        for actor in ("traveller", "raider", "survivor"):
            required.add(actor)
            for part in ("arm", "leg", "shin"):
                required.update(actor + "_" + part + side for side in "LR")
        self.assertEqual(set(self.meshes), required | set(self.icons))

    def test_item_ids_match_server_and_icons(self):
        ids = re.search(r'enum ResourceKind\s*\{([^}]+)', source("ResourceNode"))[1]
        ids = [row.strip() for row in ids.split(",")]
        self.assertEqual(ids[22:], ["Scrap", "Webbing", "Ferrule", "Cleaver", "Cudgel", "Harpoon"])
        server = (ROOT / "persistence/world_snapshots.py").read_text()
        self.assertEqual(int(re.search(r'LAST_RESOURCE_KIND = (\d+)', server)[1]), len(ids)-1)
        catalog = re.findall(r'new ItemDefinition\("(\w+)"', source("ItemCatalog"))
        self.assertEqual(len(ids), len(set(catalog)))
        self.assertEqual(set(self.icons), {name.lower() for name in ids[22:]})
        for name, icon in self.icons.items():
            self.assertIn(name, catalog)
            self.assertEqual(len(icon), 128*128*4)
            self.assertGreater(sum(alpha > 128 for alpha in icon[3::4]), 500, name)
            self.assertIn(0, icon[3::4], name)

    def test_ground_fields_have_relief_and_wrap(self):
        data = (GAME / "Resources/CoastGround.bytes").read_bytes()
        n = 256
        self.assertEqual(len(data), 6*n*n)
        for i in range(6):
            layer = data[i*n*n:(i+1)*n*n]
            self.assertGreater(max(layer)-min(layer), 50)
            seam = sum(abs(a-b) for a,b in zip(layer[:n], layer[-n:]))
            interior = sum(abs(a-b) for a,b in zip(layer[:-n], layer[n:]))/(n-1)
            self.assertLess(seam, 2*interior)

    def test_rare_components_have_a_source_and_recipe(self):
        catalog = source("ItemCatalog")
        sites = source("FieldSite")
        for weapon, part, units in [("Cleaver","Scrap",4),("Cudgel","Webbing",2),("Harpoon","Ferrule",3)]:
            self.assertRegex(catalog, rf'new CraftRecipe\(ResourceKind\.{weapon},[^;]+ResourceKind\.{part}, {units}\);')
            self.assertIn(f"new LootEntry(ResourceKind.{part},", sites)
            self.assertIn(f"ResourceKind.{weapon}", source("SandboxNetwork"))
