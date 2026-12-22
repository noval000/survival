#!/usr/bin/env python3
"""D09 original workshop artwork and illustrative mobile crafting previews."""
import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources
import author_access_ui as access
import author_gameplay_hud as hud

ART = concept.ART / 'Craft'
STATES = resources.STATES
READY = '#BED7A4'
MISSING = '#F5A993'
COLORS = {
    'normal': ('#354640', '#192725', '#80958A'),
    'pressed': ('#514633', '#282E27', '#F3D1A0'),
    'active': ('#62523B', '#352F24', '#E5B574'),
    'disabled': ('#303936', '#1E2927', '#64736D'),
}
GLYPHS = ('work', 'waiting', 'ready', 'shortage', 'blueprint')
FIXED = {
    'panel': ((384, 288), '#34413B', '#192724', '#929D85'),
    'picture': ((144, 144), '#42463A', '#1B2826', '#7F8A74'),
    'enough': ((224, 96), '#35463B', '#1B2C27', '#93B683'),
    'missing': ((224, 96), '#503D35', '#302826', '#CE8D75'),
    'unused': ((224, 96), '#303C37', '#202B29', '#67766D'),
    'empty': ((224, 128), '#293A34', '#152321', '#657A6C'),
}


def frame(kind, size, colors):
    top, bottom, edge = colors
    w, h = size
    im = access.plate(size, edge, top, bottom, 250)
    d = ImageDraw.Draw(im)
    if kind == 'card':
        # Stamped brass corners and recessed left edge evoke a field workbench.
        for x, dx in ((14, 1), (w-15, -1)):
            for y, dy in ((14, 1), (h-19, -1)):
                d.line([(x, y+dy*12), (x, y), (x+dx*14, y)], fill=edge, width=3)
    elif kind == 'command':
        d.line((27, h-17, w-28, h-17), fill=edge, width=3)
        d.line((17, 26, 17, h-26), fill=edge, width=3)
    elif kind == 'picture':
        # Blueprint-like etched textile pattern behind the rendered item.
        for x in range(24, w-20, 12):
            d.line((x, 21, x, h-23), fill=(120, 139, 120, 38), width=1)
        for y in range(24, h-20, 12):
            d.line((21, y, w-23, y), fill=(120, 139, 120, 38), width=1)
        d.rounded_rectangle((14, 13, w-15, h-17), 9, outline=(171, 183, 149, 100), width=2)
    elif kind in ('enough', 'missing', 'unused'):
        d.line((16, 25, 16, h-27), fill=edge, width=4)
        d.line((25, h-17, w-26, h-17), fill=edge, width=2)
    elif kind == 'empty':
        for x in range(25, w-28, 12):
            for y in (17, h-22):
                d.line((x, y, x+5, y), fill=(144, 164, 146, 115), width=2)
    elif kind == 'panel':
        for x in (14, w-15):
            d.line((x, 27, x, h-29), fill=(170, 179, 146, 135), width=2)
        d.line((26, 8, w-27, 8), fill=edge, width=2)
    return im


def dial_art(state):
    top,bottom,edge=COLORS[state]
    size=(144,144)
    im=Image.new('RGBA',size)
    shadow=Image.new('RGBA',size)
    ImageDraw.Draw(shadow).ellipse((7,10,137,141),fill=(0,0,0,200))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(4)))
    face=concept.texture(concept.grad((132,132),top,bottom,252),10,79)
    mask=Image.new('L',face.size)
    ImageDraw.Draw(mask).ellipse((0,0,131,131),fill=252)
    face.putalpha(mask)
    im.alpha_composite(face,(6,4))
    d=ImageDraw.Draw(im)
    d.ellipse((6,4,137,135),outline=edge,width=3)
    d.ellipse((12,10,131,129),outline=(174,191,169,100),width=1)
    d.arc((16,14,127,125),204,336,fill=edge,width=3)
    d.arc((16,14,127,125),22,156,fill=(9,17,17,200),width=3)
    return im


