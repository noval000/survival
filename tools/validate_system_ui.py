#!/usr/bin/env python3
"""D12 resource, Safe Area, integration and deterministic generation checks."""
import argparse
import hashlib
import itertools
from pathlib import Path
import re
import subprocess
import tempfile

from PIL import Image

import author_system_ui as ui
from validate_gameplay_hud import luminance
from validate_inventory_ui import contains, overlap
from validate_ui_resources import verify_project_guids

ROOT=ui.concept.ROOT
SCRIPTS=ROOT/'IslandSurvival/Assets/_Game/Scripts'
PREVIEWS={'37-system-settings.png':(1600,900),'38-system-dialogs.png':(1600,900),
          '39-system-components.png':(1600,1120),'40-menu-settings.png':(1600,900)}
SAFE=((0,0,480,240),(0,0,568,320),(40,12,844,366),(80,40,2300,1060),
      (80,20,1120,700),(160,40,1780,850),(0,0,1024,768),(48,24,320,568))


def assets():
    expected={}
    for state in ui.STATES:
        expected['command_'+state]=(320,96),(24,)*4
        expected['dial_'+state]=(144,144),(0,)*4
    expected['panel']=(320,256),(24,)*4
    for tone in ui.TONES:
        expected['notice_'+tone]=(320,112),(24,)*4
    for name in ('track','fill'):
        expected[name]=(256,32),(12,8,12,8)
    for name in ui.GLYPHS:
        expected['system_'+name]=(128,128),(0,)*4
    expected['compass']=(256,256),(0,)*4
    paths={p.stem:p for p in ui.ART.glob('*.png')}
    assert paths.keys()==expected.keys()
    assert len(list(ui.ART.glob('*.png.meta')))==len(expected)
    art={}; digests=set()
    for name,path in paths.items():
        size,border=expected[name]
        with Image.open(path) as im: im.verify()
        with Image.open(path) as im:
            assert im.mode=='RGBA' and im.size==size,name
            low,high=im.getchannel('A').getextrema()
            assert low==0 and high>=180,name
            digest=hashlib.sha256(im.tobytes()).hexdigest()
            assert digest not in digests,name
            digests.add(digest);art[name]=im.copy()
        meta=path.with_suffix('.png.meta').read_text()
        assert 'guid: '+ui.resources.guid('SystemUI/'+path.name) in meta
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('alphaIsTransparency',1),('filterMode',1),('nPOTScale',0),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        l,b,r,t=border
        assert f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}' in meta,name
    for name,size in PREVIEWS.items():
        with Image.open(ui.concept.OUTPUT/name) as im:
            assert im.mode=='RGB' and im.size==size
            im.verify()
    return art,sum(p.stat().st_size for p in paths.values()),sum(w*h*4 for (w,h),_ in expected.values())


def contrast(art):
    ratios=[]
    def check(name,color,minimum,grounds):
        im=art[name]
        for x,y,sky in itertools.product((.34,.66),(.32,.68),grounds):
            pixel=im.getpixel((round(im.width*x),round(im.height*y)))
            alpha=pixel[3]/255
            ground=tuple(alpha*v+(1-alpha)*g for v,g in zip(pixel[:3],sky))
            ratio=(luminance(ui.concept.rgb(color))+.05)/(luminance(ground)+.05)
            assert ratio>=minimum,(name,color,ratio)
            ratios.append(ratio)
    scenery=((245,245,245),(123,139,112),(15,29,30))
    for state in ui.STATES:
        color=ui.concept.DISABLED if state=='disabled' else ui.concept.AMBER if state=='active' else ui.concept.TEXT
        check('command_'+state,color,3 if state=='disabled' else 4.5,scenery)
        # Instrument knobs and glyph beds sit on the dark panel or command face.
        check('dial_'+state,color,3 if state=='disabled' else 4.5,((27,40,37),(50,59,48)))
    for tone,palette in ui.TONES.items():
        check('notice_'+tone,palette[3],4.5,scenery)
        check('notice_'+tone,ui.concept.TEXT,4.5,scenery)
    return len(ratios),min(ratios),max(ratios)


