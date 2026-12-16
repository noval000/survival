"""Validate checked-in Unity GLB assets without Unity or third-party packages.

Run from any directory with: python3 tools/validate_game_models.py
"""
from __future__ import annotations

import json
import math
import struct
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
MODEL_ROOT = ROOT / "IslandSurvival/Assets/_Game/Models"
GLB_MAGIC = 0x46546C67
JSON_CHUNK = 0x4E4F534A
BIN_CHUNK = 0x004E4942
COMPONENT_SIZES = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}
TYPE_COMPONENTS = {
    "SCALAR": 1,
    "VEC2": 2,
    "VEC3": 3,
    "VEC4": 4,
    "MAT2": 4,
    "MAT3": 9,
    "MAT4": 16,
}

# These mirror the authored mobile LOD budgets in the asset generation scripts.
EXPECTED = {
    "Resources/stone_rock_lod0.glb": 3000,
    "Resources/stone_rock_lod1.glb": 800,
    "Resources/stone_rock_lod2.glb": 200,
    "Stations/research_table_lod0.glb": 4000,
    "Stations/research_table_lod1.glb": 1200,
    "Stations/research_table_lod2.glb": 300,
    "Stations/weapon_forge_lod0.glb": 5000,
    "Stations/weapon_forge_lod1.glb": 1500,
    "Stations/weapon_forge_lod2.glb": 400,
    "Vegetation/Pine/pine_mobile_lod0.glb": 5000,
    "Vegetation/Pine/pine_mobile_lod1.glb": 1500,
    "Vegetation/Pine/pine_mobile_lod2.glb": 300,
    "Tools/stone_axe.glb": 4000,
    "Tools/stone_pickaxe.glb": 4000,
}

# Groups whose filenames encode the actual runtime LOD order. Tools are single
# meshes, while resources, station assets and pine models must get cheaper at
# each successive level.
LOD_GROUPS = {
    "stone rock": ["Resources/stone_rock_lod0.glb", "Resources/stone_rock_lod1.glb", "Resources/stone_rock_lod2.glb"],
    "research table": ["Stations/research_table_lod0.glb", "Stations/research_table_lod1.glb", "Stations/research_table_lod2.glb"],
    "weapon forge": ["Stations/weapon_forge_lod0.glb", "Stations/weapon_forge_lod1.glb", "Stations/weapon_forge_lod2.glb"],
    "pine": ["Vegetation/Pine/pine_mobile_lod0.glb", "Vegetation/Pine/pine_mobile_lod1.glb", "Vegetation/Pine/pine_mobile_lod2.glb"],
}

REQUIRED_META = [
    *(f"Assets/_Game/Models/{relative}" for relative in EXPECTED),
    "Assets/_Game/Resources/IslandGrass.shader",
    "Assets/_Game/Resources/IslandOcean.shader",
    "Assets/_Game/Resources/IslandSky.shader",
]


def fail(path: Path, message: str) -> None:
    try:
        label = path.relative_to(ROOT)
    except ValueError:
        label = path
    raise ValueError(f"{label}: {message}")