def progress_art(name):
    size = (256, 32)
    top, bottom, edge = {
        'track': ('#1A2623', '#0D1918', '#788B7B'),
        'fill': ('#F5CF87', '#A86C32', '#FFE1A8'),
        'blocked_fill': ('#E4A58A', '#A35540', '#F7BEA8'),
    }[name]
    im = concept.grad(size, top, bottom)
    im.putalpha(concept.rounded_mask(size, 8))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, 255, 31), 8, outline=edge, width=2)
    d.line((9, 5, 246, 5), fill=edge, width=2)
    if name != 'track':
        for x in range(17, 250, 12):
            d.line((x, 24, x+6, 12), fill=(255, 231, 173, 100), width=2)
    return im


def glyph(name):
    """Five engraved workshop pictograms; white ink for runtime tinting."""
    s = 4
    im = Image.new('RGBA', (64*s, 64*s))
    d = ImageDraw.Draw(im)
    def line(points, width=4):
        d.line([(x*s, y*s) for x,y in points], fill='white', width=width*s, joint='curve')
    def poly(points):
        d.polygon([(x*s,y*s) for x,y in points], fill='white')
    def ring(box, width=3):
        d.ellipse(tuple(v*s for v in box), outline='white', width=width*s)
    if name == 'work':
        poly([(5,28),(58,28),(51,36),(38,39),(36,48),(45,51),(45,56),(19,56),(19,51),(28,48),(26,39),(14,37)])
        poly([(19,7),(27,12),(21,23),(13,19),(10,13)])
        line([(25,18),(43,7)],5)
    elif name == 'waiting':
        line([(17,8),(47,8)],4); line([(17,56),(47,56)],4)
        line([(20,11),(20,21),(32,30),(44,21),(44,11)],3)
        line([(20,53),(20,42),(32,34),(44,42),(44,53)],3)
        poly([(23,49),(32,41),(41,49)])
    elif name == 'ready':
        ring((7,7,57,57)); line([(19,33),(28,42),(46,23)],5)
    elif name == 'shortage':
        line([(32,8),(57,53),(7,53),(32,8)],4)
        line([(32,23),(32,37)],5); ring((29,42,35,48),3)
    elif name == 'blueprint':
        line([(15,9),(48,9),(53,15),(53,53),(19,53),(11,45),(11,15),(15,9)],3)
        line([(17,17),(44,17),(44,43),(20,43),(20,25),(36,25),(36,35),(28,35)],3)
        line([(12,45),(22,45),(22,53)],3)
    return im.resize((128,128),concept.RESAMPLE.LANCZOS)


def export(output):
    output.mkdir(parents=True, exist_ok=True)
    resources.folder_meta(output, output.parent)
    art = {}
    for family,size in (('card',(320,128)),('command',(320,96))):
        for state in STATES:
            art[f'{family}_{state}'] = frame(family,size,COLORS[state])
    for state in STATES:
        art['dial_'+state] = dial_art(state)
    for name,(size,*colors) in FIXED.items():
        art[name] = frame(name,size,colors)
    for name in ('track','fill','blocked_fill'):
        art[name] = progress_art(name)
    for name in GLYPHS:
        art['craft_'+name] = glyph(name)
    for name,image in art.items():
        border = (0,)*4 if name.startswith(('craft_','dial_')) else (12,8,12,8) if name in ('track','fill','blocked_fill') else (24,)*4
        path = output/(name+'.png')
        image.save(path,compress_level=6)
        resources.texture_meta(path,output.parent,image,border)
        image.info['hud_border'] = border
    return art


def region(rect,x,y,w,h):
    a,b,c,d=rect
    return a+c*x,b+d*y,c*w,d*h


def item(im, name, rect):
    with Image.open(concept.ART/'Items'/f'{name}.png') as src:
        image=src.convert('RGBA')
    x,y,w,h=rect
    z=min(w,h)
    hud.paste(im,image,(x+(w-z)/2,y+(h-z)/2,z,z))


