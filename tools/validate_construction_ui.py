#!/usr/bin/env python3
"""D10 asset import, normalized lock timing geometry and mobile row checks."""
import argparse
import hashlib
import itertools
import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

import author_construction_ui as build
from validate_gameplay_hud import luminance
from validate_inventory_ui import contains, overlap
from validate_ui_resources import verify_project_guids

ROOT = build.concept.ROOT
SCRIPTS = ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS = {'30-construction.png': (1600,900), '31-maintenance-locks.png': (1600,900),
            '32-lockpicking.png': (1600,900), '33-construction-components.png': (1600,1120)}


def expected_assets():
    expected={}
    for state in build.STATES:
        for name, size, border in [('card',(320,120),(24,)*4),('command',(320,96),(24,)*4),('dial',(144,144),(0,)*4)]:
            expected[name+'_'+state]=size,border
    expected['panel']=(384,288),(24,)*4
    for name in build.PIECES:expected['piece_'+name]=(192,192),(0,)*4
    for name in build.MATERIALS:expected['material_'+name]=(144,144),(0,)*4
    for name in build.TOOLS:expected['tool_'+name]=(128,128),(0,)*4
    for name in ('track','safe_fill','risk_fill'):expected[name]=(256,32),(12,8,12,8)
    expected['pick_zone']=(96,40),(0,)*4
    expected['pick_marker']=(24,80),(0,)*4
    return expected


