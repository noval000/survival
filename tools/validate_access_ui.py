#!/usr/bin/env python3
"""D06: verify artwork, normalized geometry, and presentation integration."""
import hashlib
import itertools
import re
from pathlib import Path

from PIL import Image

import author_access_ui as access
import author_ui_concept as concept
import author_ui_resources as resources
from validate_ui_components import luminance
from validate_ui_resources import verify_project_guids

UI = concept.ROOT/'IslandSurvival/Assets/_Game/Scripts/UI'


def verify_assets():
    expected = {'panel': (512,384), 'account_seal': (256,256), 'island_card': (768,256)}
    expected.update({'field_'+state: (320,128) for state in access.STATES})
    expected.update({'notice_'+tone: (320,128) for tone in access.TONES})
    expected.update({'status_'+tone: (128,128) for tone in access.TONES})
    expected.update({'icon_'+icon: (128,128) for icon in access.ICONS})
    assert {p.stem for p in access.ACCESS.glob('*.png')} == set(expected)
    assert len(list(access.ACCESS.glob('*.png.meta'))) == len(expected)
    art = {}
    for name,size in expected.items():
        path = access.ACCESS/(name+'.png')
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            assert image.mode == 'RGBA' and image.size == size, name
            assert image.getchannel('A').getextrema()[0] == 0
            assert image.getchannel('A').getextrema()[1] >= 180
            art[name] = image.copy()
        meta = path.with_suffix('.png.meta').read_text()
        assert 'guid: '+resources.guid('Access/'+name+'.png')+'\n' in meta
        for key,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                          ('isReadable',0),('sRGBTexture',1),('alphaIsTransparency',1),
                          ('textureCompression',0),('filterMode',1),('wrapU',1),('wrapV',1)]:
            assert re.search(rf'^\s+{key}: {value}$',meta,re.M),(name,key)
        assert all(int(limit)>=max(size) for limit in re.findall(r'maxTextureSize: (\d+)',meta))
        border = 24 if name == 'panel' or name.startswith(('field_','notice_')) else 0
        assert f'spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}' in meta
    for family in ('field_', 'notice_', 'status_', 'icon_'):
        images = [im for name,im in art.items() if name.startswith(family)]
        assert len({hashlib.sha256(im.tobytes()).digest() for im in images}) == len(images)
    assert 'guid: '+resources.guid('Access') in access.ACCESS.with_suffix('.meta').read_text()
    return art


def verify_contrast(art):
    ratios = []
    for name,image in art.items():
        if not (name == 'panel' or name.startswith(('field_','notice_'))):
            continue
        fg = concept.MUTED if name == 'panel' or name.startswith('field_') else concept.TEXT
        for bg in ('#839B92','#172123'):
            composite = Image.new('RGBA',image.size,bg)
            composite.alpha_composite(image)
            w,h = image.size
            pixels = composite.crop((round(w*.25),round(h*.15),round(w*.90),round(h*.85))).getdata()
            luma = luminance(concept.rgb(fg))
            ratio = min((luma+.05)/(luminance(pixel[:3])+.05) for pixel in pixels)
            assert ratio>=4.5,(name,bg,ratio)
            ratios.append(ratio)
    return len(ratios),min(ratios),max(ratios)


def overlap(a,b):
    return min(a[2],b[2])-max(a[0],b[0])>1e-7 and min(a[3],b[3])-max(a[1],b[1])>1e-7


