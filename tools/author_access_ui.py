#!/usr/bin/env python3
"""D06: render the account and server artwork and screen studies with Pillow."""
import argparse
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources
import author_ui_components as components
import author_main_menu as menu

ACCESS = concept.ART / 'Access'
STATES = resources.STATES
TONES = {
    'info': ('#B2C4BE', '#263735', '#182725', 'Сведения'),
    'waiting': ('#E5B574', '#433729', '#282922', 'Ожидание'),
    'success': ('#A6C89C', '#2C4035', '#1B2B26', 'Доступен'),
    'offline': ('#B1B9B8', '#343B3C', '#232A2B', 'Недоступен'),
    'error': ('#E6A096', '#49322F', '#302324', 'Ошибка'),
}
FIELD = {
    'normal': ('#60796F', '#263635', '#142322'),
    'pressed': ('#B29469', '#182522', '#101A1A'),
    'active': ('#E5B574', '#354036', '#192925'),
    'disabled': ('#646D69', '#303838', '#232A2A'),
}
ICONS = ('person', 'lock', 'unlock', 'plus', 'network', 'back', 'logout', 'refresh')
BORDER = (24,) * 4
SAMPLE = concept.RESAMPLE


def plate(size, edge, top, bottom, opacity=246, signal=False):
    """Etched graphite layers with fixed slice caps and a recessed field face."""
    im = Image.new('RGBA', size)
    w, h = size
    shadow = Image.new('RGBA', size)
    ImageDraw.Draw(shadow).rounded_rectangle((4, 6, w-5, h-3), 15, fill=(0, 0, 0, 188))
    shadow = shadow.filter(ImageFilter.GaussianBlur(3))
    interior = Image.new('L', size)
    ImageDraw.Draw(interior).rounded_rectangle((5, 4, w-6, h-9), 13, fill=255)
    shadow.putalpha(ImageChops.subtract(shadow.getchannel('A'), interior))
    im.alpha_composite(shadow)
    face = concept.texture(concept.grad((w-10, h-12), top, bottom, opacity), 9, 69)
    face.putalpha(concept.rounded_mask(face.size, 13).point(lambda v: round(v*opacity/255)))
    im.alpha_composite(face, (5, 4))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((5, 4, w-6, h-9), 13, outline=edge, width=2)
    d.rounded_rectangle((9, 8, w-10, h-13), 10, outline=(238, 235, 212, 41), width=1)
    d.line((27, 8, w-28, 8), fill=(240, 236, 214, 45), width=1)
    d.line((24, h-14, w-25, h-14), fill=(5, 13, 14, 150), width=2)
    if signal:
        rgb = concept.rgb(edge)
        d.rounded_rectangle((13, 18, 19, h-23), 3, fill=rgb+(220,))
    else:
        for x in (13, w-14):
            for y in (14, h-19):
                d.ellipse((x-2, y-2, x+2, y+2), fill=edge)
    return im


def seal():
    """A stamped expedition credential with a compass bezel and original lock."""
    size = 512
    im = Image.new('RGBA', (size, size))
    shadow = Image.new('RGBA', im.size)
    ImageDraw.Draw(shadow).ellipse((22, 32, 490, 500), fill=(0, 0, 0, 160))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(12)))
    body = concept.texture(concept.grad((464, 464), '#687B70', '#1C2A29'), 23, 81)
    mask = Image.new('L', body.size)
    ImageDraw.Draw(mask).ellipse((0, 0, 463, 463), fill=255)
    body.putalpha(mask)
    im.alpha_composite(body, (24, 24))
    d = ImageDraw.Draw(im)
    d.ellipse((24, 24, 488, 488), outline='#B7AA83', width=4)
    d.ellipse((35, 35, 477, 477), outline='#192624', width=7)
    d.ellipse((72, 72, 440, 440), fill='#243432', outline='#839487', width=3)
    d.ellipse((82, 82, 430, 430), outline='#182422', width=3)
    for i in range(48):
        angle = math.tau*i/48 - math.pi/2
        inner = 199 if i % 12 == 0 else 207 if i % 4 == 0 else 213
        point = lambda r: (256+math.cos(angle)*r, 256+math.sin(angle)*r)
        d.line((point(inner), point(220)), fill='#E5B574' if i % 12 == 0 else '#91A098', width=5 if i % 12 == 0 else 2)
    # Shield outline with a small keyhole and two engraved mountain ridges.
    d.polygon([(256, 114), (365, 149), (355, 277), (333, 329), (256, 391), (179, 329), (157, 277), (147,149)],
              fill='#172625', outline='#C6A16E', width=5)
    d.line([(173, 209), (215, 164), (246,195), (280,151), (338,209)], fill='#879F91', width=5, joint='curve')
    d.arc((210, 218, 302, 307), 180, 360, fill='#E5B574', width=12)
    d.rounded_rectangle((194, 260, 318, 342), 12, fill='#B88D54', outline='#F2CD90', width=4)
    d.ellipse((245, 278, 267, 300), fill='#26312C')
    d.polygon([(250, 295), (262, 295), (268, 322), (244, 322)], fill='#26312C')
    return im.resize((256,256), SAMPLE.LANCZOS)