def read_glb(path: Path) -> tuple[dict, bytes]:
    data = path.read_bytes()
    if len(data) < 20:
        fail(path, "file is shorter than a GLB header and JSON chunk")
    magic, version, declared_length = struct.unpack_from("<III", data)
    if magic != GLB_MAGIC or version != 2 or declared_length != len(data):
        fail(path, "invalid GLB magic, version, or declared file length")

    offset = 12
    json_chunk = None
    binary_chunks: list[bytes] = []
    while offset < len(data):
        if offset + 8 > len(data):
            fail(path, "truncated chunk header")
        length, chunk_type = struct.unpack_from("<II", data, offset)
        offset += 8
        if length % 4:
            fail(path, "chunk length is not aligned to four bytes")
        end = offset + length
        if end > len(data):
            fail(path, "chunk extends beyond file")
        payload = data[offset:end]
        if chunk_type == JSON_CHUNK:
            if json_chunk is not None or offset != 20:
                fail(path, "JSON chunk must be the first and only JSON chunk")
            json_chunk = payload
        elif chunk_type == BIN_CHUNK:
            binary_chunks.append(payload)
            if len(binary_chunks) > 1:
                fail(path, "GLB must not contain more than one BIN chunk")
        offset = end
    if offset != len(data) or json_chunk is None:
        fail(path, "missing JSON chunk or invalid chunk alignment")
    try:
        document = json.loads(json_chunk.decode("utf-8").rstrip(" \t\r\n\0"))
    except (UnicodeDecodeError, json.JSONDecodeError) as error:
        fail(path, f"invalid JSON chunk ({error})")
    if not isinstance(document, dict):
        fail(path, "JSON chunk root must be an object")
    asset = document.get("asset")
    if not isinstance(asset, dict) or asset.get("version") != "2.0":
        fail(path, "glTF asset version is not 2.0")
    buffers = document.get("buffers", [])
    if not isinstance(buffers, list) or any(not isinstance(buffer, dict) for buffer in buffers):
        fail(path, "buffers must be an array of objects")
    if len(buffers) != len(binary_chunks):
        fail(path, "embedded buffer count does not match BIN chunks")
    for index, (buffer, chunk) in enumerate(zip(buffers, binary_chunks)):
        if "uri" in buffer:
            fail(path, f"buffer {index} is external; game assets must be self-contained GLB")
        byte_length = buffer.get("byteLength")
        if (not isinstance(byte_length, int) or isinstance(byte_length, bool) or byte_length < 0 or
            byte_length > len(chunk) or len(chunk) - byte_length > 3):
            fail(path, f"buffer {index} byteLength does not fit its BIN chunk")
    buffer_views = document.get("bufferViews", [])
    if not isinstance(buffer_views, list) or any(not isinstance(view, dict) for view in buffer_views):
        fail(path, "bufferViews must be an array of objects")
    for index, view in enumerate(buffer_views):
        buffer_index = view.get("buffer", 0)
        if not isinstance(buffer_index, int) or isinstance(buffer_index, bool) or buffer_index < 0 or buffer_index >= len(buffers):
            fail(path, f"bufferView {index} references a missing buffer")
        start, length = view.get("byteOffset", 0), view.get("byteLength")
        if not isinstance(start, int) or not isinstance(length, int) or start < 0 or length < 0 or start + length > buffers[buffer_index]["byteLength"]:
            fail(path, f"bufferView {index} exceeds its buffer")
    images = document.get("images", [])
    if not isinstance(images, list) or any(not isinstance(image, dict) for image in images):
        fail(path, "images must be an array of objects")
    for index, image in enumerate(images):
        view_index = image.get("bufferView")
        if (not isinstance(view_index, int) or isinstance(view_index, bool) or
            view_index < 0 or view_index >= len(buffer_views)):
            fail(path, f"image {index} is not embedded through a valid bufferView")
    return document, binary_chunks[0] if binary_chunks else b""