def picture(im,art,rect,name):
    hud.paste(im,art['picture'],rect)
    item(im,name,region(rect,.075,.075,.85,.85))


def signal(im,art,rect,glyph_name,title,color):
    x,y,w,h=rect
    z=min(h*.77,w*.18)
    hud.paste(im,hud.tint(art['craft_'+glyph_name],color),(x,y+(h-z)/2,z,z))
    offset=z+h*.12
    hud.text(im,(x+offset,y,w-offset,h),title,h*.78,color)


def command(im,art,rect,title,state='normal',icon=None):
    if state=='pressed':
        rect=region(rect,.04,.04,.92,.92)
    hud.paste(im,art['command_'+state],rect)
    x,y,w,h=rect
    color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    label=region(rect,.04,0,.92,1)
    if icon:
        z=min(h*.58,w*.19); pad=min(h*.15,w*.06)
        hud.paste(im,hud.tint(resources.glyph(icon),color),(x+pad,y+(h-z)/2,z,z))
        label=(x+z+pad*2,y,w-z-pad*2-w*.04,h)
    hud.text(im,label,title,h*.43,color,state!='disabled',True)


def dial(im,art,rect,icon,state='normal'):
    x,y,w,h=rect
    z=min(w,h)*(.92 if state=='pressed' else 1)
    circle=(x+(w-z)/2,y+(h-z)/2,z,z)
    hud.paste(im,art['dial_'+state],circle)
    color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    hud.paste(im,hud.tint(resources.glyph(icon),color),region(circle,.265,.265,.47,.47))


def recipe(im,art,rect,name,title,status,state='normal',available=True,glyph_name=None):
    if state=='pressed':
        rect=region(rect,.04,.04,.92,.92)
    x,y,w,h=rect
    hud.paste(im,art['card_'+state],rect)
    z=min(h*.84,w*.27); pad=h*.08
    picture(im,art,(x+pad,y+pad,z,z),name)
    content=(x+pad*2+z,y,w-pad*2-z-max(pad,w*.035),h)
    hud.text(im,region(content,0,.09,1,.43),title,h*.34,bold=True)
    signal(im,art,region(content,0,.53,1,.38),glyph_name or ('ready' if available else 'shortage'),
           status,READY if available else MISSING)


def requirement(im,art,rect,name,title,available,required):
    state='unused' if not required else 'enough' if available>=required else 'missing'
    hud.paste(im,art[state],rect)
    x,y,w,h=rect
    z=min(w*.29,h*.66); pad=w*.055
    item(im,name,(x+pad,y+h*.11,z,z))
    content=(x+pad*1.4+z,y,w-pad*2.4-z,h)
    hud.text(im,region(content,0,.06,1,.38),title,h*.28,concept.MUTED)
    hud.text(im,region(content,0,.46,1,.42),'—' if not required else f'{available} / {required}',
             h*.32,concept.MUTED if not required else READY if available>=required else MISSING,True)


def progress(im,art,rect,fraction,blocked=False,phase=.6):
    hud.paste(im,art['track'],rect)
    fill=region(rect,.018,.13,.964*fraction,.74)
    if fraction<=0: return
    hud.paste(im,art['blocked_fill' if blocked else 'fill'],fill)
    if not blocked and fraction<1:
        x,y,w,h=fill; z=min(w,h*7)
        with Image.open(concept.ART/'Components/feedback_sheen.png') as src:
            sheen=src.convert('RGBA')
        hud.paste(im,sheen,(x+(w-z)*phase,y,z,h))


def job(im,art,rect,name,title,status,fraction,running=False,blocked=False,state='normal'):
    x,y,w,h=rect
    hud.paste(im,art['card_'+state],rect)
    z=min(w*.3,h*.46)
    picture(im,art,(x+w*.05,y+h*.06,z,z),name)
    access.text(im,(x+w*.08+z,y+h*.06,w*.875-z,h*.47),title,round(h*.26),centered=True)
    signal(im,art,region(rect,.07,.53,.86,.23),'shortage' if blocked else 'work' if running else 'waiting',
           status,MISSING if blocked else concept.AMBER if running else concept.MUTED)
    progress(im,art,region(rect,.055,.79,.89,.11),fraction,blocked)