def status_symbol(tone):
    color = TONES[tone][0]
    im = Image.new('RGBA', (256,256))
    d = ImageDraw.Draw(im)
    d.ellipse((15,15,241,241), fill=(10,18,18,140), outline=(255,255,255,45), width=3)
    d.ellipse((26,26,230,230), outline=color, width=4)
    if tone == 'waiting':
        # The illuminated segments form an asymmetrical ring for continuous rotation.
        rgb = concept.rgb(color)
        for i in range(12):
            d.arc((39,39,217,217), i*30-90, i*30-71, fill=rgb+(45+i*18,), width=13)
    else:
        d.arc((36,36,220,220), -76, 77, fill=color, width=6)
        d.arc((36,36,220,220), 104, 256, fill=color, width=6)
        if tone == 'success':
            d.line([(76,130),(111,165),(182,88)], fill=color, width=15, joint='curve')
        elif tone == 'error':
            d.line((128,75,128,139), fill=color, width=17)
            d.ellipse((119,157,137,175), fill=color)
        elif tone == 'offline':
            d.rounded_rectangle((72,119,184,137), 9, fill=color)
        else:
            d.ellipse((119,77,137,95), fill=color)
            d.line((128,110,128,176), fill=color, width=15)
    return im.resize((128,128), SAMPLE.LANCZOS)


