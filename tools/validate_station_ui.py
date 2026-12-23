#!/usr/bin/env python3
"""Verify D11 sprites, visual geometry and reproducible previews without Unity."""
import argparse
import hashlib
import itertools
from pathlib import Path
import re
import subprocess
import tempfile

from PIL import Image

import author_station_ui as station
from validate_gameplay_hud import luminance
from validate_inventory_ui import contains, overlap
from validate_ui_resources import verify_project_guids

ROOT=station.concept.ROOT
SCRIPTS=ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS={'34-station-storage.png':(1600,900),'35-station-research.png':(1600,900),
          '36-station-components.png':(1600,1020)}
SAFE_AREAS=((0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
            (80,20,1120,700),(160,40,1780,850),(0,0,1024,768),(48,24,320,568))


def assets():
    expected={}
    for state in station.STATES:
        for name,size,border in (('card',(320,192),(24,)*4),('command',(320,96),(24,)*4),('dial',(144,144),(0,)*4)):
            expected[name+'_'+state]=size,border
    expected['panel']=(320,288),(24,)*4
    for name in ('track','fill','blocked_fill'):
        expected[name]=(256,32),(12,8,12,8)
    for name in station.GLYPHS:
        expected['station_'+name]=(128,128),(0,)*4
    paths={p.stem:p for p in station.ART.glob('*.png')}
    assert paths.keys()==expected.keys()
    assert len(list(station.ART.glob('*.png.meta')))==len(expected)
    art={}; hashes=set()
    for name,path in paths.items():
        size,border=expected[name]
        with Image.open(path) as im: im.verify()
        with Image.open(path) as im:
            assert im.mode=='RGBA' and im.size==size,name
            low,high=im.getchannel('A').getextrema()
            assert low==0 and high>=180,name
            digest=hashlib.sha256(im.tobytes()).hexdigest()
            assert digest not in hashes,name
            hashes.add(digest);art[name]=im.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert 'guid: '+station.resources.guid('Stations/'+path.name) in meta
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('filterMode',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
    for name,size in PREVIEWS.items():
        with Image.open(station.concept.OUTPUT/name) as im:
            assert im.mode=='RGB' and im.size==size
            im.verify()
    return art,sum(p.stat().st_size for p in paths.values()),sum(w*h*4 for (w,h),_ in expected.values())


def contrast(art):
    ratios=[]
    for family,state in itertools.product(('card','command','dial'),station.STATES):
        fg=station.concept.DISABLED if state=='disabled' else station.concept.AMBER if state=='active' else station.concept.TEXT
        im=art[family+'_'+state]
        for x,y,sky in itertools.product((.34,.66),(.32,.68),((245,245,245),(123,139,112),(15,29,30))):
            pixel=im.getpixel((round(im.width*x),round(im.height*y)))
            alpha=pixel[3]/255
            ground=tuple(alpha*v+(1-alpha)*g for v,g in zip(pixel[:3],sky))
            ratio=(luminance(station.concept.rgb(fg))+.05)/(luminance(ground)+.05)
            assert ratio >= (3 if state=='disabled' else 4.5),(family,state,ratio)
            ratios.append(ratio)
    return len(ratios),min(ratios),max(ratios)


def layouts():
    region=station.craft.region
    checks=0
    def group(parent,rects):
        nonlocal checks
        for i,rect in enumerate(rects):
            assert contains(parent,rect),(parent,rect)
            checks+=1
            for other in rects[:i]:
                assert not overlap(rect,other),(rect,other)
                checks+=1
    def command(rect):
        for scale in (.92,.96,1):
            v=region(rect,(1-scale)/2,(1-scale)/2,scale,scale)
            x,y,w,h=v;size=min(h*.84,w*.22);pad=h*.08
            group(v,[(x+pad,y+(h-size)/2,size,size),(x+size+2*pad,y,w-size-3*pad,h)])
    def meter(rect):
        for i in range(1,101):
            group(rect,[region(rect,.018,.13,.964*i/100,.74)])
    for safe in SAFE_AREAS:
        sx,sy,sw,sh=safe
        u=min(sh,sw*.75);gap=u*.012;top=sy+2*gap+u*.085
        available=sy+sh-gap-top
        cell=min((sw-2*gap)/12.8,available/7.9);g=cell*.08
        side=(sx+(sw-12.8*cell)/2+8.8*cell,top+(available-7.9*cell)/2,4*cell,7*cell)
        def row(cy,ch,col=0,cols=1):
            return side[0]+side[2]*col/cols+g/2,side[1]+cy*cell,side[2]/cols-g,ch*cell
        title=row(0,.58)
        group(title,[region(title,0,0,.73,1),region(title,.75,0,.25,1)])
        capacity=region(title,.75,0,.25,1)
        group(capacity,[region(capacity,.04,.02,.92,.55),region(capacity,.08,.70,.84,.20)])
        meter(region(capacity,.08,.70,.84,.20))
        for count in (4,12,20,30,48):
            for page in range((count+11)//12):
                slots=[row(1.48+i//2*1.42,1.31,i%2,2) if count==4 else row(1.48+i//4,.92,i%4,4)
                       for i in range(min(12,count-page*12))]
                name=row(.68,.66,0,3)
                field=(name[0],name[1],side[2]*2/3-g,name[3])
                controls=[title,field,row(.68,.66,2,3),row(5.36,.72),row(6.16,.72)]
                if count==4:
                    controls.extend([row(4.28,.29),row(4.6,.66)])
                    for slot in slots:
                        for scale in (.92,1):
                            v=region(slot,(1-scale)/2,(1-scale)/2,scale,scale)
                            header=region(v,.06,.035,.88,.22);tile=region(v,.07,.28,.86,.68)
                            group(v,[header,tile])
                            x,y,w,h=tile;size=min(w,h)*.46
                            group(tile,[(x+(w-size)/2,y+h*.05,size,size),region(tile,.04,.59,.92,.35)])
                else:
                    controls.extend(row(4.6,.66,i,3) for i in range(3))
                group(side,controls+slots)
                for rect in (row(.68,.66,2,3),row(5.36,.72),row(6.16,.72),row(4.6,.66)):
                    command(rect)
                status=row(6.16,.72)
                group(status,[region(status,.04,.03,.92,.60),region(status,.04,.72,.92,.19)])
                meter(region(status,.04,.72,.92,.19))
        for i in range(3):
            rect=region(safe,.025+i*.32,.305,.31,.40)
            for scale in (.92,1):
                v=region(rect,(1-scale)/2,(1-scale)/2,scale,scale)
                group(v,[region(v,.05,.045,.9,.13),region(v,.16,.20,.68,.44),region(v,.04,.65,.92,.15),region(v,.06,.83,.88,.125)])
        for rect in [region(safe,.30,.83,.40,.135),region(safe,.34,.395,.157,.08),region(safe,.503,.395,.157,.08),
                     region(safe,.35,.29,.30,.09),region(safe,.025+2*.16,.12,.15,.085)]:
            command(rect)
    return len(SAFE_AREAS),checks


def integration():
    source=(SCRIPTS/'UI/IslandArt.cs').read_text()
    enums=[s.strip() for s in re.search(r'enum ArtSurface \{(.*?)\}',source,re.S).group(1).split(',')]
    paths=re.findall(r'"([^"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',source,re.S).group(1))
    assert len(enums)==len(paths)
    families=[(symbol,path) for symbol,path in zip(enums,paths) if path.startswith('Stations/')]
    assert len(families)==7
    for symbol,path in families:
        states=station.STATES if enums.index(symbol)<enums.index('Panel') else ('',)
        for state in states:
            assert (station.concept.ART/(path+('_'+state if state else '')+'.png')).exists()
    storage=(SCRIPTS/'Player/PlayerInventory.Storage.cs').read_text()
    research=(SCRIPTS/'Player/PlayerInventory.ResearchUI.cs').read_text()
    player=(SCRIPTS/'Player/PlayerInventory.cs').read_text()
    ui=(SCRIPTS/'UI/StationArtwork.cs').read_text()
    for body,fragments in [(storage,('StationArtwork.FurnaceBay(', 'StationArtwork.Capacity(', 'StationArtwork.Status(', 'StorageCommandState(', 'StorageDestinationCompatible(storage, i, furnace)', 'furnaceProgressMotion.Sample(state', 'DrawContainerNameField()')),
                           (research,('StationArtwork.ResearchCard(', 'ResearchBlockReason(recipe)', 'StationArtwork.Command(layout.ResearchConfirm', 'StationArtwork.Heading(layout.Station', 'SelectCraftCategory(2)',
                                      'ResearchEntry => CraftPanel.StationEntry(true, NearStation(forgeStations))',
                                      'ForgeEntry => CraftPanel.StationEntry(false, NearStation(researchStations))')),
                           (player,('StationArtwork.Command(forgeEntry','StationArtwork.Command(researchEntry',
                                    'CraftPanel.StationEntry(true, nearForge)', 'CraftPanel.StationEntry(false, nearResearch)',
                                    'StationArtwork.Command(StorageOpenRect','TryClaimReadout(core, stock', 'ConstructionArtwork.Command(StationRect')),
                           (ui,('IslandMotion.Animate','ArtSurface.StationFill','meter = default','target < previousTarget'))]:
        for fragment in fragments: assert fragment in body,fragment
    return len(families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-stations-') as tmp:
        root=Path(tmp);output=root/'Stations';previews=root/'previews'
        subprocess.run(['python3',str(Path(station.__file__)),'--assets',str(output),'--previews',str(previews)],check=True)
        pairs=[(p,station.ART/p.name) for p in output.iterdir()]+[(root/'Stations.meta',station.ART.with_suffix('.meta'))]
        pairs.extend((previews/name,station.concept.OUTPUT/name) for name in PREVIEWS)
        for generated,committed in pairs:
            assert generated.read_bytes()==committed.read_bytes(),generated.name
        return len(pairs)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--reproduce',action='store_true')
    args=parser.parse_args()
    art,png,rgba=assets()
    print(f'{len(art)} PNG, {png} bytes on disk, {rgba} bytes RGBA; {verify_project_guids()} project GUIDs')
    print('contrast samples/min/max:',contrast(art))
    print('safe areas/geometry checks:',layouts())
    print('integrated families:',integration())
    if args.reproduce:
        print('reproduced files:',reproduce())


if __name__=='__main__':
    main()
