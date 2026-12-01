"""Run with Blender --background --factory-startup --python-exit-code 1 --python tools/optimize_meshy.py."""
from pathlib import Path
import bpy
import tempfile
import sys

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path.home() / "Projects/survival-assets/originals"
DEST = ROOT / "IslandSurvival/Assets/_Game/Models"
JOBS = [
    ("stone_axe", "Tools/stone_axe", 4000, 1024),
    ("stone_pickaxe", "Tools/stone_pickaxe", 4000, 1024),
    ("stone_rock", "Resources/stone_rock_lod0", 3000, 1024),
    ("stone_rock", "Resources/stone_rock_lod1", 800, 512),
    ("stone_rock", "Resources/stone_rock_lod2", 200, 256),
]

STATION_JOBS = [
    ("research_table", "Stations/research_table_lod0", 4000, 1024),
    ("research_table", "Stations/research_table_lod1", 1200, 512),
    ("research_table", "Stations/research_table_lod2", 300, 256),
    ("weapon_forge", "Stations/weapon_forge_lod0", 5000, 1024),
    ("weapon_forge", "Stations/weapon_forge_lod1", 1500, 512),
    ("weapon_forge", "Stations/weapon_forge_lod2", 400, 256),
]
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if args == ["stations"]:
    JOBS = STATION_JOBS
elif args:
    raise ValueError("Expected no arguments or -- stations")

def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)

def run(source, output, budget, resolution):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"No meshes in {source}")
    before = sum(triangles(o) for o in meshes)
    for obj in meshes:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        count = triangles(obj)
        if before > budget and count > 4:
            mod = obj.modifiers.new("Mobile decimation", "DECIMATE")
            mod.ratio = max(0.001, budget / before)
            bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.select_set(False)
    # Imported GLB images may be packed or generated. Replace their encoded
    # payload explicitly, rather than relying on scale() followed by pack().
    for index, img in enumerate(list(bpy.data.images)):
        w, h = img.size
        if not w or not h:
            continue
        factor = min(1.0, resolution / max(w, h))
        nw, nh = max(1, round(w * factor)), max(1, round(h * factor))
        if (nw, nh) != (w, h):
            img.scale(nw, nh)
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / f"texture_{index}.png"
            img.file_format = "PNG"
            img.filepath_raw = str(path)
            img.save()
            replacement = bpy.data.images.load(str(path), check_existing=False)
            replacement.colorspace_settings.name = img.colorspace_settings.name
            replacement.alpha_mode = img.alpha_mode
            replacement.pack()
            img.user_remap(replacement)
            bpy.data.images.remove(img)
        print(f"TEXTURE {index}: {w}x{h} -> {nw}x{nh}", flush=True)
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(output), export_format="GLB",
                              use_selection=True, export_animations=False, export_image_format="AUTO")
    after = sum(triangles(o) for o in meshes)
    print(f"RESULT {output.name}: {before} -> {after} triangles; {output.stat().st_size / 1048576:.2f} MiB", flush=True)

for name, _, _, _ in JOBS:
    if not (SOURCE / (name + ".glb")).is_file():
        raise FileNotFoundError(SOURCE / (name + ".glb"))
for name, target, budget, resolution in JOBS:
    run(SOURCE / (name + ".glb"), DEST / (target + ".glb"), budget, resolution)
print("All Meshy models exported.", flush=True)
