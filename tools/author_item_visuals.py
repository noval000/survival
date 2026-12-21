"""Create original mobile item meshes and transparent catalogue thumbnails.

Run with Python 3 and Pillow. Existing Meshy GLBs are reused from the game;
all other geometry and surface textures are authored here without external assets.
"""
from io import BytesIO
from math import cos, sin, pi, sqrt
from pathlib import Path
import json
import random
import struct
import sys
import uuid

from PIL import Image

LANCZOS = getattr(Image, "Resampling", Image).LANCZOS

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / 'IslandSurvival/Assets/_Game'
MODELS = GAME / 'Resources/IslandItems/Models'
ICONS = GAME / 'Resources/IslandUI/Items'

# Palette: base colour, texture grain, roughness, metallicity.
SURFACES = {
    'bark': ((92, 63, 40), 'wood', .92, 0),
    'cut': ((182, 136, 81), 'rings', .86, 0),
    'wood': ((146, 104, 60), 'wood', .85, 0),
    'stone': ((107, 111, 108), 'rock', .94, 0),
    'ore': ((139, 86, 54), 'rock', .85, .18),
    'coal': ((48, 48, 45), 'rock', .96, 0),
    'steel': ((151, 156, 153), 'metal', .48, .8),
    'iron': ((80, 83, 77), 'metal', .72, .65),
    'cloth': ((164, 146, 105), 'fabric', .98, 0),
    'canvas': ((91, 104, 61), 'fabric', .95, 0),
    'berry': ((167, 47, 49), 'skin', .52, 0),
    'cooked': ((102, 43, 35), 'rock', .68, 0),
    'leaf': ((74, 112, 49), 'wood', .9, 0),
    'water': ((94, 154, 174), 'skin', .31, 0),
    'white': ((215, 210, 184), 'fabric', .92, 0),
    'rubber': ((44, 49, 42), 'fabric', .87, 0),
    'brass': ((172, 137, 64), 'metal', .48, .7),
    'brick': ((130, 77, 54), 'rock', .95, 0),
    'soot': ((43, 36, 31), 'rock', .96, 0),
    'cap': ((72, 99, 123), 'metal', .56, .12),
}
TILE = 64
ATLAS = 256  # 4 columns by 5 rows in a 256 x 512 power-of-two atlas
ATLAS_HEIGHT = 512