def validate_document_references(path: Path, document: dict) -> None:
    """Validate the scene, mesh, material and texture graph used by game GLBs."""
    def array(name: str) -> list:
        value = document.get(name, [])
        if not isinstance(value, list):
            fail(path, f"{name} must be an array")
        if any(not isinstance(item, dict) for item in value):
            fail(path, f"{name} entries must be objects")
        return value

    def reference(owner: str, index: object, target: list, label: str) -> int:
        if not isinstance(index, int) or isinstance(index, bool) or not 0 <= index < len(target):
            fail(path, f"{owner} references an invalid {label}")
        return index

    scenes = array("scenes")
    nodes = array("nodes")
    meshes = array("meshes")
    materials = array("materials")
    textures = array("textures")
    images = array("images")
    samplers = array("samplers")

    default_scene = document.get("scene")
    if default_scene is not None:
        reference("default scene", default_scene, scenes, "scene")

    parents: dict[int, int] = {}
    edges: list[list[int]] = [[] for _ in nodes]
    for node_index, node in enumerate(nodes):
        if "mesh" in node:
            reference(f"node {node_index}", node["mesh"], meshes, "mesh")
        children = node.get("children", [])
        if not isinstance(children, list):
            fail(path, f"node {node_index} children must be an array")
        seen_children: set[int] = set()
        for child in children:
            child_index = reference(f"node {node_index}", child, nodes, "child node")
            if child_index in seen_children:
                fail(path, f"node {node_index} contains duplicate children")
            seen_children.add(child_index)
            if child_index in parents:
                fail(path, f"node {child_index} has multiple parents")
            parents[child_index] = node_index
            edges[node_index].append(child_index)

    visit_state = [0] * len(nodes)
    for start in range(len(nodes)):
        if visit_state[start] == 2:
            continue
        stack = [(start, False)]
        while stack:
            node_index, exiting = stack.pop()
            if exiting:
                visit_state[node_index] = 2
                continue
            if visit_state[node_index] == 1:
                fail(path, f"node graph contains a cycle at node {node_index}")
            if visit_state[node_index] == 2:
                continue
            visit_state[node_index] = 1
            stack.append((node_index, True))
            stack.extend((child_index, False) for child_index in edges[node_index])

    for scene_index, scene in enumerate(scenes):
        roots = scene.get("nodes", [])
        if not isinstance(roots, list):
            fail(path, f"scene {scene_index} nodes must be an array")
        seen_roots: set[int] = set()
        for root in roots:
            root_index = reference(f"scene {scene_index}", root, nodes, "root node")
            if root_index in seen_roots:
                fail(path, f"scene {scene_index} contains duplicate root nodes")
            seen_roots.add(root_index)
            if root_index in parents:
                fail(path, f"scene {scene_index} root node {root_index} also has a parent")

    for mesh_index, mesh in enumerate(meshes):
        primitives = mesh.get("primitives", [])
        if not isinstance(primitives, list) or not primitives:
            fail(path, f"mesh {mesh_index} must contain at least one primitive")
        for primitive_index, primitive in enumerate(primitives):
            if not isinstance(primitive, dict):
                fail(path, f"mesh {mesh_index} primitive {primitive_index} must be an object")
            if "material" in primitive:
                reference(f"mesh {mesh_index} primitive {primitive_index}", primitive["material"], materials, "material")

    for texture_index, texture in enumerate(textures):
        if "source" in texture:
            reference(f"texture {texture_index}", texture["source"], images, "image")
        if "sampler" in texture:
            reference(f"texture {texture_index}", texture["sampler"], samplers, "sampler")

    texture_fields = ("baseColorTexture", "metallicRoughnessTexture")
    for material_index, material in enumerate(materials):
        pbr = material.get("pbrMetallicRoughness", {})
        if not isinstance(pbr, dict):
            fail(path, f"material {material_index} pbrMetallicRoughness must be an object")
        for field in texture_fields:
            info = pbr.get(field)
            if info is not None:
                if not isinstance(info, dict):
                    fail(path, f"material {material_index} {field} must be an object")
                reference(f"material {material_index} {field}", info.get("index"), textures, "texture")
        for field in ("normalTexture", "occlusionTexture", "emissiveTexture"):
            info = material.get(field)
            if info is not None:
                if not isinstance(info, dict):
                    fail(path, f"material {material_index} {field} must be an object")
                reference(f"material {material_index} {field}", info.get("index"), textures, "texture")


