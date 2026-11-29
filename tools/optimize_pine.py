"""Run with Blender --background --factory-startup --python-exit-code 1 --python tools/optimize_pine.py."""
from pathlib import Path
import bpy

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "public/assets/models/trees/pine_01_lod0.glb"
OUTPUT = ROOT / "IslandSurvival/Assets/_Game/Models/Vegetation/Pine"
OUTPUT.mkdir(parents=True, exist_ok=True)

def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)

for lod, budget in enumerate((5000, 1500, 300)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(SOURCE))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    total = sum(triangles(o) for o in meshes)
    if not total:
        raise RuntimeError("No mesh triangles in source")
    ratio = min(1.0, budget / total)
    for obj in meshes:
        bpy.context.view_layer.objects.active = obj
        mod = obj.modifiers.new("Mobile LOD", 'DECIMATE')
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for img in bpy.data.images:
        w, h = img.size
        limit = 1024 if lod == 0 else 512
        if max(w, h) > limit:
            scale = limit / max(w, h)
            img.scale(max(1, round(w * scale)), max(1, round(h * scale)))
            img.pack()
    path = OUTPUT / f"pine_mobile_lod{lod}.glb"
    bpy.ops.export_scene.gltf(filepath=str(path), export_format='GLB')
    print(f"{path.name}: {sum(triangles(o) for o in meshes)} triangles, {path.stat().st_size / 1024**2:.2f} MB")