def texture_atlas():
    color = Image.new('RGB', (ATLAS, ATLAS_HEIGHT))
    orm = Image.new('RGB', color.size, (255, 255, 0))
    rng = random.Random(420)
    for i, (name, (base, grain, roughness, metal)) in enumerate(SURFACES.items()):
        x0, y0 = (i % 4) * TILE, (i // 4) * TILE
        for y in range(TILE):
            for x in range(TILE):
                noise = rng.uniform(-9, 9)
                if grain == 'wood':
                    noise += 12 * sin(x * .54 + sin(y * .13) * 1.3) + 6 * sin(x * 1.72 + y * .025)
                elif grain == 'rings':
                    noise += 15 * sin(sqrt((x-31)**2 + (y-31)**2) * 1.05)
                elif grain == 'rock':
                    noise += 9 * sin(x*.29+y*.37) * cos(y*.31) + rng.uniform(-8, 8)
                elif grain == 'fabric':
                    noise += 7 * ((x % 3 == 0) + (y % 3 == 0)) - 6
                elif grain == 'metal':
                    noise += 6 * sin(y * 1.8) + 5 * sin(x*.13+y*.22)
                color.putpixel((x0+x, y0+y), tuple(max(0, min(255, round(c+noise))) for c in base))
                orm.putpixel((x0+x, y0+y), (255, round(255*roughness), round(255*metal)))
    return color, orm


def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,s): return tuple(x*s for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def unit(a): return mul(a, 1/max(1e-10,sqrt(dot(a,a))))


class Mesh:
    def __init__(self):
        self.positions, self.normals, self.uvs, self.indices = [], [], [], []

    def face(self, points, mat, uv=None, normals=None):
        normal = unit(cross(sub(points[1],points[0]),sub(points[2],points[0])))
        if dot(normal,normal) < .5:
            return
        index = list(SURFACES).index(mat)
        origin = ((index%4)*TILE, (index//4)*TILE)
        if uv is None:
            uv = [(0,0),(1,0),(1,1),(0,1)] if len(points)==4 else [(0.5+.49*cos(2*pi*i/len(points)), .5+.49*sin(2*pi*i/len(points))) for i in range(len(points))]
        start = len(self.positions)
        self.positions.extend(points)
        self.normals.extend(normals or [normal]*len(points))
        self.uvs.extend(((origin[0]+3+u*(TILE-6))/ATLAS,(origin[1]+3+v*(TILE-6))/ATLAS_HEIGHT) for u,v in uv)
        for i in range(1,len(points)-1):
            self.indices.extend((start,start+i,start+i+1))

    def rings(self, rings, mat, caps=None, smooth=False, axial_uv=False):
        # Rings go bottom to top along their axis; each ring is clockwise viewed from the top.
        n = len(rings[0])
        for lower, upper in zip(rings,rings[1:]):
            low_center = mul(tuple(map(sum,zip(*lower))), 1/n)
            up_center = mul(tuple(map(sum,zip(*upper))), 1/n)
            for i in range(n):
                j = (i+1)%n
                points = [lower[i],upper[i],upper[j],lower[j]]
                normals = [unit(sub(lower[i],low_center)),unit(sub(upper[i],up_center)),unit(sub(upper[j],up_center)),unit(sub(lower[j],low_center))] if smooth else None
                uv = [(0,0),(0,1),(1,1),(1,0)] if axial_uv else None
                self.face(points,mat,uv=uv,normals=normals)
        self.face(rings[0],caps or mat)
        self.face(list(reversed(rings[-1])),caps or mat)

    def tube(self, a, b, profile, mat, n=12, caps=None, uneven=0, smooth=True):
        direction = unit(sub(b,a))
        right = unit(cross(direction,(0,0,1) if abs(direction[2])<.9 else (0,1,0)))
        forward = cross(right,direction)
        rings = []
        for t, radius in profile:
            center=add(a,mul(sub(b,a),t))
            rings.append([add(center,add(mul(right,radius*cos(i*2*pi/n)*(1+uneven*sin(i*7.1+t*3))),mul(forward,radius*sin(i*2*pi/n)*(1+uneven*cos(i*5.7+t*4))))) for i in range(n)])
        self.rings(rings,mat,caps,smooth,axial_uv=mat in ('bark','wood','cut'))

    def box(self, center, size, mat, bevel=.05):
        # Chamfered corners and softened top/bottom edges.
        x,y,z = [v/2 for v in size]
        d = min(x,y,z)*min(.48,bevel)
        rings=[]
        for h,inset in [(-y,d),(-y+d,0),(y-d,0),(y,d)]:
            u,v=x-inset,z-inset
            corners=[(-u+d,-v), (u-d,-v),(u,-v+d),(u,v-d),(u-d,v),(-u+d,v),(-u,v-d),(-u,-v+d)]
            rings.append([add(center,(a,h,b)) for a,b in corners])
        self.rings(rings,mat)

    def pebble(self, center, size, mat, seed, n=8):
        rng=random.Random(seed)
        rings=[]
        for height, radius in [(-.45,.45),(-.25,.93),(.18,1),(.48,.52)]:
            rings.append([add(center,(size[0]*radius*cos(i*2*pi/n)*rng.uniform(.40,.56),size[1]*(height+rng.uniform(-.045,.045)),size[2]*radius*sin(i*2*pi/n)*rng.uniform(.40,.56))) for i in range(n)])
        self.rings(rings,mat)

    def sphere(self, center, radius, mat, n=10):
        # Ring profile avoids degenerate pole triangles.
        self.tube(add(center,(0,-radius,0)),add(center,(0,radius,0)),[(.015,.16*radius),(.15,.71*radius),(.35,.95*radius),(.65,.95*radius),(.85,.71*radius),(.985,.16*radius)],mat,n)

    def polygon(self, points, depth, mat):
        # Extrude a convex silhouette in XY. Points are counter-clockwise.
        front=[(x,y,depth/2) for x,y in points]
        back=[(x,y,-depth/2) for x,y in points]
        self.face(front,mat); self.face(list(reversed(back)),mat)
        for i in range(len(points)):
            j=(i+1)%len(points)
            self.face([back[i],back[j],front[j],front[i]],mat)


def make_item(name):
    m=Mesh()
    if name=='wood':
        for i,(x,y) in enumerate([(-.18,0),(.18,0),(0,.31)]):
            m.tube((x,y,-.55),(x+.07,y+.025,.55),[(0,.16),(.05,.18),(.4,.17),(.9,.18),(1,.15)],'bark',12,'cut',.12,False)
            m.tube((x,y+.12,.02),(x-.10,y+.29,.09),[(0,.065),(1,.038)],'bark',8,'cut',.12)
    elif name in ('iron_ore','charcoal'):
        mat='ore' if name=='iron_ore' else 'coal'
        for i,(center,size) in enumerate([((-.25,0,.03),(.65,.48,.62)),((.24,-.05,-.05),(.58,.42,.55)),((.02,.27,.12),(.45,.32,.38))]):
            m.pebble(center,size,mat,i+37)
        if name=='iron_ore':
            for i,(x,y,z) in enumerate([(-.31,.16,.17),(.22,.09,.16),(.03,.38,.15),(-.08,.12,-.26)]):
                m.pebble((x,y,z),(.23,.18,.20),'stone',i+11,6)
    elif name=='metal':
        for x,y,z in [(-.16,0,0),(.16,0,.05),(0,.15,-.06)]:
            m.box((x,y,z),(.30,.14,.72),'steel',.45)
            m.box((x,y+.067,z),(.20,.012,.48),'iron',.28)
    elif name=='building_hammer':
        m.tube((0,-.52,0),(.025,.25,0),[(0,.047),(.08,.063),(.42,.046),(.87,.037),(1,.045)],'wood',12,'cut',.08)
        m.box((0,.30,0),(.42,.22,.20),'iron',.4)
        m.tube((-.20,.30,0),(-.28,.30,0),[(0,.10),(.1,.12),(.9,.12),(1,.10)],'steel')
        m.polygon([(0.12,.23),(.29,.25),(.40,.34),(.38,.39),(.25,.33),(.12,.38)],.12,'iron')
    elif name=='wooden_spear':
        m.tube((0,-.78,0),(0,.63,0),[(0,.021),(.06,.029),(.65,.026),(1,.019)],'wood',10,'cut',.13)
        m.tube((0,.55,0),(0,.86,0),[(0,.038),(.25,.052),(.66,.026),(1,.002)],'cut',8,uneven=.1,smooth=False)
        for i in range(5):
            y=.43+i*.022
            m.tube((0,y,0),(0,y+.021,0),[(0,.032),(.5,.038),(1,.032)],'cloth',10)
    elif name in ('wooden_storage','claim_core'):
        core=name=='claim_core'
        m.box((0,0,0),(1,.52,.65),'wood',.15)
        for i in range(4):
            y=-.19+i*.13
            for z in (-.335,.335): m.box((0,y,z),(1.01,.119,.035),'wood',.2)
            for x in (-.51,.51): m.box((x,y,0),(.034,.119,.64),'wood',.2)
        for i in range(5): m.box((0,.277,-.27+i*.135),(1.07,.06,.122),'wood',.18)
        for x in (-.38,.38):
            m.box((x,.30,0),(.09,.045,.71),'iron',.2)
            for z in (-.36,.36):
                m.box((x,0,z),(.085,.56,.035),'iron',.18)
                for y in (-.21,.21): m.box((x,y,z*1.07),(.04,.04,.021),'steel',.4)
        m.box((0,.13,.373),(.20,.23,.05),'iron',.35)
        m.box((0,.16,.405),(.11,.085,.025),'brass',.3)
        m.box((0,.16,.422),(.025,.042,.012),'rubber',.2)
        if core:
            m.box((0,.32,0),(.46,.13,.42),'iron',.45)
            m.box((0,.389,0),(.32,.02,.27),'brass',.28)
            for x in (-.19,.19): m.box((x,.40,0),(.045,.035,.28),'steel',.3)
    elif name=='furnace':
        m.tube((0,-.43,0),(0,.38,0),[(0,.42),(.1,.48),(.53,.46),(.8,.33),(1,.23)],'brick',16,uneven=.08,smooth=False)
        for j,(y,r) in enumerate([(-.38,.45),(-.18,.49),(.04,.43),(.23,.32)]):
            for i in range(12):
                a=2*pi*(i+.5*(j%2))/12
                m.pebble((r*cos(a),y,r*sin(a)),(.18,.16,.18),'stone',j*12+i,5)
        m.tube((0,.28,0),(0,.48,0),[(0,.21),(.25,.24),(.8,.24),(1,.20)],'soot',14)
        m.box((0,-.16,.444),(.43,.39,.09),'soot',.45)
        m.box((0,-.18,.50),(.31,.23,.035),'iron',.25)
        for i in range(4): m.box((-.11+i*.074,-.18,.524),(.028,.16,.02),'soot',.16)
        m.box((.13,-.09,.55),(.12,.028,.065),'steel',.28)
    elif name=='lockpick':
        m.box((-.14,-.27,0),(.09,.43,.045),'iron',.4)
        m.polygon([(-.17,-.08),(-.11,-.08),(-.11,.38),(-.09,.48),(-.14,.52),(-.18,.44)],.025,'steel')
        m.box((.15,-.23,0),(.052,.51,.035),'steel',.18)
        m.box((.23,.035,0),(.21,.045,.035),'steel',.18)
    elif name in ('berries','cooked_berries'):
        cooked=name=='cooked_berries'
        if cooked:
            m.tube((0,-.16,0),(0,.02,0),[(0,.28),(.15,.34),(1,.44)],'wood',18,'soot')
        for i,(x,y,z) in enumerate([(-.22,.02,.14),(.05,.04,.24),(.24,.02,0),(-.17,.03,-.19),(.03,.08,-.14),(.02,.23,.04)]):
            r=.15 if not cooked else .13
            if cooked: m.pebble((x,y,z),(r*2,r*1.4,r*2),'cooked',i+82,9)
            else:
                m.sphere((x,y,z),r,'berry')
                m.box((x,y+r*.9,z),(.053,.018,.053),'soot',.4)
        if not cooked:
            m.polygon([(-.18,.28),(.0,.32),(.18,.43),(.0,.45),(-.13,.37)],.023,'leaf')
    elif name=='drinking_water':
        m.tube((0,-.52,0),(0,.51,0),[(0,.13),(.035,.18),(.13,.185),(.20,.165),(.26,.185),(.45,.18),(.56,.165),(.62,.185),(.76,.18),(.9,.087),(1,.083)],'water',18)
        m.tube((0,.43,0),(0,.56,0),[(0,.088),(.12,.101),(.86,.101),(1,.088)],'cap',16,smooth=False)
        m.tube((0,-.17,0),(0,.04,0),[(0,.185),(1,.185)],'white',18)
        m.tube((0,-.10,0),(0,-.035,0),[(0,.187),(1,.187)],'cap',18)
    elif name=='bandage':
        m.tube((-.18,0,0),(.20,0,0),[(0,.28),(.05,.30),(.95,.30),(1,.28)],'white',20,'cloth')
        for side in (-1,1):
            x=.205*side
            m.tube((x,0,0),(x+.007*side,0,0),[(0,.11),(1,.11)],'soot',16)
        m.box((.01,-.21,.24),(.38,.04,.56),'white',.2)
        m.box((0,-.18,.47),(.39,.025,.06),'cloth',.25)
    elif name=='sleeping_bag':
        m.box((0,-.03,0),(.58,.19,1.15),'canvas',.42)
        m.box((0,.045,-.38),(.54,.18,.35),'cloth',.45)
        for i in range(5): m.box((0,.063,-.11+i*.13),(.55,.14,.12),'canvas',.43)
        m.box((-.245,.12,.08),(.022,.02,.86),'rubber',.22)
        m.box((-.244,.144,-.26),(.052,.025,.05),'steel',.25)
        m.box((.0,.07,.58),(.17,.04,.07),'rubber',.35)
    elif name=='raid_grenade':
        m.tube((0,-.37,0),(0,.22,0),[(0,.13),(.12,.23),(.3,.27),(.72,.27),(.93,.22),(1,.12)],'canvas',14)
        for y in (-.18,.0): m.tube((0,y,0),(0,y+.025,0),[(0,.272),(1,.272)],'iron',14)
        m.tube((0,.18,0),(0,.37,0),[(0,.12),(.2,.14),(.8,.14),(1,.11)],'iron',12)
        m.box((.16,.28,0),(.12,.28,.07),'steel',.3)
        for i in range(12):
            a=i*2*pi/12; b=(i+1)*2*pi/12
            m.tube((-.14+.08*cos(a),.34+.08*sin(a),0),(-.14+.08*cos(b),.34+.08*sin(b),0),[(0,.014),(1,.014)],'steel',6)
    elif name=='raid_charge':
        m.box((0,0,0),(.74,.30,.48),'canvas',.35)
        for x in (-.22,.22): m.box((x,.153,0),(.085,.035,.5),'rubber',.15)
        m.box((.04,.18,0),(.3,.09,.23),'iron',.3)
        m.box((.05,.23,0),(.19,.012,.105),'rubber',.3)
        for x in (-.08,.17): m.box((x,.235,.085),(.038,.018,.035),'brass',.28)
    else:
        raise ValueError(name)
    return m


def pack_surfaces(mesh, atlas, orm):
    """Retain only the tiles actually used by this mesh, with power-of-two dimensions."""
    def tile_index(uv):
        return int(uv[0] * ATLAS) // TILE + 4 * (int(uv[1] * ATLAS_HEIGHT) // TILE)

    used = sorted({tile_index(uv) for uv in mesh.uvs})
    columns = 1 if len(used) == 1 else 2 if len(used) <= 4 else 4
    rows = 1 << (((len(used) + columns - 1) // columns) - 1).bit_length()
    size = (columns * TILE, rows * TILE)
    color = Image.new('RGB', size)
    metallic = Image.new('RGB', size, (255, 255, 0))
    destinations = {}
    for i, tile in enumerate(used):
        source = (tile % 4 * TILE, tile // 4 * TILE)
        destination = (i % columns * TILE, i // columns * TILE)
        rect = (*source, source[0] + TILE, source[1] + TILE)
        color.paste(atlas.crop(rect), destination)
        metallic.paste(orm.crop(rect), destination)
        destinations[tile] = destination
    remapped = []
    for u,v in mesh.uvs:
        tile = tile_index((u,v))
        x,y = destinations[tile]
        remapped.append(((u*ATLAS - tile%4*TILE + x)/size[0],
                         (v*ATLAS_HEIGHT - tile//4*TILE + y)/size[1]))
    mesh.uvs = remapped
    return color, metallic


def png_bytes(image):
    stream=BytesIO(); image.save(stream,format='PNG',optimize=True)
    return stream.getvalue()


def write_glb(path, doc, binary):
    doc['buffers']=[{'byteLength':len(binary)}]
    encoded=json.dumps(doc,separators=(',',':')).encode()
    encoded+=b' '*(-len(encoded)%4)
    binary+=b'\0'*(-len(binary)%4)
    path.write_bytes(struct.pack('<III',0x46546c67,2,28+len(encoded)+len(binary)) +
                     struct.pack('<II',len(encoded),0x4e4f534a)+encoded+struct.pack('<II',len(binary),0x004e4942)+binary)


def mesh_glb(path, mesh, atlas_bytes, orm_bytes):
    binary=bytearray(); views=[]; accessors=[]
    def view(payload,target=None):
        binary.extend(b'\0'*(-len(binary)%4))
        entry={'buffer':0,'byteOffset':len(binary),'byteLength':len(payload)}
        if target: entry['target']=target
        views.append(entry); binary.extend(payload)
        return len(views)-1
    def attribute(values,kind,component,fmt,limits=False):
        payload=b''.join(struct.pack('<'+fmt,*v) for v in values)
        entry={'bufferView':view(payload,34962 if component==5126 else 34963),'componentType':component,'count':len(values),'type':kind}
        if limits:
            entry['min']=[min(v) for v in zip(*values)]; entry['max']=[max(v) for v in zip(*values)]
        accessors.append(entry)
        return len(accessors)-1
    pos=attribute(mesh.positions,'VEC3',5126,'fff',True)
    norm=attribute(mesh.normals,'VEC3',5126,'fff')
    uv=attribute(mesh.uvs,'VEC2',5126,'ff')
    indices=attribute([(i,) for i in mesh.indices],'SCALAR',5123,'H')
    image_views=[view(image) for image in (atlas_bytes,orm_bytes)]
    doc={'asset':{'version':'2.0','generator':'Island Survival item art'},'scene':0,
         'scenes':[{'nodes':[0]}],'nodes':[{'mesh':0,'name':path.stem}],
         'meshes':[{'primitives':[{'attributes':{'POSITION':pos,'NORMAL':norm,'TEXCOORD_0':uv},'indices':indices,'material':0}]}],
         'materials':[{'name':path.stem,'pbrMetallicRoughness':{'baseColorTexture':{'index':0},'metallicRoughnessTexture':{'index':1},'metallicFactor':1,'roughnessFactor':1}}],
         'textures':[{'source':0,'sampler':0},{'source':1,'sampler':0}],
         'samplers':[{'magFilter':9729,'minFilter':9987,'wrapS':33071,'wrapT':33071}],
         'images':[{'bufferView':i,'mimeType':'image/png'} for i in image_views], 'bufferViews':views,'accessors':accessors}
    write_glb(path,doc,binary)


def read_glb(path):
    data=path.read_bytes(); size=struct.unpack_from('<I',data,12)[0]
    return json.loads(data[20:20+size]),data[28+size:]


def payload(doc, binary, index):
    v=doc['bufferViews'][index]; offset=v.get('byteOffset',0)
    return binary[offset:offset+v['byteLength']]


def image_at(doc,binary,index):
    source=doc['textures'][index]['source']
    return Image.open(BytesIO(payload(doc,binary,doc['images'][source]['bufferView']))).convert('RGB')


def imported_model(source,target):
    # Existing models have a single primitive and four embedded PBR maps. Keep
    # their topology, UVs and material, reducing texture resolution for drops.
    doc,binary=read_glb(source)
    image_views={img['bufferView'] for img in doc['images']}
    packed=bytearray()
    for i,view in enumerate(doc['bufferViews']):
        raw=payload(doc,binary,i)
        if i in image_views:
            texture=Image.open(BytesIO(raw)); texture.thumbnail((256,256),LANCZOS)
            raw=png_bytes(texture)
        packed.extend(b'\0'*(-len(packed)%4)); view['byteOffset']=len(packed); view['byteLength']=len(raw); packed.extend(raw)
    write_glb(target,doc,packed)


def load_mesh(path):
    doc,binary=read_glb(path)
    p=doc['meshes'][0]['primitives'][0]
    def accessor(index):
        a=doc['accessors'][index]; view=doc['bufferViews'][a['bufferView']]
        fmt={5123:'H',5125:'I',5126:'f'}[a['componentType']]*{'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
        size=struct.calcsize('<'+fmt); start=view.get('byteOffset',0)+a.get('byteOffset',0)
        return [struct.unpack_from('<'+fmt,binary,start+i*view.get('byteStride',size)) for i in range(a['count'])]
    mesh=Mesh()
    mesh.positions=accessor(p['attributes']['POSITION']); mesh.normals=accessor(p['attributes']['NORMAL'])
    mesh.uvs=accessor(p['attributes']['TEXCOORD_0']); mesh.indices=[v[0] for v in accessor(p['indices'])]
    material=doc['materials'][p['material']]['pbrMetallicRoughness']
    texture=image_at(doc,binary,material['baseColorTexture']['index'])
    return mesh,texture


def render_thumbnail(mesh,texture,name):
    """Orthographic textured render with depth test, directional/key lighting and alpha."""
    size=256
    # Long tools fill a square tile diagonally; retain a front-facing view of their heads.
    tool=name in ('stone_axe','stone_pickaxe','building_hammer','wooden_spear','lockpick')
    camera=unit((.32,.15,1) if tool else (.68,.55,1))
    right=unit(cross((0,1,0),camera)); up=cross(camera,right)
    if tool:
        angle=-.67
        right,up=add(mul(right,cos(angle)),mul(up,sin(angle))),add(mul(up,cos(angle)),mul(right,-sin(angle)))
    coords=[(dot(v,right),dot(v,up),dot(v,camera)) for v in mesh.positions]
    low=[min(v) for v in zip(*coords)]; high=[max(v) for v in zip(*coords)]
    scale=size*.86/max(high[0]-low[0],high[1]-low[1]); center=[(a+b)/2 for a,b in zip(low,high)]
    coords=[((x-center[0])*scale+size/2,(center[1]-y)*scale+size/2,z) for x,y,z in coords]
    light=unit(add(add(mul(right,-.45),mul(up,.72)),mul(camera,.65)))
    image=Image.new('RGBA',(size,size)); pixels=image.load(); tex=texture.load(); tw,th=texture.size
    depth=[-float('inf')]*(size*size)
    shades=[.53+.54*max(0,dot(unit(n),light))+.12*max(0,dot(unit(n),camera)) for n in mesh.normals]
    for start in range(0,len(mesh.indices),3):
        ids=mesh.indices[start:start+3]; a,b,c=[coords[i] for i in ids]
        denominator=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(denominator)<1e-8: continue
        ua,ub,uc=[mesh.uvs[i] for i in ids]; sa,sb,sc=[shades[i] for i in ids]
        for y in range(max(0,int(min(a[1],b[1],c[1]))),min(size,int(max(a[1],b[1],c[1]))+1)):
            for x in range(max(0,int(min(a[0],b[0],c[0]))),min(size,int(max(a[0],b[0],c[0]))+1)):
                p=((b[1]-c[1])*(x+.5-c[0])+(c[0]-b[0])*(y+.5-c[1]))/denominator
                q=((c[1]-a[1])*(x+.5-c[0])+(a[0]-c[0])*(y+.5-c[1]))/denominator
                r=1-p-q
                if min(p,q,r)<-1e-6: continue
                z=p*a[2]+q*b[2]+r*c[2]; k=y*size+x
                if z<=depth[k]: continue
                depth[k]=z
                u=p*ua[0]+q*ub[0]+r*uc[0]; v=p*ua[1]+q*ub[1]+r*uc[1]
                rgb=tex[min(tw-1,max(0,int(u*tw))),min(th-1,max(0,int(v*th)))]
                shade=p*sa+q*sb+r*sc
                # Dark materials need enough separation from the dark UI panels.
                exposure = 1.28 if name in ('charcoal', 'weapon_forge') else 1.0
                pixels[x,y]=tuple(min(255,round(value*shade*exposure+7)) for value in rgb)+(255,)
    return image.resize((128,128),LANCZOS)


def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL,'island-survival/'+path.relative_to(ROOT).as_posix()).hex


def metadata(path, importer):
    sidecar=Path(str(path)+'.meta')
    if not sidecar.exists():
        sidecar.write_text(f'fileFormatVersion: 2\nguid: {guid(path)}\n' + '\n'.join(line.rstrip() for line in importer.splitlines()) + '\n')


def main():
    for folder in (MODELS.parent, MODELS, ICONS):
        folder.mkdir(parents=True,exist_ok=True)
        metadata(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    glb_importer=(GAME/'Models/Tools/stone_axe.glb.meta').read_text().split('ScriptedImporter:',1)[1]
    glb_importer='ScriptedImporter:'+glb_importer
    texture_importer='''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureType: 0
  textureShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  maxTextureSize: 128
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 128
    textureFormat: -1
    textureCompression: 0
    overridden: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'''
    imported={
        'stone': ('Resources/stone_rock_lod2.glb','Resources/stone_rock_lod0.glb'),
        'stone_axe': ('Tools/stone_axe.glb','Tools/stone_axe.glb'),
        'stone_pickaxe': ('Tools/stone_pickaxe.glb','Tools/stone_pickaxe.glb'),
        'research_table': ('Stations/research_table_lod2.glb','Stations/research_table_lod0.glb'),
        'weapon_forge': ('Stations/weapon_forge_lod2.glb','Stations/weapon_forge_lod0.glb'),
    }
    # The catalog is the source of truth for the resource paths.
    import re
    ids=re.findall(r'new ItemDefinition\("([a-z0-9_]+)"', (GAME/'Scripts/Player/ItemCatalog.cs').read_text())
    selected = sys.argv[1:] or ids
    if set(selected) - set(ids):
        raise ValueError("Unknown item IDs: " + str(set(selected) - set(ids)))
    atlas,orm=texture_atlas()
    for name in selected:
        target=MODELS/(name+'.glb')
        if name in imported:
            small,detail=imported[name]
            imported_model(GAME/'Models'/small,target)
            mesh,texture=load_mesh(GAME/'Models'/detail)
        else:
            mesh=make_item(name)
            texture, metallic=pack_surfaces(mesh,atlas,orm)
            mesh_glb(target,mesh,png_bytes(texture),png_bytes(metallic))
        icon=ICONS/(name+'.png'); render_thumbnail(mesh,texture,name).save(icon,optimize=True)
        metadata(target,glb_importer); metadata(icon,texture_importer)
        print(name,len(mesh.indices)//3,'triangles in icon source',target.stat().st_size,'bytes')


if __name__=='__main__':
    main()