def triangle_count(path: Path, document: dict, binary: bytes) -> int:
    accessors = document.get("accessors", [])
    views = document.get("bufferViews", [])

    def accessor_layout(accessor_index: int, label: str) -> tuple[dict, dict, int, int, int]:
        if not isinstance(accessor_index, int) or isinstance(accessor_index, bool) or not 0 <= accessor_index < len(accessors):
            fail(path, f"{label} references a missing accessor")
        accessor = accessors[accessor_index]
        if not isinstance(accessor, dict):
            fail(path, f"accessor {accessor_index} is not an object")
        component_size = COMPONENT_SIZES.get(accessor.get("componentType"))
        component_count = TYPE_COMPONENTS.get(accessor.get("type"))
        count = accessor.get("count")
        if component_size is None or component_count is None:
            fail(path, f"accessor {accessor_index} has an invalid componentType or type")
        if not isinstance(count, int) or isinstance(count, bool) or count <= 0:
            fail(path, f"accessor {accessor_index} has an invalid count")
        view_index = accessor.get("bufferView")
        if not isinstance(view_index, int) or isinstance(view_index, bool) or not 0 <= view_index < len(views):
            fail(path, f"accessor {accessor_index} has no valid bufferView")
        view = views[view_index]
        if not isinstance(view, dict):
            fail(path, f"bufferView {view_index} is not an object")
        byte_offset = accessor.get("byteOffset", 0)
        view_offset = view.get("byteOffset", 0)
        view_length = view.get("byteLength")
        if (not isinstance(byte_offset, int) or isinstance(byte_offset, bool) or byte_offset < 0 or
            not isinstance(view_offset, int) or isinstance(view_offset, bool) or view_offset < 0 or
            not isinstance(view_length, int) or isinstance(view_length, bool) or view_length < 0):
            fail(path, f"accessor {accessor_index} has invalid byte offsets or bufferView length")
        element_size = component_size * component_count
        stride = view.get("byteStride", element_size)
        if (not isinstance(stride, int) or isinstance(stride, bool) or stride < element_size or
            stride > 252 or stride % 4 != 0 and "byteStride" in view):
            fail(path, f"bufferView {view_index} has an invalid byteStride")
        if byte_offset % component_size or (view_offset + byte_offset) % component_size:
            fail(path, f"accessor {accessor_index} is not aligned to its component size")
        required = byte_offset + (count - 1) * stride + element_size
        if required > view_length:
            fail(path, f"accessor {accessor_index} exceeds bufferView {view_index}")
        if view.get("buffer", 0) != 0:
            fail(path, f"accessor {accessor_index} does not use the embedded GLB buffer")
        if view_offset + required > len(binary):
            fail(path, f"accessor {accessor_index} exceeds embedded binary data")
        return accessor, view, view_offset + byte_offset, count, stride

    total = 0
    for mesh_index, mesh in enumerate(document.get("meshes", [])):
        for primitive_index, primitive in enumerate(mesh.get("primitives", [])):
            mode = primitive.get("mode", 4)
            if mode != 4:
                fail(path, f"mesh {mesh_index} primitive {primitive_index} is not TRIANGLES mode")
            attributes = primitive.get("attributes", {})
            if not isinstance(attributes, dict):
                fail(path, f"mesh {mesh_index} primitive {primitive_index} has invalid attributes")
            required_attributes = {
                "POSITION": (5126, "VEC3"),
                "NORMAL": (5126, "VEC3"),
                "TEXCOORD_0": (5126, "VEC2"),
            }
            position_index = attributes.get("POSITION")
            if position_index is None:
                fail(path, f"mesh {mesh_index} primitive {primitive_index} has no POSITION attribute")
            _, _, _, vertex_count, _ = accessor_layout(
                position_index, f"mesh {mesh_index} attribute POSITION"
            )
            for semantic, (component_type, accessor_type) in required_attributes.items():
                attribute_index = attributes.get(semantic)
                if attribute_index is None:
                    fail(path, f"mesh {mesh_index} primitive {primitive_index} is missing {semantic}")
                accessor, _, start, count, stride = accessor_layout(
                    attribute_index, f"mesh {mesh_index} attribute {semantic}"
                )
                if accessor.get("componentType") != component_type or accessor.get("type") != accessor_type:
                    fail(path, f"mesh {mesh_index} {semantic} must use FLOAT {accessor_type}")
                if count != vertex_count:
                    fail(path, f"mesh {mesh_index} {semantic} count does not match POSITION")
                component_count = TYPE_COMPONENTS[accessor_type]
                component_format = "<" + "f" * component_count
                for element in range(count):
                    values = struct.unpack_from(component_format, binary, start + element * stride)
                    if not all(math.isfinite(value) for value in values):
                        fail(path, f"mesh {mesh_index} {semantic} contains a non-finite value")
            for semantic, attribute_index in attributes.items():
                if semantic not in required_attributes:
                    accessor_layout(attribute_index, f"mesh {mesh_index} attribute {semantic}")
            accessor_index = primitive.get("indices")
            if accessor_index is None:
                accessor_index = attributes.get("POSITION")
                if accessor_index is None:
                    fail(path, f"mesh {mesh_index} primitive {primitive_index} has no position data")
                _, _, _, count, _ = accessor_layout(accessor_index, f"mesh {mesh_index} POSITION")
            else:
                accessor, view, start, count, stride = accessor_layout(accessor_index, f"mesh {mesh_index} indices")
                component_type = accessor.get("componentType")
                byte_width = {5121: 1, 5123: 2, 5125: 4}.get(component_type)
                if byte_width is None or accessor.get("type") != "SCALAR":
                    fail(path, f"index accessor {accessor_index} must use an unsigned scalar componentType")
                if stride != byte_width:
                    fail(path, f"index accessor {accessor_index} cannot use interleaved byteStride")
                fmt = {5121: "B", 5123: "H", 5125: "I"}[component_type]
                indices = struct.unpack_from("<" + fmt * count, binary, start) if count else ()
                if any(index >= vertex_count for index in indices):
                    fail(path, f"mesh {mesh_index} primitive {primitive_index} has out-of-range vertex index")
            if not isinstance(count, int) or count < 3 or count % 3:
                fail(path, f"mesh {mesh_index} primitive {primitive_index} has invalid triangle index count")
            total += count // 3
    if total == 0:
        fail(path, "contains no triangles")
    return total


