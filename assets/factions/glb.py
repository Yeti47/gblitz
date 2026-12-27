"""Writes a mesh with its images as a binary glTF file."""
import io
import json
import struct
import numpy as np
from PIL import Image

SLOTS = ["color", "normal", "orm", "glow"]


def png(image):
    data = io.BytesIO()
    Image.fromarray((np.clip(image, 0, 1) * 255 + 0.5).astype(np.uint8)).save(data, "PNG", optimize=True)
    return data.getvalue()


def write(path, name, place, normal, uv, faces, images, tangent=None):
    """The images are colour, normal, ORM, and glow, from 0 to 1. None leaves one out."""
    right = np.tile([1, 0, 0, 1], (len(place), 1)) if tangent is None else tangent
    arrays = [np.ascontiguousarray(x, "<f4") for x in (place, normal, right, uv)]
    pictures = [i for i, image in enumerate(images) if image is not None]
    parts = [x.tobytes() for x in arrays] + [np.ascontiguousarray(faces, "<u4").tobytes()]
    parts += [png(images[i]) for i in pictures]
    views, data = [], bytearray()
    for part in parts:
        views.append({"buffer": 0, "byteOffset": len(data), "byteLength": len(part)})
        data += part + b"\0" * (-len(part) % 4)

    kinds = ["VEC3", "VEC3", "VEC4", "VEC2"]
    accessors = [
        {"bufferView": i, "componentType": 5126, "count": len(place), "type": kind} for i, kind in enumerate(kinds)
    ]
    accessors[0] |= {"min": arrays[0].min(0).tolist(), "max": arrays[0].max(0).tolist()}
    accessors.append({"bufferView": 4, "componentType": 5125, "count": len(faces), "type": "SCALAR"})
    texture = {SLOTS[i]: {"index": k} for k, i in enumerate(pictures)}
    surface = {}
    if "color" in texture:
        surface["baseColorTexture"] = texture["color"]
    if "orm" in texture:
        surface["metallicRoughnessTexture"] = texture["orm"]
    material = {"name": name, "pbrMetallicRoughness": surface}
    if "normal" in texture:
        material["normalTexture"] = texture["normal"]
    if "glow" in texture:
        material |= {"emissiveTexture": texture["glow"], "emissiveFactor": [1, 1, 1]}
    attributes = {"POSITION": 0, "NORMAL": 1, "TANGENT": 2, "TEXCOORD_0": 3}
    header = {
        "asset": {"version": "2.0", "generator": "assets/factions/glb.py"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"name": name, "mesh": 0}],
        "meshes": [{"primitives": [{"attributes": attributes, "indices": 4, "material": 0}]}],
        "materials": [material],
        "textures": [{"source": i} for i in range(len(pictures))],
        "images": [{"bufferView": 5 + i, "mimeType": "image/png"} for i in range(len(pictures))],
        "accessors": accessors,
        "bufferViews": views,
        "buffers": [{"byteLength": len(data)}],
    }
    text = json.dumps(header, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    with open(path, "wb") as file:
        file.write(struct.pack("<4sII", b"glTF", 2, 12 + 8 + len(text) + 8 + len(data)))
        file.write(struct.pack("<I4s", len(text), b"JSON") + text)
        file.write(struct.pack("<I4s", len(data), b"BIN\0") + data)
    print(f"{path.parent.name}/{path.name}: {len(faces) // 3} triangles, {path.stat().st_size / 1e6:.1f} MB")