def assets():
    expected=expected_assets();paths={p.stem:p for p in build.ART.glob('*.png')}
    assert paths.keys()==expected.keys(), (paths.keys()-expected.keys(),expected.keys()-paths.keys())
    assert len(list(build.ART.glob('*.png.meta')))==len(expected)
    art={};digests=set()
    for name,path in paths.items():
        size,border=expected[name]
        with Image.open(path) as image:image.verify()
        with Image.open(path) as image:
            assert image.mode=='RGBA' and image.size==size,name
            alpha=image.getchannel('A');low,high=alpha.getextrema()
            assert high>=180 and (low==0 or name=='pick_zone'),name
            if name.startswith(('tool_','piece_','material_')):
                x0,y0,x1,y1=alpha.getbbox()
                assert 0<=x0<x1<=size[0] and 0<=y0<y1<=size[1],name
                small=alpha.resize((32,32),build.concept.RESAMPLE.LANCZOS)
                assert sum(a>127 for a in small.getdata())>=25,name
            digest=hashlib.sha256(image.tobytes()).hexdigest()
            assert digest not in digests,name
            digests.add(digest);art[name]=image.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert 'guid: '+build.resources.guid('Construction/'+path.name) in meta,name
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('textureCompression',0),
                          ('filterMode',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
    for name,size in PREVIEWS.items():
        with Image.open(build.concept.OUTPUT/name) as image:
            assert image.mode=='RGB' and image.size==size,name
            image.verify()
    return art,sum(p.stat().st_size for p in paths.values()),sum(w*h*4 for (w,h),_ in expected.values())


def contrast(art):
    ratios=[]
    for family,state in itertools.product(('card','command','dial'),build.STATES):
        colors=[build.concept.DISABLED if state=='disabled' else build.concept.AMBER if state=='active' else build.concept.TEXT]
        if family!='dial':colors.extend((build.concept.MUTED,build.READY,build.MISSING))
        image=art[family+'_'+state]
        # Sample title and detail areas, both on dark ground and a bright sky.
        for fg,py,sky in itertools.product(colors,(.32,.68),((245,245,245),(123,139,112),(15,29,30))):
            pixel=image.getpixel((image.width//2,round(image.height*py)))
            alpha=pixel[3]/255;ground=tuple(alpha*v+(1-alpha)*g for v,g in zip(pixel[:3],sky))
            ratio=(luminance(build.concept.rgb(fg))+.05)/(luminance(ground)+.05)
            assert ratio>=(3 if state=='disabled' and fg==build.concept.DISABLED else 4.5),(family,state,fg,ratio)
            ratios.append(ratio)
    return len(ratios),min(ratios),max(ratios)


def layouts():
    r=build.craft.region;checks=cases=phase_checks=0
    for safe in [(0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
                 (80,20,1120,700),(160,40,1780,850),(0,0,1024,768),(48,24,320,568)]:
        def parent_check(parent,child):
            nonlocal checks
            assert contains(parent,child),(parent,child);checks+=1
        def group(parent,rects):
            nonlocal checks
            for i,rect in enumerate(rects):
                parent_check(parent,rect)
                for other in rects[:i]:
                    assert not overlap(rect,other),(rect,other);checks+=1
        left=r(safe,.515,.203,.182,.414);right=r(safe,.789,.203,.201,.414)
        target=r(safe,.018,.521,.205,.058);pickup=r(safe,.701,.519,.083,.076)
        switch=r(safe,.765,.211,.223,.09)
        left_rows=[r(safe,.522,.251+i*.072,.168,.069) for i in range(5)]
        right_rows=[r(safe,.796,.251+i*.072,.187,.069) for i in range(5)]
        group(safe,[left,right,target,pickup]);group(safe,[switch,target,pickup])
        group(left,left_rows);group(right,right_rows)
        for row in left_rows+right_rows+[target,switch]:
            for scale,command,meter in itertools.product((.92,.96,1),(False,True),(False,True)):
                visual=r(row,(1-scale)/2,(1-scale)/2,scale,scale);x,y,w,h=visual
                parent_check(row,visual)
                size=min(h*.84,w*.22);pad=min(h*.08,w*.04)
                pic=(x+pad,y+(h-size)/2,size,size)
                content=(x+size+2*pad,y,w-size-3*pad,h)
                group(visual,[pic,content]);group(content,[r(content,0,.05,1,.43),r(content,0,.49,1,.27 if meter else .42)]+([r(content,0,.80,.98,.10)] if meter else []))
                if command:parent_check(pic,r(pic,.21,.21,.58,.58))
                if meter:
                    track=r(content,0,.80,.98,.10)
                    for fraction in (.01,.35,.68,1):parent_check(track,r(track,.015,.10,.97*fraction,.80))
        row=right_rows[1];bar=r(row,.04,.18,.92,.64);parent_check(row,bar)
        x,y,w,h=bar
        for center,width in itertools.product((.15,.45,.75),(.20,.14,.10)):
            zone=r(bar,center-width/2,0,width,1);parent_check(bar,zone)
            assert abs((zone[0]-x)/w-(center-width/2))<1e-8
            assert abs(zone[2]/w-width)<1e-8
            for phase in [i/100 for i in range(101)]+[center-width/2,center,center+width/2]:
                marker=min(w,max(2,w*.027));mx=min(max(x+phase*w-marker/2,x),x+w-marker)
                parent_check(row,(mx,y-h*.12,marker,h*1.24))
                if marker/2/w<=phase<=1-marker/2/w:
                    assert abs((mx+marker/2-x)/w-phase)<1e-8
                    # The indicator center and original success interval coincide.
                    if abs(abs(phase-center)-width/2)>1e-8:
                        assert (zone[0]<mx+marker/2<zone[0]+zone[2])==(abs(phase-center)<width/2)
                phase_checks+=1
        cases+=1
    return cases,checks,phase_checks


def integration():
    art=(SCRIPTS/'UI/IslandArt.cs').read_text()
    enums=[s.strip() for s in re.search(r'enum ArtSurface \{(.*?)\}',art,re.S).group(1).split(',')]
    paths=re.findall(r'"([^\"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',art,re.S).group(1))
    assert len(enums)==len(paths)
    families=[(symbol,path) for symbol,path in zip(enums,paths) if path.startswith('Construction/')]
    assert len(families)==7
    for symbol,path in families:
        states=build.STATES if enums.index(symbol)<enums.index('Panel') else ('',)
        for state in states:assert (build.concept.ART/(path+('_'+state if state else '')+'.png')).exists()
    builder=(SCRIPTS/'Player/HouseBuilder.cs').read_text();player=(SCRIPTS/'Player/PlayerInventory.cs').read_text()
    for fragment in ('ConstructionArtwork.Piece(i)','ConstructionArtwork.Material(piece.Tier)','ConstructionArtwork.Command(rect, title, detail, icon',
                     'HudArtwork.Placement(PlaceRect, RotateRect, CanConfirm)', 'Placing && RotateRect.Contains(p)','conditionMotion.Sample(piece, piece.Tier, fraction, Time.unscaledTime)',
                     'constructionLeft.Sample(2, layout.LeftPanel, now)','MaintenanceBlockReason(piece, action, allowed)',
                     'MaintenancePrice(piece, action)','Placing && PlaceRect.Contains(p)',
                     'Placing && valid && preview && preview.activeSelf', 'if (confirm && CanConfirm) Place();'):
        assert fragment in builder,fragment
    for fragment in ('ConstructionArtwork.Picking(layout.Right(1), pickingZone, width, PickPhase)', 'ConstructionArtwork.Command(PickRect',
                     'ConstructionArtwork.Command(LockRect','ConstructionArtwork.Command(LockUpgradeRect','ConstructionArtwork.Command(layout.Right(3)',
                     'LockPrimary(root, manageable, out string title, out string detail)','LockUpgradeAvailable(root, manageable, out detail)',
                     'Mathf.Abs(PickPhase-pickingZone) <= width*.5f','LockUpgradeRect.Contains(point) && LockUpgradeAvailable(root, manageable, out _)'):
        assert fragment in player,fragment
    source=(SCRIPTS/'UI/ConstructionArtwork.cs').read_text()
    for fragment in ('center - width * .5f','Time.unscaledTime','IslandMotion.Animate','meter = default'):
        assert fragment in source or fragment in builder,fragment
    used=set(re.findall(r'"((?:tool_|piece_|material_)[a-z_]+)"',builder+player+source))
    assert used==set(name for name in expected_assets() if name.startswith(('tool_','piece_','material_'))),used
    return len(families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-construction-') as tmp:
        root=Path(tmp);output=root/'Construction';previews=root/'previews'
        subprocess.run(['python3',str(Path(build.__file__)),'--assets',str(output),'--previews',str(previews)],check=True)
        pairs=[(p,build.ART/p.name) for p in output.iterdir()]+[(root/'Construction.meta',build.ART.with_suffix('.meta'))]
        pairs.extend((previews/name,build.concept.OUTPUT/name) for name in PREVIEWS)
        for generated,committed in pairs:assert generated.read_bytes()==committed.read_bytes(),generated.name
        return len(pairs)


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--reproduce',action='store_true');args=parser.parse_args()
    art,size,memory=assets();samples,low,high=contrast(art);cases,checks,phases=layouts();families=integration()
    print(f'{len(art)} PNG, {size} байт на диске, {memory} байт RGBA; {families} семейств; '
          f'{samples} выборок контраста {low:.2f}–{high:.2f}:1; {cases} раскладок, {checks} проверок геометрии, '
          f'{phases} проверок фазы замка; {verify_project_guids()} GUID Unity.')
    if args.reproduce:print(f'{reproduce()} файлов повторной генерации совпали побайтно.')

if __name__=='__main__':main()
