#!/usr/bin/env python3
"""D08 artwork, mobile geometry and runtime wiring checks. No Unity execution."""
import argparse
import hashlib
import itertools
import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

import author_inventory_ui as inventory
from validate_ui_resources import verify_project_guids
from validate_gameplay_hud import luminance

ROOT = inventory.concept.ROOT
SCRIPTS = ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS = {'24-inventory.png': (1600,900), '25-inventory-drag.png': (1400,680),
            '26-inventory-components.png': (1500,1050)}


def expected():
    entries = {}
    for family,size in [('slot',(160,160)),('equipment',(160,160)),('action',(320,96))]:
        for state in inventory.STATES:
            entries[f'{family}_{state}'] = size,(24,)*4
    for name,size in [('panel',(384,288)),('detail',(256,224)),('badge',(128,48)),
                      ('lift',(160,160)),('target',(160,160)),('blocked',(160,160))]:
        entries[name] = size,(16,12,16,12) if name=='badge' else (24,)*4
    for name in (*inventory.EQUIPMENT,'empty','inspect'):
        entries['glyph_'+name] = (128,128),(0,)*4
    return entries


def assets():
    entries=expected()
    actual={p.stem:p for p in inventory.ART.glob('*.png')}
    assert actual.keys()==entries.keys()
    assert len(list(inventory.ART.glob('*.png.meta')))==len(entries)
    art={}; digests=set()
    for name,path in actual.items():
        size,border=entries[name]
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            assert image.mode=='RGBA' and image.size==size,name
            alpha=image.getchannel('A')
            assert alpha.getextrema()[0]==0 and alpha.getextrema()[1]>=180,name
            if name.startswith('glyph_'):
                x0,y0,x1,y1=alpha.getbbox()
                assert 0<x0<x1<128 and 0<y0<y1<128,name
                assert sum(v>100 for v in alpha.resize((24,24)).getdata())>=12,name
            elif name in ('target','blocked'):
                assert alpha.getpixel((80,80))==0,name
            digest=hashlib.sha256(image.tobytes()).hexdigest()
            assert digest not in digests,name
            digests.add(digest); art[name]=image.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert 'guid: '+inventory.resources.guid('Inventory/'+path.name) in meta,name
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('textureCompression',0),
                          ('filterMode',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
    for name,size in PREVIEWS.items():
        with Image.open(inventory.concept.OUTPUT/name) as image:
            assert image.mode=='RGB' and image.size==size,name
            image.verify()
    return art,sum(p.stat().st_size for p in actual.values()),sum(w*h*4 for (w,h),_ in entries.values())


def contrast(art):
    ratios=[]
    for family,state in itertools.product(('slot','equipment','action'),inventory.STATES):
        image=art[f'{family}_{state}']
        fg=inventory.concept.rgb(inventory.concept.DISABLED if state=='disabled' else inventory.concept.AMBER if state=='active' else inventory.concept.TEXT)
        pixel=image.getpixel((image.width//2,round(image.height*.72)))
        for background in ((245,245,245),(123,139,112),(15,29,30)):
            alpha=pixel[3]/255
            ground=tuple(alpha*v+(1-alpha)*g for v,g in zip(pixel[:3],background))
            ratio=(luminance(fg)+.05)/(luminance(ground)+.05)
            assert ratio >= (3 if state=='disabled' else 4.5),(family,state,ratio)
            ratios.append(ratio)
    return len(ratios),min(ratios),max(ratios)


def contains(parent,child):
    x,y,w,h=parent; a,b,c,d=child
    return c>0 and d>0 and a>=x-1e-6 and b>=y-1e-6 and a+c<=x+w+1e-6 and b+d<=y+h+1e-6


def overlap(a,b):
    return min(a[0]+a[2],b[0]+b[2])-max(a[0],b[0])>1e-6 and min(a[1]+a[3],b[1]+b[3])-max(a[1],b[1])>1e-6


def layouts():
    cases=checks=0
    for safe in [(0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
                 (80,20,1120,700),(160,40,1780,850),(0,0,1024,768),(48,24,320,568)]:
        sx,sy,sw,sh=safe
        u=min(sh,sw*.75); gap=u*.012; top=sy+2*gap+u*.085
        available=sy+sh-gap-top
        cell=min((sw-2*gap)/12.8,available/7.9); g=cell*.08
        x=sx+(sw-12.8*cell)/2; y=top+(available-7.9*cell)/2
        eq=(x,y,2.5*cell,7*cell); pack=(x+2.65*cell,y,6*cell,7*cell); side=(x+8.8*cell,y,4*cell,7*cell)
        footer=(x,y+7.15*cell,12.8*cell,.75*cell)
        def row(p,cy,ch,col=0,cols=1):
            return (p[0]+p[2]*col/cols+g/2,p[1]+cy*cell,p[2]/cols-g,ch*cell)
        def group(p,rects):
            nonlocal checks
            for i,r in enumerate(rects):
                assert contains(p,r),(p,r)
                checks+=1
                for other in rects[:i]:
                    assert not overlap(r,other),(r,other)
                    checks+=1
        group(safe,[eq,pack,side,footer])
        slots=[row(pack,.65+i//6,.92,i%6,6) for i in range(24)]+[row(pack,5.12,.92,i,6) for i in range(6)]
        group(pack,slots+[row(pack,.04,.54),row(pack,4.65,.4)]+[row(pack,6.25,.68,i,3) for i in range(3)])
        equip=[row(eq,.65+i//2,.92,i%2,2) for i in range(8)]
        group(eq,equip+[row(eq,.04,.54),row(eq,4.72,1.24),row(eq,6.16,.72)])
        group(side,[row(side,.04,.54),row(side,.7,.9),row(side,1.75,1.95),row(side,3.72,.12),row(side,3.9,1.1),row(side,5.15,1.65)])
        for capacity in (4,12,20,30,48):
            for page in range((capacity+11)//12):
                storage=[row(side,1.48+i//2*1.42,1.31,i%2,2) if capacity==4 else row(side,1.48+i//4,.92,i%4,4)
                         for i in range(min(12,capacity-page*12))]
                group(side,storage)
                for r in storage:
                    if capacity==4:
                        r=(r[0],r[1]+cell*.3,r[2],r[3]-cell*.3)
                    slots.append(r)
        for r in slots:
            a,b,w,h=r
            pad=h*.075
            group(r,[(a+pad,b+h*.06,w-2*pad,h*.67),
                     (a+w*.26,b+h*.73,w*.69,h*.20),
                     (a+pad,b+h*.93,w-2*pad,h*.045)])
        for a,b,w,h in equip:
            z=h*.58
            group((a,b,w,h),[(a+(w-z)/2,b+h*.05,z,z),
                             (a+w*.06,b+h*.66,w*.88,h*.24)])
        # Lift is clamped before its inward scale; corner gestures must stay in Safe Area.
        z=cell*1.19
        for px,py in [(sx,sy),(sx+sw,sy),(sx,sy+sh),(sx+sw,sy+sh),(sx+sw/2,sy+sh/2)]:
            lx=min(max(px-z/2,sx),sx+sw-z); ly=min(max(py-z-g,sy),sy+sh-z)
            for scale in (.86,.93,1):
                group(safe,[(lx+z*(1-scale)/2,ly+z*(1-scale)/2,z*scale,z*scale)])
        cases+=1
    return cases,checks


def integration():
    art=(SCRIPTS/'UI/IslandArt.cs').read_text()
    enums=[s.strip() for s in re.search(r'enum ArtSurface \{(.*?)\}',art,re.S).group(1).split(',')]
    paths=re.findall(r'"([^"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',art,re.S).group(1))
    assert len(enums)==len(paths)
    inventory_families=[p for p in paths if p.startswith('Inventory/')]
    assert len(inventory_families)==9
    for symbol,path in zip(enums,paths):
        if not path.startswith('Inventory/'): continue
        states=inventory.STATES if enums.index(symbol)<enums.index('Panel') else ('',)
        for state in states:
            assert (inventory.concept.ART/(path+('_'+state if state else '')+'.png')).exists()
    for file,fragments in {
        'PlayerInventory.Panel.cs': ('InventoryArtwork.Equipment(', 'InventoryArtwork.DetailPicture(', 'lifted: true', 'InventoryDestinationCompatible(', 'StorageDestinationCompatible('),
        'PlayerInventory.cs': ('InventoryArtwork.Destination(rect, target)', 'quick: i < HotbarSize'),
        'PlayerInventory.Storage.cs': ('StorageDestinationCompatible(storage, i, furnace)', 'InventoryArtwork.Destination(tile, fits)'),
        'PlayerInventory.Visual.cs': ('InventoryArtwork.ItemContent(', 'InventoryArtwork.Empty(', 'ArtSurface.HudSlot'),
    }.items():
        text=(SCRIPTS/'Player'/file).read_text()
        for fragment in fragments: assert fragment in text,(file,fragment)
    # R30: the slot amount/durability rendering consolidated into InventoryArtwork.ItemContent.
    inventory_art=(SCRIPTS/'UI/InventoryArtwork.cs').read_text()
    assert 'InventoryArtwork.Amount(' in inventory_art or 'Amount(amount' in inventory_art, 'InventoryArtwork.cs'
    return len(inventory_families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-inventory-') as tmp:
        root=Path(tmp); output=root/'Inventory'; previews=root/'previews'
        subprocess.run(['python3',str(Path(inventory.__file__)),'--assets',str(output),'--previews',str(previews)],check=True)
        pairs=[(p,inventory.ART/p.name) for p in output.iterdir()]+[(root/'Inventory.meta',inventory.ART.with_suffix('.meta'))]
        pairs.extend((previews/name,inventory.concept.OUTPUT/name) for name in PREVIEWS)
        for generated,committed in pairs:
            assert generated.read_bytes()==committed.read_bytes(),generated.name
        return len(pairs)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--reproduce',action='store_true')
    args=parser.parse_args()
    art,compressed,memory=assets()
    samples,low,high=contrast(art)
    cases,checks=layouts()
    families=integration()
    guids=verify_project_guids()
    print(f'{len(art)} PNG, {compressed} байт на диске, {memory} байт RGBA; {families} семейств; '
          f'{samples} выборок контраста {low:.2f}–{high:.2f}:1; {cases} раскладок, {checks} проверок; {guids} GUID.')
    if args.reproduce:
        print(f'{reproduce()} файлов повторной генерации совпали побайтно.')

if __name__=='__main__':
    main()
