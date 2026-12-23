"""Generate original seamless terrain color and normal maps for Island Survival."""
from pathlib import Path
import math
import random
import uuid
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "IslandSurvival/Assets/_Game/Textures/Environment"
SIZE = 256
# Soil/mineral colors, from dark recesses through middle tones to exposed grains.
PALETTES = {
    "Forest": ((49, 53, 35), (86, 91, 52), (125, 122, 76)),
    "Sand": ((131, 113, 81), (179, 157, 118), (218, 198, 155)),
    "Rock": ((68, 70, 67), (118, 119, 111), (166, 162, 146)),
    "DryGrass": ((89, 73, 42), (139, 120, 71), (179, 158, 101)),
    "Marsh": ((37, 44, 35), (70, 82, 50), (103, 113, 66)),
    "Snow": ((147, 161, 168), (210, 220, 222), (245, 246, 240)),
}


def periodic_noise(rng, cells):
    grid = [[rng.random() for _ in range(cells)] for _ in range(cells)]
    result = []
    for y in range(SIZE):
        gy = y * cells / SIZE
        row = int(gy)
        fy = gy - row
        fy = fy * fy * (3 - 2 * fy)
        for x in range(SIZE):
            gx = x * cells / SIZE
            col = int(gx)
            fx = gx - col
            fx = fx * fx * (3 - 2 * fx)
            a = grid[row][col] * (1 - fx) + grid[row][(col + 1) % cells] * fx
            b = grid[(row + 1) % cells][col] * (1 - fx) + grid[(row + 1) % cells][(col + 1) % cells] * fx
            result.append(a * (1 - fy) + b * fy)
    return result


def clamp(value):
    return min(1.0, max(0.0, value))


def color_at(palette, value):
    lower, upper = palette[:2] if value < .5 else palette[1:]
    fraction = value * 2 if value < .5 else (value - .5) * 2
    return tuple(round(a + (b - a) * fraction) for a, b in zip(lower, upper))


def generate(name, palette, seed):
    rng = random.Random(seed)
    broad, clumps, grains, fine = [periodic_noise(rng, n) for n in (5, 15, 48, 128)]
    colors, heights = [], []
    for i, (a, b, c, d) in enumerate(zip(broad, clumps, grains, fine)):
        x, y = i % SIZE, i // SIZE
        grit = rng.random()
        value = .24 * a + .31 * b + .30 * c + .15 * d
        height = .15 * a + .33 * b + .34 * c + .18 * d
        if name == "Rock":
            # Mineral plates broken up by narrow irregular fissures.
            crack = clamp((.085 - abs(b - .50)) * 11)
            value -= .29 * crack
            height -= .35 * crack
        elif name == "Sand":
            ripple = math.sin(2 * math.pi * (8 * x + 3 * y) / SIZE + 2.7 * a)
            value = .52 + .26 * (value - .5) + .065 * ripple + .13 * (grit - .5)
            height = .42 + .12 * ripple + .22 * c + .14 * d
        elif name == "Snow":
            value = .66 + .47 * (value - .5)
            height = .15 * b + .11 * c + .10 * d
        else:
            # Broken light straw/needles against organically clustered soil.
            fibers = clamp((d - .69) * 3.2) * clamp((c - .35) * 2)
            value += .19 * fibers - .14 * clamp((.33 - b) * 3)
            height += .22 * fibers
        colors.append(color_at(palette, clamp(value)))
        heights.append(height)

    normals = []
    for y in range(SIZE):
        for x in range(SIZE):
            dx = (heights[y * SIZE + (x + 1) % SIZE] - heights[y * SIZE + (x - 1) % SIZE]) * 2.2
            dy = (heights[((y + 1) % SIZE) * SIZE + x] - heights[((y - 1) % SIZE) * SIZE + x]) * 2.2
            length = math.sqrt(1 + dx * dx + dy * dy)
            normals.append(tuple(round((v / length * .5 + .5) * 255) for v in (-dx, dy, 1)))
    for suffix, pixels in (("Color", colors), ("Normal", normals)):
        path = OUT / f"{name}{suffix}.png"
        image = Image.new("RGB", (SIZE, SIZE))
        image.putdata(pixels)
        image.save(path, optimize=True)
        write_meta(path, suffix == "Normal")


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "island-survival/terrain/" + name).hex


def write_meta(path, normal):
    path.with_suffix(".png.meta").write_text(f"""fileFormatVersion: 2
guid: {guid(path.name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(not normal)}
  isReadable: 0
  textureType: {int(normal)}
  textureShape: 1
  alphaUsage: 0
  maxTextureSize: 256
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 2
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 256
    textureFormat: -1
    textureCompression: 1
    overridden: 0
  userData:
  assetBundleName:
  assetBundleVariant:
""")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    OUT.with_suffix(".meta").write_text(f"""fileFormatVersion: 2
guid: {guid("Environment")}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
""")
    for seed, (name, palette) in enumerate(PALETTES.items(), 3910):
        generate(name, palette, seed)


if __name__ == "__main__":
    main()