def island_card():
    """A coastal illustration derived from the authored D05 landscape, with an engraved compass."""
    with Image.open(menu.MENU/'panorama.png') as source:
        im = ImageOps.fit(source, (768,256), method=SAMPLE.LANCZOS, centering=(.78,.57)).convert('RGBA')
    # A subtle optical vignette and technical frame echo the credential bezel.
    shadow = Image.new('L', im.size)
    d = ImageDraw.Draw(shadow)
    d.rectangle((15,15,752,240), fill=190)
    shade = Image.new('RGBA', im.size, (12,23,22,0))
    shade.putalpha(ImageChops.invert(shadow.filter(ImageFilter.GaussianBlur(30))).point(lambda v: v//2))
    im.alpha_composite(shade)
    im.putalpha(concept.rounded_mask(im.size, 13))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((1,1,766,254), 13, outline='#A6926D', width=2)
    d.rounded_rectangle((7,7,760,248), 10, outline=(229,213,167,105), width=1)
    for x, direction in [(18,1),(749,-1)]:
        d.line([(x,42),(x,18),(x+direction*28,18)], fill='#E5B574', width=3)
        d.line([(x,214),(x,238),(x+direction*28,238)], fill='#E5B574', width=3)
    cx, cy = 685, 64
    d.ellipse((cx-38,cy-38,cx+38,cy+38),fill=(14,28,29,170),outline='#B4B5A0',width=2)
    d.line((cx-28,cy,cx+28,cy),fill='#A7A99A',width=1)
    d.line((cx,cy-28,cx,cy+28),fill='#A7A99A',width=1)
    d.polygon([(cx,cy-26),(cx-8,cy+5),(cx,cy),(cx+8,cy+5)],fill='#E5B574')
    d.polygon([(cx,cy+26),(cx-8,cy-5),(cx,cy),(cx+8,cy-5)],fill='#D4D5C2')
    return im


def export(output):
    output.mkdir(parents=True, exist_ok=True)
    resources.folder_meta(output, output.parent)
    art = {'panel': plate((512,384), '#697B71', '#263633', '#192625', 220),
           'account_seal': seal(), 'island_card': island_card()}
    for state, (edge, top, bottom) in FIELD.items():
        art['field_'+state] = plate((320,128),edge,top,bottom)
    for tone,(edge,top,bottom,_) in TONES.items():
        art['notice_'+tone] = plate((320,128),edge,top,bottom,signal=True)
        art['status_'+tone] = status_symbol(tone)
    for icon in ICONS:
        art['icon_'+icon] = menu.menu_glyph(icon)
    for name, image in art.items():
        path = output/(name+'.png')
        image.save(path, compress_level=6)
        resources.texture_meta(path, output.parent, image,
                               BORDER if name == 'panel' or name.startswith(('field_', 'notice_')) else (0,)*4)
    return art


# Bottom-origin rectangles from MainMenu.Access.cs. The preview shares the actual
# field, status and button child proportions. Text uses the imported game fonts.
AUTH = {
    'seal': ((.055,.79,.126,.928),(.07,.912,.176,.967)),
    'title': ((.144,.79,.466,.93),(.20,.905,.93,.968)),
    'description': ((.061,.656,.451,.774),(.07,.85,.93,.901)),
    'notice': ((.06,.078,.452,.385),(.07,.618,.93,.73)),
    'username': ((.52,.737,.948,.94),(.07,.453,.93,.574)),
    'password': ((.52,.511,.948,.714),(.07,.319,.93,.44)),
    'login': ((.06,.428,.22,.632),(.07,.745,.42,.835)),
    'register': ((.23,.428,.452,.632),(.435,.745,.93,.835)),
    'back': ((.52,.057,.644,.261),(.07,.045,.325,.161)),
    'confirm': ((.52,.285,.948,.488),(.07,.185,.93,.306)),
    'hint': ((.53,.301,.94,.46),(.08,.185,.92,.30)),
    'submit': ((.655,.057,.948,.261),(.34,.045,.93,.161)),
    'logout': ((.52,.285,.948,.488),(.07,.185,.93,.306)),
    'session': ((.52,.511,.948,.94),(.07,.319,.93,.574)),
    'change': ((.06,.428,.452,.632),(.07,.745,.93,.835)),
    'network': ((.655,.057,.948,.261),(.34,.045,.93,.161)),
}
SERVERS = {
    'title': ((.055,.736,.47,.94),(.07,.862,.93,.96)),
    'card': ((.055,.314,.945,.71),(.07,.326,.93,.738)),
    'illustration': ((.065,.342,.404,.683),(.09,.58,.91,.721)),
    'name': ((.429,.59,.925,.694),(.101,.508,.899,.578)),
    'details': ((.429,.504,.925,.59),(.101,.453,.899,.507)),
    'notice': ((.429,.333,.925,.49),(.092,.344,.908,.444)),
    'connect': ((.517,.065,.945,.282),(.07,.193,.93,.304)),
    'lan': ((.055,.065,.5,.282),(.07,.06,.93,.171)),
    'refresh': ((.494,.736,.763,.94),(.07,.754,.597,.846)),
    'back': ((.779,.736,.945,.94),(.616,.754,.93,.846)),
}


def subrect(rect, relative):
    x,y,w,h = rect
    l,b,r,t = relative
    return (x+round(l*w), y+round((1-t)*h), round((r-l)*w), round((t-b)*h))


def text(im, rect, value, size, color=concept.TEXT, bold=False, centered=False, wrap=True):
    x,y,w,h = rect
    while size > 7:
        font = concept.font(size,bold)
        rows = []
        for paragraph in value.split('\n'):
            row = ''
            for word in paragraph.split(' '):
                candidate = (row+' '+word).strip()
                if wrap and row and font.getlength(candidate) > w:
                    rows.append(row)
                    row = word
                else:
                    row = candidate
            rows.append(row)
        lines = '\n'.join(rows)
        spacing = max(2,round(size*.18))
        bounds = ImageDraw.Draw(im).multiline_textbbox((0,0), lines, font=font, spacing=spacing)
        if bounds[2]-bounds[0] <= w and bounds[3]-bounds[1] <= h:
            break
        size -= 1
    d = ImageDraw.Draw(im)
    left = x + (w - (bounds[2]-bounds[0]))/2 if centered else x
    d.multiline_text((left-bounds[0], y+(h-(bounds[3]-bounds[1]))/2-bounds[1]),
                     lines, font=font, fill=color, align='center' if centered else 'left', spacing=spacing)


def surface(im, sprite, rect):
    x,y,w,h = rect
    components.slice_sprite(im, sprite, (x,y),(w,h), BORDER)


def drawn_notice(im, art, rect, tone, message, scale):
    surface(im,art['notice_'+tone],rect)
    menu.fit(im,art['status_'+tone],subrect(rect,(.035,.20,.20,.80)))
    text(im,subrect(rect,(.24,.08,.95,.92)),message,max(9,round(29*scale)))


def button(im, art, rect, title, glyph, primary, state, scale, size=34):
    family = 'primary' if primary else 'secondary'
    with Image.open(menu.MENU/(family+'_'+state+'.png')) as sprite:
        surface(im,sprite,rect)
    color = components.foreground(family,state)
    menu.fit(im,resources.tinted(art['icon_'+glyph],color),subrect(rect,(.06,.24,.24,.76)))
    text(im,subrect(rect,(.25,.02,.95,.98)),title,max(9,round(size*scale)),color,True,True)


def field(im, art, rect, title, hint, glyph, state, scale):
    surface(im,art['field_'+state],rect)
    menu.fit(im,resources.tinted(art['icon_'+glyph],concept.AMBER),subrect(rect,(.045,.20,.18,.80)))
    text(im,subrect(rect,(.22,.65,.95,.94)),title,max(9,round(23*scale)),concept.MUTED,True)
    text(im,subrect(rect,(.22,.08,.95,.64)),hint,max(9,round(28*scale)),concept.MUTED,wrap=False)


def background(size):
    im = Image.new('RGBA',size,concept.INK)
    with Image.open(menu.MENU/'panorama.png') as panorama:
        menu.fit(im,panorama,(0,0,*size),True)
    with Image.open(menu.MENU/'scrim.png') as scrim:
        im.alpha_composite(scrim.resize(size,SAMPLE.LANCZOS))
    return im


def preview(art, size, screen, tone, message, safe=None, signed_in=False):
    im = background(size)
    area = safe or (0,0,*size)
    _,_,sw,sh = area
    wide = sw>=sh
    index = 0 if wide else 1
    scale = sh/720 if wide else sw/720
    layout = AUTH if screen == 'auth' else SERVERS
    r = lambda key: subrect(area,layout[key][index])
    split = .50 if screen == 'auth' else .45
    for rect in ((.025,.025,.475,.975),(.485,.025,.975,.975)) if wide else ((.025,split,.975,.985),(.025,.005,.975,split-.008)):
        surface(im,art['panel'],subrect(area,rect))
    busy = tone == 'waiting'
    normal = 'disabled' if busy else 'normal'
    if screen == 'auth':
        menu.fit(im,art['account_seal'],r('seal'))
        text(im,r('title'),'МОЙ ПРОФИЛЬ' if signed_in else 'ОСТРОВ 39',round(42*scale),bold=True)
        if not signed_in: text(im,r('description'),'Вход в сетевую игру',round(17*scale),concept.MUTED)
        drawn_notice(im,art,r('notice'),tone,message,scale)
        if signed_in:
            surface(im,art['panel'],r('session'))
            menu.fit(im,art['account_seal'],subrect(r('session'),(.05,.20,.34,.80)))
            text(im,subrect(r('session'),(.38,.10,.94,.90)),'Вы вошли в учётную запись. Можно открыть список серверов.',round(30*scale),bold=True)
            button(im,art,r('network'),'Сетевая игра','network',True,normal,scale)
            button(im,art,r('logout'),'Выйти из аккаунта','logout',False,normal,scale,27)
        else:
            field(im,art,r('username'),'Логин','3–40 символов','person','disabled' if busy else 'active',scale)
            field(im,art,r('password'),'Пароль','10–128 символов','lock',normal,scale)
            button(im,art,r('login'),'Вход','unlock',False,'active',scale)
            button(im,art,r('submit'),'Войти','unlock',True,normal,scale)
            text(im,r('hint'),'Нет аккаунта? Выберите «Регистрация».',round(16*scale),concept.MUTED)
            button(im,art,r('register'),'Регистрация','plus',False,normal,scale,29)
        button(im,art,r('back'),'Назад','back',False,normal,scale)
    else:
        text(im,r('title'),'Список серверов',round(42*scale),bold=True)
        surface(im,art['panel'],r('card'))
        menu.fit(im,art['island_card'],r('illustration'))
        text(im,r('name'),'Остров 39',round(44*scale),concept.AMBER,True)
        text(im,r('details'),'Проверяем адрес игрового сервера…' if busy else 'Игровой порт: 7777',round(26*scale),concept.MUTED)
        drawn_notice(im,art,r('notice'),tone,message,scale)
        button(im,art,r('connect'),'Подключиться','network',True,'normal' if tone=='success' else 'disabled',scale)
        button(im,art,r('refresh'),'Обновить','refresh',False,normal,scale)
        button(im,art,r('back'),'Назад','back',False,normal,scale)
    return im.convert('RGB')


def sheets(art, output):
    output.mkdir(parents=True, exist_ok=True)
    preview(art,(1600,900),'auth','info','Войдите или зарегистрируйтесь для сетевой игры').save(output/'17-account.png')
    preview(art,(1600,900),'servers','success','Сервер доступен • 12 игроков').save(output/'18-server.png')
    sheet = resources.sheet('Профиль и сервер / состояния','Поля, знаки, панель и пять состояний подключения',(1600,1190))
    for i,(state,caption) in enumerate(zip(STATES,resources.STATE_LABELS)):
        x=52+i*390
        concept.label(sheet,(x,148),caption,25,concept.MUTED,True)
        field(sheet,art,(x,193,338,115),'Пароль','••••••••••','lock',state,1)
    for i,(tone,(_,_,_,caption)) in enumerate(TONES.items()):
        x=52+(i%3)*510
        y=365+(i//3)*155
        concept.label(sheet,(x,y),caption,24,concept.MUTED,True)
        drawn_notice(sheet,art,(x,y+40,460,100),tone,caption,1)
    menu.fit(sheet,art['account_seal'],(60,710,195,195))
    menu.fit(sheet,art['island_card'],(300,715,730,245))
    surface(sheet,art['panel'],(1080,715,468,245))
    for i,icon in enumerate(ICONS):
        menu.fit(sheet,resources.tinted(art['icon_'+icon],concept.AMBER),(54+i*192,1000,100,100))
    concept.label(sheet,(52,1137),'PNG-превью ресурсов. Проверка импорта и отображения выполняется в Unity.',23,concept.MUTED)
    sheet.convert('RGB').save(output/'19-access-art.png')
    sheet = resources.sheet('Профиль и сервер / запросы','Альбомная Safe Area, компактные и резервные форматы',(1600,1530))
    examples = [
        ((960,432),'auth','waiting','Регистрация…',False,(42,8,876,416),(52,152)),
        ((480,240),'auth','error','Неверный логин или пароль',False,None,(1068,152)),
        ((480,270),'auth','success','Сессия активна',True,None,(1068,438)),
        ((960,432),'servers','offline','Сервер недоступен. Обновите список позже.',False,(42,8,876,416),(52,655)),
        ((480,240),'servers','waiting','Получение одноразового допуска…',False,None,(1068,755)),
        ((390,844),'servers','error','Не удалось подтвердить адрес игрового сервера. Обновите список.',False,(12,25,366,790),(1068,152)),
    ]
    # The portrait view has its own column in the lower contact area.
    for size,screen,tone,message,active,safe,(x,y) in examples[:-1]:
        sheet.alpha_composite(preview(art,size,screen,tone,message,safe,active).convert('RGBA'),(x,y))
        concept.label(sheet,(x,y+size[1]+8),TONES[tone][3],22,concept.MUTED)
    size,screen,tone,message,active,safe,_=examples[-1]
    portrait=preview(art,size,screen,tone,message,safe,active)
    sheet.alpha_composite(portrait.resize((200,433),SAMPLE.LANCZOS).convert('RGBA'),(1070,1055))
    text(sheet,(1290,1210,242,80),'Портретная раскладка',20,concept.MUTED)
    text(sheet,(52,1135,960,90),'Сообщение при отказе запуска сетевой игры',27,concept.MUTED,True)
    panel = (52,1230,960,235)
    surface(sheet,art['panel'],panel)
    text(sheet,(70,1240,924,43),'Сетевая игра недоступна',29,bold=True,centered=True)
    drawn_notice(sheet,art,(74,1292,916,96),'error','Игровой сервер не отвечает. Проверьте его состояние и повторите подключение.',.80)
    for rect, title in [((74,1394,435,56),'Повторить'),((555,1394,435,56),'В меню')]:
        with Image.open(resources.ART/'Surfaces/secondary_normal.png') as sprite:
            surface(sheet,sprite,rect)
        text(sheet,rect,title,23,bold=True,centered=True)
    sheet.convert('RGB').save(output/'20-access-states.png')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=ACCESS)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    parser.add_argument('--assets-only',action='store_true')
    args=parser.parse_args()
    art=export(args.assets)
    if not args.assets_only:
        sheets(art,args.previews)


if __name__ == '__main__':
    main()
