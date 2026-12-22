#!/usr/bin/env python3
"""D09 raster resources, mobile layout, and runtime integration checks."""
import argparse
import hashlib
import itertools
import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

import author_craft_ui as craft
from validate_ui_resources import verify_project_guids
from validate_gameplay_hud import luminance
from validate_inventory_ui import contains, overlap

ROOT = craft.concept.ROOT
SCRIPTS = ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS = {'27-crafting.png': (1600,900), '28-crafting-blocked.png': (1600,740),
            '29-crafting-components.png': (1500,1050)}


def assets():
    expected = {}
    for family,size in [('card',(320,128)),('command',(320,96)),('dial',(144,144))]:
        for state in craft.STATES:
            expected[family+'_'+state] = size,(0,)*4 if family=='dial' else (24,)*4
    for name,(size,*_) in craft.FIXED.items():
        expected[name] = size,(24,)*4
    for name in ('track','fill','blocked_fill'):
        expected[name] = (256,32),(12,8,12,8)
    for name in craft.GLYPHS:
        expected['craft_'+name] = (128,128),(0,)*4
    paths={p.stem:p for p in craft.ART.glob('*.png')}
    assert paths.keys()==expected.keys()
    assert len(list(craft.ART.glob('*.png.meta')))==len(expected)
    art={}; digests=set()
    for name,path in paths.items():
        size,border=expected[name]
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            assert image.mode=='RGBA' and image.size==size,name
            alpha=image.getchannel('A')
            assert alpha.getextrema()[0]==0 and alpha.getextrema()[1]>=180,name
            if name.startswith('craft_'):
                x0,y0,x1,y1=alpha.getbbox()
                assert 0<x0<x1<128 and 0<y0<y1<128,name
            digest=hashlib.sha256(image.tobytes()).hexdigest()
            assert digest not in digests,name
            digests.add(digest); art[name]=image.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert 'guid: '+craft.resources.guid('Craft/'+path.name) in meta,name
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('textureCompression',0),
                          ('filterMode',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
    for name,size in PREVIEWS.items():
        with Image.open(craft.concept.OUTPUT/name) as image:
            assert image.mode=='RGB' and image.size==size,name
            image.verify()
    return art,sum(p.stat().st_size for p in paths.values()),sum(w*h*4 for (w,h),_ in expected.values())


def contrast(art):
    ratios=[]
    samples=[]
    for family,state in itertools.product(('card','command','dial'),craft.STATES):
        fg=craft.concept.DISABLED if state=='disabled' else craft.concept.AMBER if state=='active' else craft.concept.TEXT
        samples.append((family+'_'+state,fg,3 if state=='disabled' else 4.5))
    samples.extend([('enough',craft.READY,4.5),('missing',craft.MISSING,4.5),
                    ('unused',craft.concept.MUTED,4.5),('card_active',craft.READY,4.5),
                    ('card_active',craft.MISSING,4.5),('empty',craft.concept.MUTED,4.5)])
    for name,fg,minimum in samples:
        image=art[name]
        pixel=image.getpixel((image.width//2,round(image.height*.64)))
        for background in ((245,245,245),(123,139,112),(15,29,30)):
            alpha=pixel[3]/255
            ground=tuple(alpha*v+(1-alpha)*g for v,g in zip(pixel[:3],background))
            ratio=(luminance(craft.concept.rgb(fg))+.05)/(luminance(ground)+.05)
            assert ratio>=minimum,(name,fg,ratio)
            ratios.append(ratio)
    return len(ratios),min(ratios),max(ratios)


def layouts():
    cases=checks=0
    for safe in [(0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
                 (80,20,1120,700),(160,40,1780,850),(0,0,1024,768),(48,24,320,568)]:
        def r(x,y,w,h): return craft.region(safe,x,y,w,h)
        def group(parent,rects):
            nonlocal checks
            for i,rect in enumerate(rects):
                assert contains(parent,rect),(parent,rect)
                checks+=1
                for other in rects[:i]:
                    assert not overlap(rect,other),(rect,other)
                    checks+=1
        categories=[r(.025+i*.16,.12,.15,.085) for i in range(6)]
        recipes=[r(.025+i%2*.263,.315+i//2*.118,.257,.11) for i in range(6)]
        pages=[r(.025+i*.175,.675,.17,.075) for i in range(3)]
        jobs=[r(.025+i*.146,.835,.14,.14) for i in range(5)]
        detail=r(.56,.218,.415,.532)
        quantity=[r(.573+i*.098,.584,.095,.076) for i in range(4)]
        costs=[r(.573+i*.13,.423,.127,.105) for i in range(3)]
        commands=categories+pages+[r(.025,.218,.395,.083),r(.43,.218,.115,.083),
                                   r(.765,.835,.21,.14)]
        sx,sy,sw,sh=safe
        unit=min(sh,sw*.75); gap=unit*.012
        tw=(sw-7*gap)/6
        tabs=[(sx+gap+i*(tw+gap),sy+gap,tw,unit*.085) for i in range(6)]
        group(safe,commands+recipes+jobs+tabs+[detail,r(.025,.758,.95,.065)])
        for mirrored,mobile in itertools.product((False,True),repeat=2):
            left=sx+gap; right=sx+sw-gap
            if mobile and sw>=sh:
                radius=min(min(sw,sh)*.115,min(sw*.14,sh*.18))
                envelope=radius*1.4+unit*.014
                reserved=unit*.12*1.4*2+unit*.025+unit*.014
                left+=(reserved if mirrored else unit*.23+envelope)
                right-=(unit*.23+envelope if mirrored else reserved)
            width=min(right-left,unit*.79)
            cell=(width-5*gap)/6
            cx=min(max(sx+(sw-width)/2,left),right-width)
            compact=(cx,sy+sh-gap-cell-2*gap-unit*.097,min(width,sx+sw*.64-cx),unit*.05)
            group(safe,[compact])
            group(compact,[craft.region(compact,.04,.04,.92,.64),craft.region(compact,.04,.73,.92,.18)])
        header=r(.573,.225,.389,.137)
        x,y,w,h=header
        z=min(h,w*.28)
        picture=(x,y+(h-z)/2,z,z)
        tx=x+z+w*.025
        name=(tx,y,x+w-tx,safe[3]*.06)
        description=(tx,safe[1]+safe[3]*.29,x+w-tx,safe[3]*.072)
        group(detail,[picture,name,description,r(.573,.37,.389,.045),r(.573,.535,.389,.041),
                      r(.573,.669,.389,.073)]+costs+quantity)
        for rect in recipes:
            x,y,w,h=rect
            z=min(h*.84,w*.27); pad=h*.08; right=max(pad,w*.035)
            content=(x+pad*2+z,y,w-2*pad-z-right,h)
            group(rect,[(x+pad,y+pad,z,z),craft.region(content,0,.09,1,.43),
                        craft.region(content,0,.53,1,.38)])
        for rect in costs:
            x,y,w,h=rect
            z=min(w*.29,h*.66); pad=w*.055
            content=(x+pad*1.4+z,y,w-pad*2.4-z,h)
            group(rect,[(x+pad,y+h*.11,z,z),craft.region(content,0,.06,1,.38),
                        craft.region(content,0,.46,1,.42)])
        for rect in jobs:
            x,y,w,h=rect
            z=min(w*.3,h*.46)
            track=craft.region(rect,.055,.79,.89,.11)
            group(rect,[(x+w*.05,y+h*.06,z,z),(x+w*.08+z,y+h*.06,w*.875-z,h*.47),
                        craft.region(rect,.07,.53,.86,.23),track])
            for i in range(1,101):
                group(track,[craft.region(track,.018,.13,.964*i/100,.74)])
        for rect in [quantity[0],quantity[2]]:
            x,y,w,h=rect; z=min(w,h)
            for scale in (.92,.96,1):
                group(rect,[(x+(w-z*scale)/2,y+(h-z*scale)/2,z*scale,z*scale)])
        cases+=1
    return cases,checks


def integration():
    art=(SCRIPTS/'UI/IslandArt.cs').read_text()
    enums=[s.strip() for s in re.search(r'enum ArtSurface \{(.*?)\}',art,re.S).group(1).split(',')]
    paths=re.findall(r'"([^"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',art,re.S).group(1))
    assert len(enums)==len(paths)
    families=[(symbol,path) for symbol,path in zip(enums,paths) if path.startswith('Craft/')]
    assert len(families)==12
    for symbol,path in families:
        states=craft.STATES if enums.index(symbol)<enums.index('Panel') else ('',)
        for state in states:
            assert (craft.concept.ART/(path+('_'+state if state else '')+'.png')).exists()
    source=(SCRIPTS/'Player/PlayerInventory.ResearchUI.cs').read_text()
    for fragment in ('CraftArtwork.Recipe(', 'CraftArtwork.Requirement(', 'CraftArtwork.Picture(layout.DetailPicture',
                     'CraftArtwork.Quantity(', 'CraftArtwork.Job(', 'CraftArtwork.Progress(', 'CraftArtwork.Empty(',
                     'CraftArtwork.Command(', 'craftMeter.Sample(current, target, now)', 'Time.unscaledTime',
                     'CraftBlockReason(recipe, craftQuantity)', 'CraftState(rect, active: selected)'):
        assert fragment in source,fragment
    assert 'CraftProgressMotion craftMeter' in (SCRIPTS/'Player/PlayerInventory.Visual.cs').read_text()
    method=(SCRIPTS/'UI/CraftArtwork.cs').read_text()
    assert 'target < previousTarget' in method and 'meter = default;' in method
    assert 'if (!flowing || blocked || fraction >= 1f) return;' in method
    return len(families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-craft-') as tmp:
        root=Path(tmp); output=root/'Craft'; previews=root/'previews'
        subprocess.run(['python3',str(Path(craft.__file__)),'--assets',str(output),'--previews',str(previews)],check=True)
        pairs=[(p,craft.ART/p.name) for p in output.iterdir()]+[(root/'Craft.meta',craft.ART.with_suffix('.meta'))]
        pairs.extend((previews/name,craft.concept.OUTPUT/name) for name in PREVIEWS)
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