def layouts():
    checks=0
    def group(parent,rects):
        nonlocal checks
        for i,rect in enumerate(rects):
            assert contains(parent,rect),(parent,rect)
            assert min(rect[2:])>0,rect
            checks+=1
            for other in rects[:i]:
                assert not overlap(rect,other),(rect,other)
                checks+=1
    def region(p,x,y,w,h):
        return p[0]+x*p[2],p[1]+y*p[3],p[2]*w,p[3]*h
    def hit(rect):
        assert min(rect[2:])>=48-1e-5,rect
    for safe in SAFE:
        sx,sy,sw,sh=safe
        wide=sw>=sh
        pw=min(sw*.94,sh*1.65) if wide else min(max(320,sh*.76),sw)
        ph=sh*(.9 if wide else .8)
        px,py=sx+(sw-pw)/2,sy+(sh-ph)/2
        panel=(px,py,pw,ph)
        group(safe,[panel])
        h=min(88,max(48,sh*.075));pad=min(24,max(8,ph*.035))
        x,y,w=px+pad,py+pad,pw-2*pad
        header=(x,y,w,h);body=(x,y+h+pad,w,ph-h-3*pad)
        resume=region(header,.53,0,.47,1)
        group(panel,[header,body]);group(header,[region(header,0,0,.50,1),resume]);hit(resume)
        bottom=py+ph-pad-h
        notice=(x,y+h+pad,w,bottom-pad-y-h-pad)
        cancel=(x,bottom,(w-pad)/2,h)
        exit=(x+(w+pad)/2,bottom,(w-pad)/2,h)
        group(panel,[header,notice,cancel,exit]);hit(cancel);hit(exit)
        cw=(body[2]-30)/2 if body[2]>=650 else body[2]-30
        for i in range(101):
            row=(0,0,cw,h*1.8)
            slider=(h*.12,h*.76,cw-h*.24,h)
            diameter=h*.65
            travel=slider[2]-diameter
            pos=slider[0]+diameter/2+travel*i/100
            group(row,[(h*.12,0,cw-h*.24,h*.76),slider])
            group(slider,[(pos-diameter/2,slider[1]+(h-diameter)/2,diameter,diameter)])
            track=(slider[0]+diameter/2,slider[1]+h*.37,travel,h*.26)
            if i: group(track,[region(track,0,0,i/100,1)])
        # Settings Canvas retains its real normalized anchors, including the compact portrait fallback.
        labels=[(.05,.84,.45,.96),(.05,.70,.45,.82),(.05,.34,.45,.46),(.51,.84,.95,.96),(.51,.50,.95,.60)] if wide else [
            (.06,.89,.94,.97),(.06,.80,.94,.88),(.06,.61,.94,.69),(.06,.44,.94,.49),(.06,.26,.94,.33)]
        tracks=[(.055,.47,.445,.69),(.055,.11,.445,.33)] if wide else [(.06,.70,.94,.79),(.06,.51,.94,.60)]
        buttons=[(.51+i*.15,.62,.65+i*.15,.83) for i in range(3)] if wide else [(.06+i*.30,.34,.34+i*.30,.43) for i in range(3)]
        buttons+=([(.51+i*.23,.27,.72+i*.23,.48) for i in range(2)]+[(.51,.04,.95,.25)] if wide else
                  [(.06+i*.45,.16,.49+i*.45,.25) for i in range(2)]+[(.06,.02,.94,.14)])
        def canvas(rect):
            l,b,r,t=rect
            return region(safe,l,1-t,r-l,t-b)
        group(safe,[canvas(rect) for rect in labels+tracks+buttons])
        for rect in tracks+buttons: hit(canvas(rect))
        for rect in labels:
            label=canvas(rect)
            group(label,[region(label,0,.08,.13,.84),region(label,.15,0,.85,1)])
        loading=[(.30,.40,.70,.91),(.15,.25,.85,.39),(.18,.16,.82,.21)] if wide else [
            (.12,.50,.88,.90),(.08,.33,.92,.49),(.10,.24,.90,.28)]
        group(safe,[canvas(rect) for rect in loading])
        unit=min(sh,sw*.75);gap=unit*.012
        vital_width=min(sw*.32,unit*.62)
        top=sy+unit*.085+2*gap
        left=sx+vital_width+2*gap
        right=sx+sw-vital_width-2*gap
        group(safe,[(sx+gap,top,vital_width,unit*.285),(sx+sw-gap-vital_width,top,vital_width,unit*.11),
                    (left,top,right-left,unit*.115),(left,sy+unit*.25,right-left,unit*.075)])
    return len(SAFE),checks


