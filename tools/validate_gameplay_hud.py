#!/usr/bin/env python3
"""D07 static artwork, import, contrast, layout and integration checks."""
import argparse
import hashlib
import math
import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

import author_gameplay_hud as hud
from validate_ui_resources import verify_project_guids

ROOT = hud.concept.ROOT
SCRIPTS = ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS = {'21-gameplay-hud.png': (1600,900), '22-hud-components.png': (1600,1220), '23-hud-mirrored.png': (1200,540)}


def expected_assets():
    assets = {}
    for state in hud.STATES:
        for family in ('action','stick_track','stick_knob'):
            assets[f'{family}_{state}'] = (256,256),(0,)*4
        assets[f'nav_{state}'] = (384,96),(24,)*4
        assets[f'slot_{state}'] = (160,160),(24,)*4
    assets.update({'panel': ((384,256),(24,)*4), 'hint': ((320,96),(24,)*4)})
    for name in ('track',*hud.VITALS):
        assets[name] = (192,32),(12,8,12,8)
    for name in (*hud.ICONS,'reticle'):
        assets['hud_'+name] = (128,128),(0,)*4
    return assets


def assets():
    expected = expected_assets()
    paths = {p.stem:p for p in hud.HUD.glob('*.png')}
    assert paths.keys()==expected.keys(), (paths.keys()-expected.keys(),expected.keys()-paths.keys())
    assert len(list(hud.HUD.glob('*.png.meta')))==len(expected)
    art, digests = {}, set()
    for name,path in paths.items():
        size,border=expected[name]
        with Image.open(path) as im:
            im.verify()
        with Image.open(path) as im:
            assert im.mode=='RGBA' and im.size==size, name
            a=im.getchannel('A')
            assert a.getextrema()[0]==0 and a.getextrema()[1]>=180,name
            assert a.getpixel((0,0))==0,name
            if name.startswith('hud_'):
                x0,y0,x1,y1=a.getbbox()
                assert 0<x0<x1<128 and 0<y0<y1<128,name
                assert sum(v>100 for v in a.resize((24,24),hud.SAMPLE).getdata())>=12,name
            digest=hashlib.sha256(im.tobytes()).hexdigest()
            assert digest not in digests,name
            digests.add(digest)
            art[name]=im.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert f'guid: {hud.resources.guid("Hud/"+path.name)}' in meta,name
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('textureCompression',0),
                          ('filterMode',1),('sRGBTexture',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M), (name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
        assert all(int(limit)>=max(size) for limit in re.findall(r'maxTextureSize: (\d+)',meta)),name
    assert 'folderAsset: yes' in hud.HUD.with_suffix('.meta').read_text()
    for name,size in PREVIEWS.items():
        with Image.open(hud.concept.OUTPUT/name) as image:
            assert image.mode=='RGB' and image.size==size,name
            image.verify()
    return art,sum(p.stat().st_size for p in paths.values()),sum(w*h*4 for (w,h),_ in expected.values())


def luminance(color):
    def linear(channel):
        value=channel/255
        return value/12.92 if value<=.04045 else ((value+.055)/1.055)**2.4
    return sum(weight*linear(channel) for weight,channel in zip((.2126,.7152,.0722),color))


def contrast(art):
    ratios=[]
    for family in ('action','nav','slot'):
        for state in hud.STATES:
            im=art[f'{family}_{state}']
            pixel=im.getpixel((im.width//2,round(im.height*(.72 if family=='action' else .5))))
            text=hud.concept.rgb(hud.concept.DISABLED if state=='disabled' else hud.concept.AMBER if state=='active' else hud.concept.TEXT)
            for background in ((245,245,245),(123,139,112),(15,29,30)):
                a=pixel[3]/255
                ground=tuple(a*v+(1-a)*g for v,g in zip(pixel[:3],background))
                ratio=(luminance(text)+.05)/(luminance(ground)+.05)
                assert ratio >= (3 if state=='disabled' else 4.5),(family,state,ratio)
                ratios.append(ratio)
    # The neutral joystick's middle and action face let the world show through.
    assert 60<=art['stick_track_normal'].getpixel((128,128))[3]<180
    assert art['action_normal'].getpixel((128,180))[3]<230
    return len(ratios),min(ratios),max(ratios)


def contains(outer,inner):
    x,y,w,h=outer; a,b,c,d=inner
    return c>0 and d>0 and a>=x-1e-6 and b>=y-1e-6 and a+c<=x+w+1e-6 and b+d<=y+h+1e-6


def overlap(first,second):
    x,y,w,h=first; a,b,c,d=second
    return min(x+w,a+c)-max(x,a)>1e-6 and min(y+h,b+d)-max(y,b)>1e-6


def layout():
    checks=cases=0
    source=(SCRIPTS/'UI/GameplayHud.cs').read_text()
    devices=source.split('private static Rect[] ControlSafeAreas() => new[]',1)[1].split('};',1)[0]
    areas=[tuple(map(float,args.replace('f','').split(',')))
           for args in re.findall(r'new Rect\(([^)]+)\)',devices)]
    assert len(areas)>=23
    mobile=(SCRIPTS/'Player/MobileControls.cs').read_text()
    offsets=re.findall(r'(Attack|Rotate|Jump|Sprint) = Around\(new Vector2\(edge \+ inward \* (\.[0-9]+)f, safe.yMin \+ unit \* (\.[0-9]+)f\)',mobile)
    assert {row[0] for row in offsets}=={'Attack','Rotate','Jump','Sprint'}
    areas.extend([(0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
                  (80,20,1120,700),(160,40,1780,850),(0,0,944,555),(44,16,1112,508)])
    for sx,sy,sw,sh in areas:
        unit=min(sh,sw*.75);gap=unit*.012;radius=min(unit*.115,sw*.14,sh*.18);envelope=radius*1.4+unit*.014
        safe=(sx,sy,sw,sh);th=unit*.082
        panel=(sx+gap,sy+2*gap+th,min(sw*.32,unit*.356),unit*.219)
        nav=[(sx+sw-(i+1)*(th+gap),sy+gap,th,th) for i in range(6)]
        half=min(unit*.295,nav[-1][0]-gap-sx-sw*.5)
        compass=(sx+sw*.5-half,sy+gap,half*2,unit*.067)
        compact=(sx+gap,sy+gap,min(sw*.303,unit*.47),unit*.073)
        mini=(sx+gap,sy+2*gap+unit*.073,unit*.151,unit*.151)
        switch=(sx+.765*sw,sy+.211*sh,.223*sw,.09*sh)
        cell=min(unit*.097,(sw-2*unit*.416-5*gap)/6)
        width=6*cell+5*gap;x=sx+(sw-width)/2;y=sy+sh-gap-cell
        label=(x,y-gap-unit*.047,width,unit*.047)
        queue=(x,label[1]-gap-unit*.052,width,unit*.052)
        for mirrored in (False,True):
            for scale in (.75,1,1.4):
                cases+=1
                primary=min(unit*.166,52);small=min(unit*.138,44)
                sizes={'Attack':max(primary,unit*.135*scale),'Jump':max(primary,unit*.106*scale),
                       'Rotate':max(small,unit*.097*scale),'Sprint':max(small,unit*.097*scale)}
                actions=[]
                for name,inset,elevation in offsets:
                    size=sizes[name]
                    cx=sx+unit*float(inset) if mirrored else sx+sw-unit*float(inset)
                    cy=sy+sh-unit*float(elevation)
                    actions.append((cx-size*.5,cy-size*.5,size,size))
                home=(sx+sw-unit*.23 if mirrored else sx+unit*.23,sy+sh-envelope-unit*.018)
                zone=(home[0]-envelope,home[1]-envelope,2*envelope,2*envelope)
                joystick_radius=radius*scale
                # Both the floating base and the return animation stay in the reserved thumb area.
                for dx in (-1,0,1):
                    for dy in (-1,0,1):
                        start=(home[0]+dx*(envelope-joystick_radius),home[1]+dy*(envelope-joystick_radius))
                        for t in (0,.25,.5,.75,1):
                            cx=home[0]+(start[0]-home[0])*t; cy=home[1]+(start[1]-home[1])*t
                            track=(cx-joystick_radius,cy-joystick_radius,2*joystick_radius,2*joystick_radius)
                            assert contains(zone,track); checks+=1
                            for angle in range(0,360,45):
                                kr=joystick_radius*.385
                                kx=cx+math.cos(math.radians(angle))*joystick_radius*.615*t
                                ky=cy+math.sin(math.radians(angle))*joystick_radius*.615*t
                                assert contains(track,(kx-kr,ky-kr,kr*2,kr*2)); checks+=1
                slots=[(x+i*(cell+gap),y,cell,cell) for i in range(6)]
                active=actions+slots+nav+[zone,compact,compass,mini,queue,label,switch]
                for i,rect in enumerate(active):
                    for other in active[:i]:
                        assert not overlap(rect,other),(safe,scale,mirrored,rect,other); checks+=1
                    a,b,w,h=rect
                    for factor in (.92,.96,1):
                        assert contains(rect,(a+w*(1-factor)/2,b+h*(1-factor)/2,w*factor,h*factor)); checks+=1
                    assert contains(safe,rect); checks+=1
                for control in actions+[zone]:
                    for other in slots+[panel,compact]+nav:
                        assert not overlap(control,other),(safe,control,other); checks+=1
                for p,small in [(panel,False),(compact,True)]:
                    a,b,w,h=p; pad=h*.10 if small else max(gap*.95,h*.065)
                    for i in range(4 if small else 6):
                        if small:
                            row=(a+pad+(w-2*pad)*i/4,b+pad*.25,(w-2*pad)/4,h-pad*.5)
                        else:
                            rh=(h-2*pad)/6; row=(a+pad,b+pad+rh*i,w-2*pad,rh)
                        assert contains(p,row); checks+=1
                        if i>=4: continue
                        rx,ry,rw,rh=row
                        if small:
                            z=min(rh*.57,rw*.30)
                            labels=[(rx+2,ry+(rh*.77-z)/2,z,z),(rx+2+z,ry,rw-4-z,rh*.77)]
                            bar=(rx+2,ry+rh*.81,rw-4,rh*.10)
                        else:
                            z=rh*.81;labels=[(rx,ry+(rh-z)/2,z,z),(rx+rw*.80,ry,rw*.20,rh)]
                            bar=(rx+z+rh*.22,ry+rh*.385,max(1,rw*.80-z-rh*.34),rh*.23)
                        for j,rect in enumerate(labels+[bar]):
                            assert contains(row,rect),(safe,row,rect); checks+=1
                            for other in (labels+[bar])[:j]:
                                assert not overlap(rect,other); checks+=1
    return cases,checks


def integration():
    art=(SCRIPTS/'UI/IslandArt.cs').read_text()
    families=re.findall(r'"Hud/([^"\n]+)"',art.split('private static readonly string[] Suffixes')[0])
    assert len(families)==12 and 'MakeSurface(surface, (ArtState)index)' in art and 'case ArtSurface.HudNav:' in art
    assert 'Glyph(name, "Hud/", "IslandUI/", "hud_")' in art
    controls=(SCRIPTS/'Player/MobileControls.cs').read_text()
    assert 'HudArtwork.Joystick(' in controls and 'HudArtwork.Action(' in controls and 'IslandArt.Cooldown(attack, cooldown)' in controls
    assert 'player.SetMove(movement);' in controls and 'paintedMovement' not in controls.split('private void Update()')[1].split('private void OnGUI()')[0]
    for filename,fragments in {
        'SurvivalVitals.cs': ['HudArtwork.VitalRow(', 'displayVitals[(int)fill - (int)ArtSurface.HudHealth].Sample(fraction, Time.unscaledTime)', 'HudArtwork.Metric('],
        'ResourceGatherer.cs': ['Vector2 center = view.pixelRect.center;', 'HudArtwork.Reticle(', 'HudArtwork.TargetHint('],
        'PlayerInventory.Visual.cs': ['HudArtwork.Slot(', 'InventoryArtwork.ItemContent('],
        'PlayerInventory.cs': ['HudArtwork.ContextAction(PickupRect', 'StationArtwork.Command(StorageOpenRect'],
        'SandboxNetwork.cs': ['IslandArt.DrawStill(panel, ArtSurface.HudPanel)', 'GameplayHud.Tab(mapButton, mapTitle, mapOpen, "map")'],
    }.items():
        source=(SCRIPTS/'Player'/filename).read_text()
        for fragment in fragments: assert fragment in source,(filename,fragment)
    # The slot durability/amount rendering consolidated into InventoryArtwork.ItemContent
    # (R30); the progress bar is now drawn from the shared component, not inline.
    inventory_art=(SCRIPTS/'UI/InventoryArtwork.cs').read_text()
    assert 'HudArtwork.Progress(' in inventory_art, 'InventoryArtwork.cs'
    assert 'Amount(' in inventory_art, 'InventoryArtwork.cs'
    return len(families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-hud-') as tmp:
        root=Path(tmp); output=root/'Hud'; previews=root/'previews'
        subprocess.run(['python3',str(Path(hud.__file__)), '--output',str(output),'--previews',str(previews)],check=True)
        pairs=[(p,hud.HUD/p.name) for p in output.iterdir()]+[(root/'Hud.meta',hud.HUD.with_suffix('.meta'))]
        pairs.extend((previews/name,hud.concept.OUTPUT/name) for name in PREVIEWS)
        for first,second in pairs:
            assert first.read_bytes()==second.read_bytes(),first.name
        return len(pairs)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--reproduce',action='store_true')
    args=parser.parse_args()
    art,png_bytes,rgba_bytes=assets()
    samples,minimum,maximum=contrast(art)
    cases,checks=layout()
    families=integration()
    print(f'{len(art)} PNG, {families} семейств, {len(PREVIEWS)} листа, {png_bytes} байт PNG, {rgba_bytes} теоретических байт RGBA32.')
    print(f'{samples} выборок контраста: {minimum:.2f}–{maximum:.2f}:1, {cases} раскладок, {checks} проверок геометрии, {verify_project_guids()} уникальных GUID.')
    if args.reproduce: print(f'{reproduce()} файлов повторной генерации совпали побайтно.')


if __name__=='__main__':
    main()