def read_meta_guid(path: Path) -> str:
    """Read and validate the single Unity asset GUID declared by a sidecar."""
    lines = path.read_text(encoding="utf-8").splitlines()
    guids = [line[6:].strip().lower() for line in lines if line.startswith("guid: ")]
    if len(guids) != 1 or len(guids[0]) != 32 or any(ch not in "0123456789abcdef" for ch in guids[0]):
        raise ValueError("expected exactly one 32-character hexadecimal GUID")
    return guids[0]


def validate_meta_guids(paths: list[Path]) -> dict[str, str]:
    """Validate GUID syntax and uniqueness across a set of Unity sidecars."""
    seen: dict[str, str] = {}
    for path in sorted(paths, key=lambda item: str(item)):
        guid = read_meta_guid(path)
        if guid in seen:
            raise ValueError(f"GUID duplicates {seen[guid]}")
        seen[guid] = str(path)
    return seen


def main() -> int:
    errors = 0
    blocked = 0
    validated: dict[str, int] = {}
    for relative, budget in EXPECTED.items():
        path = MODEL_ROOT / relative
        try:
            if not path.is_file():
                fail(path, "required model is missing")
            document, binary = read_glb(path)
            validate_document_references(path, document)
            triangles = triangle_count(path, document, binary)
            validated[relative] = triangles
            if triangles > budget:
                fail(path, f"{triangles} triangles exceed mobile budget {budget}")
            print(f"OK {relative}: {triangles}/{budget} triangles, {path.stat().st_size / 1048576:.2f} MiB")
        except (OSError, ValueError, KeyError, TypeError, IndexError, struct.error) as error:
            errors += 1
            print(f"ERROR {error}", file=sys.stderr)
    for label, levels in LOD_GROUPS.items():
        counts = [validated.get(level) for level in levels]
        if all(count is not None for count in counts):
            if not all(counts[index] > counts[index + 1] for index in range(len(counts) - 1)):
                errors += 1
                print(f"ERROR {label}: triangle counts must strictly decrease from LOD0 to LOD2 ({counts})", file=sys.stderr)
            else:
                print(f"OK {label} LOD order: {counts}")

    for asset in REQUIRED_META:
        asset_path = ROOT / "IslandSurvival" / asset
        meta_path = Path(str(asset_path) + ".meta")
        if not meta_path.is_file():
            blocked += 1
            print(f"BLOCKED Unity import metadata missing: {meta_path.relative_to(ROOT)}", file=sys.stderr)
        else:
            print(f"OK Unity metadata present: {meta_path.relative_to(ROOT)}")
    all_meta_paths = list((ROOT / "IslandSurvival/Assets").rglob("*.meta"))
    try:
        validated_meta = validate_meta_guids(all_meta_paths)
        print(f"Validated {len(validated_meta)} Unity .meta GUIDs for format and uniqueness across Assets")
    except (OSError, UnicodeError, ValueError) as error:
        errors += 1
        print(f"ERROR Unity metadata: {error}", file=sys.stderr)
    if errors:
        print(f"Model validation failed: {errors} error(s)", file=sys.stderr)
        return 1
    print(f"Validated {len(EXPECTED)} game GLB assets and LOD ordering; Unity import still requires the editor.")
    if blocked:
        print(f"Unity import acceptance blocked: {blocked} required .meta file(s) are absent; generate them through Unity Editor.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