def empty(im,art,rect,title):
    hud.paste(im,art['empty'],rect)
    x,y,w,h=rect; z=min(w*.25,h*.43)
    hud.paste(im,hud.tint(art['craft_blueprint'],concept.MUTED),(x+(w-z)/2,y+h*.1,z,z))
    hud.text(im,region(rect,.04,.57,.92,.29),title,h*.22,concept.MUTED,centered=True)


def preview(art,size=(1600,900),blocked=False):
    w,h=size
    with Image.open(hud.menu.MENU/'panorama.png') as src:
        im=ImageOps.fit(src,size,method=hud.SAMPLE).convert('RGBA')
    im.alpha_composite(Image.new('RGBA',size,(10,15,16,224)))
    def r(x,y,a,b): return x*w,y*h,a*w,b*h
    u=min(h,w*.75); gap=u*.012
    for i,(icon,title) in enumerate([('bag','Инвентарь'),('hammer','Закрыть крафт'),('build','Строить'),(None,None),('map','Карта'),('pause','Меню')]):
        if not icon: continue
        rect=(gap+i*((w-7*gap)/6+gap),gap,(w-7*gap)/6,u*.085)
        x,y,a,b=rect
        state='active' if i==1 else 'normal'
        with Image.open(hud.HUD/f'nav_{state}.png') as src:
            sprite=src.convert('RGBA'); sprite.info['hud_border']=(24,)*4
        hud.paste(im,sprite,rect)
        z=min(b*.54,a*.19)
        hud.paste(im,hud.tint(resources.glyph(icon),concept.AMBER if state=='active' else concept.TEXT),(x+b*.13,y+(b-z)/2,z,z))
        hud.text(im,(x+z+b*.2,y,a-z-b*.32,b),title,b*.39,concept.AMBER if state=='active' else concept.TEXT,True,True)
    for i,(icon,title) in enumerate(zip(('bag','hammer','attack','forge','crate','shield'),('Все','Инструменты','Оружие','Станции','Хранение','Защита'))):
        command(im,art,r(.025+i*.16,.12,.15,.085),title,'active' if i==0 else 'normal',icon)
    command(im,art,r(.025,.218,.395,.083),'Поиск по названию',icon='search')
    command(im,art,r(.43,.218,.115,.083),'Сбросить','disabled','close')
    samples=[
        ('stone_axe','Топор','Доступно','normal',True,None),
        ('stone_pickaxe','Кирка','Доступно','active',True,None),
        ('research_table','Исследовательский стол','Не хватает материалов','disabled',False,None),
        ('weapon_forge','Кузница','Не хватает материалов','disabled',False,None),
        ('building_hammer','Молоток','Не изучено','disabled',False,'blueprint'),
        ('wooden_storage','Деревянный ящик','Не изучено','disabled',False,'blueprint'),
    ]
    for i,data in enumerate(samples):
        recipe(im,art,r(.025+i%2*.263,.315+i//2*.118,.257,.11),*data)
    command(im,art,r(.025,.675,.17,.075),'Назад','disabled','back')
    hud.text(im,r(.20,.675,.17,.075),'1 / 3  •  14',h*.03,centered=True)
    command(im,art,r(.375,.675,.17,.075),'Далее',icon='arrow')
    hud.paste(im,art['panel'],r(.56,.218,.415,.532))
    header=r(.573,.225,.389,.137)
    z=min(header[3],header[2]*.28)
    picture(im,art,(header[0],header[1]+(header[3]-z)/2,z,z),'stone_pickaxe')
    x=.573+(z/header[2]+.025)*.389
    hud.text(im,r(x,.225,.962-x,.06),'Кирка',h*.04,concept.AMBER,True,True)
    access.text(im,r(x,.29,.962-x,.072),'Инструмент для добычи камня и руды.',round(h*.03),centered=True)
    signal(im,art,r(.573,.37,.389,.045),'work','Изготовление вручную  •  Запас / расход',concept.MUTED)
    counts=(('wood','Дерево',85,40),('stone','Камень',45 if blocked else 90,60),('metal','Металл',12,0))
    for i,data in enumerate(counts): requirement(im,art,r(.573+i*.13,.423,.127,.105),*data)
    signal(im,art,r(.573,.535,.389,.041),'waiting','Время: 30 сек.  •  Выход: 2',concept.MUTED)
    for i,title in enumerate(('−','2','+','Макс.')):
        rect=r(.573+i*.098,.584,.095,.076)
        if i==1:
            hud.paste(im,art['picture'],rect); hud.text(im,rect,title,h*.044,bold=True,centered=True)
        elif i in (0,2): dial(im,art,rect,'minus' if i==0 else 'plus')
        else: command(im,art,rect,title)
    command(im,art,r(.573,.669,.389,.073),'Не хватает материалов' if blocked else 'В очередь ×2',
            'disabled' if blocked else 'active','hammer')
    rect=r(.025,.758,.95,.065)
    hud.paste(im,art['missing' if blocked else 'panel'],rect)
    hud.text(im,rect,'Не хватает материалов' if blocked else 'Очередь: 3 / 5',h*.034,centered=True)
    for i in range(5):
        rect=r(.025+i*.146,.835,.14,.14)
        if i==0: job(im,art,rect,'stone_axe','Топор','Нет места' if blocked else '4 с',1 if blocked else .6,True,blocked)
        elif i==1: job(im,art,rect,'bandage','Бинт','Ожидает',0,state='active')
        elif i==2: job(im,art,rect,'stone_pickaxe','Кирка','Ожидает',0)
        else: empty(im,art,rect,'Свободно')
    command(im,art,r(.765,.835,.21,.14),'Отменить задание','active','close')
    return im.convert('RGB')


def sheet(art):
    im=concept.texture(concept.grad((1500,1050),'#354640','#172522'),12)
    concept.label(im,(36,28),'Крафт • Карточки, требования и очередь',32,bold=True)
    for i,state in enumerate(STATES):
        x=35+i*365
        concept.label(im,(x,94),resources.STATE_LABELS[i],24,concept.MUTED)
        recipe(im,art,(x,137,340,112),'stone_pickaxe','Кирка','Не изучено' if i==3 else 'Доступно',state,i!=3,'blueprint' if i==3 else None)
        command(im,art,(x,267,255,74),'В очередь ×2',state,'hammer')
        dial(im,art,(x+265,267,75,74),'plus',state)
    concept.label(im,(36,378),'Материалы',27,bold=True)
    for i,data in enumerate([('wood','Дерево',85,40),('stone','Камень',45,60),('metal','Металл',12,0)]):
        requirement(im,art,(36+i*365,422,340,108),*data)
    picture(im,art,(1165,406,155,155),'stone_pickaxe')
    concept.label(im,(36,575),'Изготовление • Последовательные кадры прогресса',27,bold=True)
    for i,fraction in enumerate((0,.24,.63,1)):
        job(im,art,(36+i*365,620,340,145),'stone_axe','Топор',
            '10 с' if i==0 else '8 с' if i==1 else '4 с' if i==2 else 'Нет места',fraction,True,i==3)
    for i,name in enumerate(GLYPHS):
        hud.paste(im,hud.tint(art['craft_'+name],concept.AMBER),(38+i*140,821,78,78))
    empty(im,art,(795,799,300,155),'Свободно')
    job(im,art,(1130,799,332,155),'bandage','Бинт','Ожидает',0,state='active')
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=ART)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    art=export(args.assets)
    args.previews.mkdir(parents=True,exist_ok=True)
    for name,image in [('27-crafting.png',preview(art)),('28-crafting-blocked.png',preview(art,(1600,740),True)),('29-crafting-components.png',sheet(art))]:
        image.save(args.previews/name,compress_level=6)

if __name__=='__main__':
    main()
