"""Regression tests for the dependency-free GLB validator."""
from __future__ import annotations

import json
import struct
import tempfile
import unittest
import zlib
from pathlib import Path

from tools.validate_game_models import (
    BIN_CHUNK,
    GLB_MAGIC,
    JSON_CHUNK,
    read_glb,
    triangle_count,
    validate_embedded_image_signatures,
    validate_document_references,
    validate_meta_guids,
)


def make_glb(document: dict, binary: bytes = b"\x00\x00\x01\x00\x02\x00\x00\x00" + b"\x00" * 96) -> bytes:
    """Build a minimal GLB, padding chunks to the alignment required by v2."""
    json_bytes = json.dumps(document, separators=(",", ":")).encode("utf-8")
    json_bytes += b" " * (-len(json_bytes) % 4)
    binary += b"\x00" * (-len(binary) % 4)
    chunks = struct.pack("<II", len(json_bytes), JSON_CHUNK) + json_bytes
    if binary:
        chunks += struct.pack("<II", len(binary), BIN_CHUNK) + binary
    return struct.pack("<III", GLB_MAGIC, 2, 12 + len(chunks)) + chunks


def triangle_document(**primitive_changes: object) -> dict:
    primitive = {
        "attributes": {"POSITION": 1, "NORMAL": 2, "TEXCOORD_0": 3},
        "indices": 0,
        "mode": 4,
    }
    primitive.update(primitive_changes)
    return {
        "asset": {"version": "2.0"},
        "buffers": [{"byteLength": 104}],
        "bufferViews": [
            {"buffer": 0, "byteLength": 6},
            {"buffer": 0, "byteOffset": 8, "byteLength": 36},
            {"buffer": 0, "byteOffset": 44, "byteLength": 36},
            {"buffer": 0, "byteOffset": 80, "byteLength": 24},
        ],
        "accessors": [
            {"bufferView": 0, "count": 3, "componentType": 5123, "type": "SCALAR"},
            {"bufferView": 1, "count": 3, "componentType": 5126, "type": "VEC3"},
            {"bufferView": 2, "count": 3, "componentType": 5126, "type": "VEC3"},
            {"bufferView": 3, "count": 3, "componentType": 5126, "type": "VEC2"},
        ],
        "meshes": [{"primitives": [primitive]}],
    }


def png_chunk(chunk_type: bytes, payload: bytes) -> bytes:
    body = chunk_type + payload
    return struct.pack(">I", len(payload)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)


def valid_png() -> bytes:
    header = struct.pack(">IIBBBBB", 1, 1, 8, 6, 0, 0, 0)
    pixels = zlib.compress(b"\x00\x00\x00\x00\x00")
    return b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", header) + png_chunk(b"IDAT", pixels) + png_chunk(b"IEND", b"")


class GameModelValidationTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp_dir = tempfile.TemporaryDirectory()
        self.path = Path(self.temp_dir.name) / "fixture.glb"

    def tearDown(self) -> None:
        self.temp_dir.cleanup()

    def write(self, data: bytes) -> None:
        self.path.write_bytes(data)

    def test_rejects_node_cycle(self) -> None:
        document = {
            "nodes": [{"children": [1]}, {"children": [0]}],
            "scenes": [{"nodes": [0]}],
            "scene": 0,
        }

        with self.assertRaisesRegex(ValueError, "node graph contains a cycle"):
            validate_document_references(self.path, document)

    def test_rejects_scene_root_with_parent(self) -> None:
        document = {
            "nodes": [{"children": [1]}, {}],
            "scenes": [{"nodes": [0, 1]}],
        }

        with self.assertRaisesRegex(ValueError, "root node 1 also has a parent"):
            validate_document_references(self.path, document)

    def test_rejects_invalid_material_texture_reference(self) -> None:
        document = {
            "materials": [{"pbrMetallicRoughness": {"baseColorTexture": {"index": 0}}}],
        }

        with self.assertRaisesRegex(ValueError, "references an invalid texture"):
            validate_document_references(self.path, document)

    def test_rejects_invalid_texture_image_reference(self) -> None:
        document = {"textures": [{"source": 1}], "images": [{}]}

        with self.assertRaisesRegex(ValueError, "references an invalid image"):
            validate_document_references(self.path, document)

    def test_rejects_non_finite_material_factor(self) -> None:
        document = {"materials": [{"pbrMetallicRoughness": {"metallicFactor": float("nan")}}]}

        with self.assertRaisesRegex(ValueError, "metallicFactor must be a finite number"):
            validate_document_references(self.path, document)

    def test_rejects_out_of_range_material_factor(self) -> None:
        document = {"materials": [{"pbrMetallicRoughness": {"roughnessFactor": 1.1}}]}

        with self.assertRaisesRegex(ValueError, "roughnessFactor is outside its supported range"):
            validate_document_references(self.path, document)

    def test_rejects_invalid_sampler_enum(self) -> None:
        document = {"samplers": [{"magFilter": True}]}

        with self.assertRaisesRegex(ValueError, "sampler 0 has invalid magFilter"):
            validate_document_references(self.path, document)

    def test_rejects_invalid_texture_coordinate_set(self) -> None:
        document = {
            "textures": [{}],
            "materials": [{"pbrMetallicRoughness": {"baseColorTexture": {"index": 0, "texCoord": -1}}}],
        }

        with self.assertRaisesRegex(ValueError, "has invalid texCoord"):
            validate_document_references(self.path, document)

    def test_rejects_unsupported_embedded_image_mime_type(self) -> None:
        document = {"images": [{"mimeType": "image/webp"}]}

        with self.assertRaisesRegex(ValueError, "unsupported or missing MIME type"):
            validate_document_references(self.path, document)

    def test_accepts_embedded_png_signature(self) -> None:
        document = {
            "images": [{"mimeType": "image/png", "bufferView": 0}],
            "bufferViews": [{"byteLength": len(valid_png())}],
        }

        validate_embedded_image_signatures(self.path, document, valid_png())

    def test_rejects_png_chunk_crc_mismatch(self) -> None:
        payload = bytearray(valid_png())
        payload[29] ^= 0x01
        document = {"images": [{"mimeType": "image/png", "bufferView": 0}],
                    "bufferViews": [{"byteLength": len(payload)}]}

        with self.assertRaisesRegex(ValueError, "IHDR has an invalid CRC"):
            validate_embedded_image_signatures(self.path, document, bytes(payload))

    def test_rejects_truncated_png_chunk(self) -> None:
        payload = valid_png()[:-5]
        document = {"images": [{"mimeType": "image/png", "bufferView": 0}],
                    "bufferViews": [{"byteLength": len(payload)}]}

        with self.assertRaisesRegex(ValueError, "chunk .* exceeds image data|truncated chunk"):
            validate_embedded_image_signatures(self.path, document, payload)

    def test_rejects_png_with_zero_dimension(self) -> None:
        header = struct.pack(">IIBBBBB", 0, 1, 8, 6, 0, 0, 0)
        payload = b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", header) + png_chunk(b"IDAT", zlib.compress(b"\x00")) + png_chunk(b"IEND", b"")
        document = {"images": [{"mimeType": "image/png", "bufferView": 0}],
                    "bufferViews": [{"byteLength": len(payload)}]}

        with self.assertRaisesRegex(ValueError, "invalid dimensions"):
            validate_embedded_image_signatures(self.path, document, payload)

    def test_accepts_embedded_jpeg_signature(self) -> None:
        document = {
            "images": [{"mimeType": "image/jpeg", "bufferView": 0}],
            "bufferViews": [{"byteLength": 4}],
        }

        validate_embedded_image_signatures(self.path, document, b"\xff\xd8\xff\xe0")

    def test_rejects_mime_that_does_not_match_embedded_image(self) -> None:
        document = {
            "images": [{"mimeType": "image/png", "bufferView": 0}],
            "bufferViews": [{"byteLength": 8}],
        }

        with self.assertRaisesRegex(ValueError, "bytes do not match image/png"):
            validate_embedded_image_signatures(self.path, document, b"not-a-png")

    def test_rejects_image_view_outside_embedded_binary(self) -> None:
        document = {
            "images": [{"mimeType": "image/jpeg", "bufferView": 0}],
            "bufferViews": [{"byteOffset": 4, "byteLength": 4}],
        }

        with self.assertRaisesRegex(ValueError, "exceeds embedded binary data"):
            validate_embedded_image_signatures(self.path, document, b"\xff\xd8\xff")

    def test_reads_embedded_triangle_mesh(self) -> None:
        self.write(make_glb(triangle_document()))

        document, binary = read_glb(self.path)

        self.assertEqual(triangle_count(self.path, document, binary), 1)

    def test_rejects_wrong_magic(self) -> None:
        valid = make_glb(triangle_document())
        self.write(struct.pack("<I", 0) + valid[4:])

        with self.assertRaisesRegex(ValueError, "invalid GLB magic"):
            read_glb(self.path)

    def test_rejects_external_buffer(self) -> None:
        document = triangle_document()
        document["buffers"][0]["uri"] = "mesh.bin"
        self.write(make_glb(document))

        with self.assertRaisesRegex(ValueError, "buffer 0 is external"):
            read_glb(self.path)

    def test_rejects_non_object_json_root(self) -> None:
        self.write(make_glb([]))  # type: ignore[arg-type]

        with self.assertRaisesRegex(ValueError, "JSON chunk root must be an object"):
            read_glb(self.path)

    def test_rejects_non_object_buffer_entries(self) -> None:
        document = triangle_document()
        document["buffers"] = [None]
        self.write(make_glb(document))

        with self.assertRaisesRegex(ValueError, "buffers must be an array of objects"):
            read_glb(self.path)

    def test_rejects_duplicate_binary_chunks(self) -> None:
        valid = make_glb(triangle_document())
        duplicate_chunk = valid[-112:]
        self.write(valid + duplicate_chunk)
        data = bytearray(self.path.read_bytes())
        struct.pack_into("<I", data, 8, len(data))
        self.path.write_bytes(data)

        with self.assertRaisesRegex(ValueError, "more than one BIN chunk"):
            read_glb(self.path)

    def test_rejects_unaligned_chunk_length(self) -> None:
        json_bytes = b"{} "
        chunk = struct.pack("<II", len(json_bytes), JSON_CHUNK) + json_bytes
        self.write(struct.pack("<III", GLB_MAGIC, 2, 12 + len(chunk)) + chunk)

        with self.assertRaisesRegex(ValueError, "chunk length is not aligned"):
            read_glb(self.path)

    def test_rejects_out_of_range_vertex_index(self) -> None:
        self.write(make_glb(triangle_document(), b"\x00\x00\x01\x00\x03\x00\x00\x00" + b"\x00" * 96))
        document, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "out-of-range vertex index"):
            triangle_count(self.path, document, binary)

    def test_rejects_non_triangle_primitive(self) -> None:
        self.write(make_glb(triangle_document(mode=1)))
        document, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "not TRIANGLES mode"):
            triangle_count(self.path, document, binary)

    def test_rejects_buffer_view_outside_declared_buffer(self) -> None:
        document = triangle_document()
        document["bufferViews"][0]["byteOffset"] = 100
        self.write(make_glb(document))

        with self.assertRaisesRegex(ValueError, "bufferView 0 exceeds its buffer"):
            read_glb(self.path)

    def test_rejects_accessor_outside_its_buffer_view(self) -> None:
        document = triangle_document()
        document["accessors"][1]["count"] = 4
        self.write(make_glb(document))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "accessor 1 exceeds bufferView 1"):
            triangle_count(self.path, parsed, binary)

    def test_rejects_misaligned_accessor(self) -> None:
        document = triangle_document()
        document["accessors"][1]["byteOffset"] = 2
        self.write(make_glb(document))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "not aligned to its component size"):
            triangle_count(self.path, parsed, binary)

    def test_rejects_invalid_attribute_accessor(self) -> None:
        document = triangle_document()
        document["meshes"][0]["primitives"][0]["attributes"]["NORMAL"] = 8
        self.write(make_glb(document))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "attribute NORMAL references a missing accessor"):
            triangle_count(self.path, parsed, binary)

    def test_rejects_missing_mobile_mesh_attribute(self) -> None:
        document = triangle_document()
        del document["meshes"][0]["primitives"][0]["attributes"]["NORMAL"]
        self.write(make_glb(document))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "is missing NORMAL"):
            triangle_count(self.path, parsed, binary)

    def test_rejects_attribute_count_mismatch(self) -> None:
        document = triangle_document()
        document["accessors"][2]["count"] = 2
        self.write(make_glb(document))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "NORMAL count does not match POSITION"):
            triangle_count(self.path, parsed, binary)

    def test_rejects_non_finite_vertex_attribute(self) -> None:
        binary = bytearray(b"\x00\x00\x01\x00\x02\x00\x00\x00" + b"\x00" * 96)
        struct.pack_into("<f", binary, 8, float("nan"))
        self.write(make_glb(triangle_document(), bytes(binary)))
        parsed, binary = read_glb(self.path)

        with self.assertRaisesRegex(ValueError, "POSITION contains a non-finite value"):
            triangle_count(self.path, parsed, binary)

    def test_validates_unique_meta_guids_case_insensitively(self) -> None:
        first = self.path
        second = Path(self.temp_dir.name) / "other.asset.meta"
        first.write_text("fileFormatVersion: 2\nguid: " + "a" * 32 + "\n", encoding="utf-8")
        second.write_text("fileFormatVersion: 2\nguid: " + "A" * 32 + "\n", encoding="utf-8")

        with self.assertRaisesRegex(ValueError, "GUID duplicates"):
            validate_meta_guids([first, second])

    def test_rejects_malformed_meta_guid(self) -> None:
        self.path.write_text("fileFormatVersion: 2\nguid: not-a-guid\n", encoding="utf-8")

        with self.assertRaisesRegex(ValueError, "32-character hexadecimal GUID"):
            validate_meta_guids([self.path])

    def test_rejects_multiple_meta_guid_fields(self) -> None:
        self.path.write_text("guid: " + "a" * 32 + "\nguid: " + "b" * 32 + "\n", encoding="utf-8")

        with self.assertRaisesRegex(ValueError, "exactly one"):
            validate_meta_guids([self.path])


if __name__ == "__main__":
    unittest.main()