def integration():
    source=(SCRIPTS/'UI/IslandArt.cs').read_text()
    enums=[s.strip() for s in re.search(r'enum ArtSurface \{(.*?)\}',source,re.S).group(1).split(',')]
    paths=re.findall(r'"([^"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',source,re.S).group(1))
    assert len(enums)==len(paths)
    families=[(symbol,path) for symbol,path in zip(enums,paths) if path.startswith('SystemUI/')]
    assert len(families)==10
    for symbol,path in families:
        states=ui.STATES if enums.index(symbol)<enums.index('Panel') else ('',)
        for state in states:
            assert (ui.concept.ART/(path+('_'+state if state else '')+'.png')).exists()
    pause=(SCRIPTS/'Player/GamePause.cs').read_text()
    menu=(SCRIPTS/'UI/MainMenu.Presentation.cs').read_text()
    network=(SCRIPTS/'Player/SandboxNetwork.cs').read_text()
    for body,fragments in [
        (pause,('GUI.HorizontalSlider(rect, value, min, max','SystemArtwork.Slider(rect','Time.unscaledTime',
                'SystemArtwork.Button(layout.Exit','SystemArtwork.Button(layout.Cancel','GetComponent<PlayerInventory>().SaveForExit();',
                'GetComponent<HouseBuilder>().SaveBuildings();','SceneManager.LoadScene(0);','settingsSavedUntil = Time.unscaledTime + 1.5f')),
        (menu,('slider.onValueChanged.AddListener','IslandArt.StyleSelectable(slider, handle, ArtSurface.SystemDial)',
               'SystemArtwork.Compass','SetLoadingProgress','AnimateNotice(homeNotice)','AnimateNotice(lanNotice)','IslandScreenMotion')),
        (network,('SystemArtwork.Notice(notice, reason, NoticeTone.Error','SystemArtwork.Button(retry','SystemArtwork.Button(menu','NoticeTone.Offline')),
    ]:
        for fragment in fragments: assert fragment in body,fragment
    for file in ('PlayerInventory.cs','PlayerInventory.Panel.cs','PlayerInventory.ResearchUI.cs',
                 'PlayerInventory.Visual.cs','SurvivalVitals.cs'):
        assert 'SystemArtwork.Notice(' in (SCRIPTS/'Player'/file).read_text(),file
    def before(path):
        return subprocess.check_output(['git','show','HEAD:'+str(path.relative_to(ROOT))],cwd=ROOT,text=True)
    # Preference writes and effective settings API calls keep their existing values and keys.
    def operations(body):
        return sorted(re.sub(r'\s+','',line) for line in re.findall(
            r'(?:PlayerPrefs\.(?:SetFloat|SetInt|Save)|ApplyGraphics|ApplyFrameRate|SceneManager.LoadScene)\([^;]*?\);',body))
    for file in ('Player/GamePause.cs','UI/MainMenu.Presentation.cs','UI/MainMenu.cs','Player/SandboxNetwork.cs'):
        path=SCRIPTS/file
        assert operations(before(path))==operations(path.read_text()),file
    # Compare game/network code before OnGUI, excluding the map rendering,
    # dialog geometry, and UI-specific touch helper and tests.
    path=SCRIPTS/'Player/SandboxNetwork.cs'
    def network_logic(body):
        body=body.split('private void OnGUI()',1)[0]
        start,rest=body.split('private string Square(Vector3 p)',1)
        body=start+'private string hostLoadFailure;'+rest.split('private string hostLoadFailure;',1)[1]
        layout_start = 'internal static Rect StartupFailurePanel' if 'internal static Rect StartupFailurePanel' in body else 'internal static void LayoutStartupFailureActions'
        start,rest=body.split(layout_start,1)
        body=start+'internal static string FormatConnectionStatus'+rest.split('internal static string FormatConnectionStatus',1)[1]
        start,rest=body.split('internal static void CheckStartupFailureActionsLayout()',1)
        body=start+'internal static void CheckGameplayHudLayout()'+rest.split('internal static void CheckGameplayHudLayout()',1)[1]
        # Normalize the specific localized user messages. All control flow,
        # network operations and other error handling still have to match.
        return (body.replace('Сетевой компонент уже запущен. Перезапустите остров и проверьте его компоненты.',
                             'в сцене уже запущен NetworkManager; перезапустите остров и проверьте его компоненты')
                .replace('Неверно задан игровой порт. Используйте значение от 1 до 65535.',
                         'неверно задан игровой UDP-порт; используйте значение от 1 до 65535')
                .replace('Debug.LogWarning(securityError);\n                    clientStartupFailure = "Не удалось настроить защищённое подключение. Проверьте сертификат игры и повторите попытку.";',
                         'clientStartupFailure = securityError;')
                .replace('TeamMarkerColor == Color.green || TeamMarkerColor == Color.yellow',
                         'IslandTheme.Team == Color.green || IslandTheme.Team == Color.yellow'))
    assert network_logic(before(path))==network_logic(network)
    for name in ('AGENTS.md','ROADMAP.md'):
        path=ROOT/name
        assert before(path)==path.read_text(),name
    return len(families)


def reproduce():
    with tempfile.TemporaryDirectory(prefix='island-system-ui-') as tmp:
        assets=Path(tmp)/'SystemUI';previews=Path(tmp)/'previews'
        subprocess.run(['python3',str(ROOT/'tools/author_system_ui.py'),'--assets',str(assets),'--previews',str(previews)],check=True)
        files=list(ui.ART.glob('*.png*'))
        for original in files:
            assert original.read_bytes()==(assets/original.name).read_bytes(),original
        for name in PREVIEWS:
            assert (ui.concept.OUTPUT/name).read_bytes()==(previews/name).read_bytes(),name
        return len(files)+len(PREVIEWS)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--reproduce',action='store_true')
    args=parser.parse_args()
    art,compressed,memory=assets()
    count,lo,hi=contrast(art)
    cases,checks=layouts()
    families=integration()
    print(f'{len(art)} PNG, {compressed} байт PNG, {memory} байт RGBA32, {families} семейств, {len(PREVIEWS)} листа.')
    print(f'{count} проверок контраста: {lo:.2f}–{hi:.2f}:1, {cases} Safe Area, {checks} проверок геометрии, {verify_project_guids()} GUID.')
    if args.reproduce: print(f'{reproduce()} файлов воспроизведены побайтно.')


if __name__=='__main__':
    main()