def verify_layout():
    source=(UI/'MainMenu.Access.cs').read_text()
    auth=source.split('private void BuildAuth()',1)[1].split('private void BuildPassword()',1)[0]
    servers=source.split('private void BuildServers()',1)[1].split('#if UNITY_EDITOR',1)[0]
    for layout,body in ((access.AUTH,auth),(access.SERVERS,servers)):
        found = {tuple(float(value.strip().removesuffix('f')) for value in match.split(','))
                 for match in re.findall(r'R\(([^()]+)\)',body)}
        for rects in layout.values():
            assert all(rect in found for rect in rects),rects
    sizes=((480,240),(520,280),(764,390),(2140,1060),(960,432),(876,416),
           (1280,720),(1024,768),(480,360),(320,568),(390,844),(366,645))
    basic = ('seal','title','description','notice','username','password','login','register','back','submit')
    buttons = ('username','password','login','register','back','submit')
    forms=[
        (access.AUTH,basic+('hint',),buttons),
        (access.AUTH,basic+('confirm',),buttons+('confirm',)),
        (access.AUTH,('seal','title','notice','session','network','back','logout','change'),
         ('network','back','logout','change')),
        (access.SERVERS,('title','illustration','name','details','notice','connect','lan','refresh','back'),
         ('connect','lan','refresh','back')),
    ]
    for w,h in sizes:
        index=0 if w>=h else 1
        for layout,keys,touch in forms:
            rects={key: layout[key][index] for key in keys}
            scale=max(.64,min(w/1280,h/720))
            fw,fh=(max(520,784*scale),max(240,346*scale)) if layout is access.AUTH else (max(540,940*scale),max(256,414*scale))
            width,height=(min(w,fw),min(h,fh)) if index==0 else (w,h)
            for key, (l,b,r,t) in rects.items():
                assert 0<=l<r<=1 and 0<=b<t<=1
                if key in touch:
                    assert min((r-l)*width,(t-b)*height)>=48-1e-5,(w,h,key)
            for a,b in itertools.combinations(rects,2):
                assert not overlap(rects[a],rects[b]),(w,h,a,b)
        card=access.SERVERS['card'][index]
        for key in ('illustration','name','details','notice'):
            l,b,r,t=access.SERVERS[key][index]
            assert card[0]<=l<r<=card[2] and card[1]<=b<t<=card[3],key
    # Actual failure panel uses fixed 48px action buttons and a notice above them.
    for width,height in sizes:
        pw=min(width*.84,width)
        ph=min(230,height)
        pad=ph*.06
        header_bottom=pad+ph*.19
        notice_top=header_bottom+pad*.4
        notice_bottom=ph-66
        assert notice_top<notice_bottom<ph-60
        retry=(12,ph-60,pw*.48-6,ph-12)
        back=(pw*.52+6,ph-60,pw-12,ph-12)
        assert not overlap(retry,back)
        assert min(retry[2]-retry[0],back[2]-back[0],48)>=48
    return len(sizes)*len(forms),len(sizes)


def verify_integration():
    source=(UI/'MainMenu.Access.cs').read_text()
    presentation=(UI/'MainMenu.Presentation.cs').read_text()
    menu=(UI/'MainMenu.cs').read_text()
    network=(UI.parent/'Player/SandboxNetwork.cs').read_text()
    for call in ('SelectAccessMode(false)','SelectAccessMode(true)','Authenticate(creatingAccount)','Logout()','OpenNetworkServers','ConnectToIsland','RefreshServerList'):
        assert call in source
    for call in ('BuildAuth();','BuildServers();','AnimateNotice(authNotice);','AnimateNotice(serverNotice);','menu.CheckAccessArtwork();'):
        assert call in presentation
    assert 'InputField.ContentType.Password' in source and 'ArtSurface.AccountField' in source
    assert 'Time.unscaledTime' in source and 'Quaternion.Euler' in source
    assert not re.search(r'(authStatus|serverStatus)\.text',menu)
    for tone in ('Info','Waiting','Success','Offline','Error'):
        assert 'NoticeTone.'+tone in menu
    assert 'register ? "Регистрация…" : "Вход в учётную запись…"' in menu
    assert 'gameStatus.online ? NoticeTone.Success : NoticeTone.Offline' in menu
    assert 'DrawConnectionFailure(panel, "Сетевая игра недоступна"' in network
    assert 'SystemArtwork.Notice' in network
    assert 'InitialSyncReady && (net.IsConnectedClient || net.IsServer && net.IsListening)' in network
    # All interactive and static art families must resolve to a sprite in Resources.
    art=(UI/'IslandArt.cs').read_text()
    enums=re.search(r'enum ArtSurface \{(.*?)\}',art,re.S).group(1).split(',')
    families=re.findall(r'"([^"]+)"',re.search(r'string\[\] Families = \{(.*?)\};',art,re.S).group(1))
    assert len(enums)==len(families)
    for enum_name,family in zip(enums,families):
        states=access.STATES if enums.index(enum_name)<next(i for i,v in enumerate(enums) if v.strip()=='Panel') else ('',)
        root=concept.ART if family.startswith(('Menu/','Access/','Hud/','Inventory/','Craft/','Construction/','Stations/','SystemUI/')) else resources.ART
        for state in states:
            path=root/(family+('_'+state if state else '')+'.png')
            assert path.exists(),path
    return len(families),len(re.findall(r'Set(?:Auth|Server)Notice\(',menu))


def main():
    art=verify_assets()
    contrasts,low,high=verify_contrast(art)
    layouts,dialogs=verify_layout()
    families,messages=verify_integration()
    for name,size in [('17-account.png',(1600,900)),('18-server.png',(1600,900)),
                      ('19-access-art.png',(1600,1190)),('20-access-states.png',(1600,1530))]:
        with Image.open(concept.OUTPUT/name) as image:
            assert image.mode=='RGB' and image.size==size
            image.verify()
    print(f'{len(art)} PNG, {contrasts} выборок контраста {low:.2f}–{high:.2f}:1, '
          f'{layouts} раскладок и {dialogs} диалогов, {families} семейств спрайтов, '
          f'{messages} вызовов статусов, 4 листа, {verify_project_guids()} уникальных GUID Unity.')


if __name__=='__main__':
    main()
