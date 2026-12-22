#!/usr/bin/env python3
"""D11 workshop plates, engraved station symbols and mobile screen studies."""
import argparse
from pathlib import Path
from PIL import Image, ImageDraw

import author_ui_concept as concept
import author_ui_resources as resources
import author_access_ui as access
import author_gameplay_hud as hud
import author_craft_ui as craft

ART = concept.ART / 'Stations'
STATES = resources.STATES
GLYPHS = ('box', 'furnace', 'forge', 'research', 'claim', 'ore', 'fuel', 'product',
          'charcoal', 'power', 'transfer', 'save', 'upgrade', 'locked', 'back', 'next', 'learned')
NAMES = ('Ящик', 'Печь', 'Кузница', 'Исследование', 'Сердце дома',
         'Сырьё', 'Топливо', 'Продукт', 'Уголь', 'Питание', 'Перенос',
         'Сохранить', 'Улучшить', 'Заперто', 'Назад', 'Далее', 'Изучено')
COLORS = {'normal': ('#35443F','#182925','#82988A'),
          'pressed': ('#4C422F','#252C25','#F2D2A0'),
          'active': ('#58472D','#302D24','#E5B574'),
          'disabled': ('#303A37','#202A27','#6A7B71')}


def plate(kind, state):
    size = {'card': (320, 192), 'command': (320, 96), 'panel': (320, 288)}[kind]
    top, bottom, edge = COLORS[state]
    im = access.plate(size, edge, top, bottom, 245 if kind != 'panel' else 234)
    d = ImageDraw.Draw(im)
    w, h = size
    for x, direction in ((13, 1), (w-14, -1)):
        for y, dy in ((13, 1), (h-17, -1)):
            d.line([(x, y+dy*8), (x, y), (x+direction*9, y)], fill=edge, width=2)
            d.ellipse((x+direction*7-1,y-1,x+direction*7+1,y+1),fill=edge)
    if kind == 'card':
        # Recessed industrial nameplate with an etched technical grid.
        grid=Image.new('RGBA',im.size)
        g=ImageDraw.Draw(grid)
        for x in range(28,w-25,16):
            g.line((x,25,x,h-26),fill=(150,175,154,22),width=1)
        for y in range(27,h-25,16):
            g.line((26,y,w-27,y),fill=(150,175,154,22),width=1)
        im.alpha_composite(grid)
    if kind == 'command':
        d.line((26,h-15,w-27,h-15),fill=edge,width=2)
    if kind == 'panel':
        d.line((28,10,w-29,10),fill=edge,width=2)
    return im


def dial(state):
    im=craft.dial_art(state)
    d=ImageDraw.Draw(im)
    edge=COLORS[state][2]
    # Two opposed brass retaining clips and a narrow instrument-scale arc.
    for box in ((16,54,23,85),(120,54,127,85)):
        d.rounded_rectangle(box,3,fill='#25342D',outline=edge,width=2)
    d.arc((19,17,125,123),205,335,fill=edge,width=2)
    for x,y in ((42,23),(72,16),(101,23),(72,126)):
        d.ellipse((x-2,y-2,x+2,y+2),fill=edge)
    return im


def progress_art(name):
    size=(256,32)
    top,bottom,edge={
        'track':('#24332F','#101A18','#778C7D'),
        'fill':('#F4CD82','#A35B2A','#FFDA9D'),
        'blocked_fill':('#E6A58F','#974F3F','#F4C0AA'),
    }[name]
    im=concept.grad(size,top,bottom)
    im.putalpha(concept.rounded_mask(size,8))
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((0,0,255,31),8,outline=edge,width=2)
    d.line((10,5,246,5),fill=edge,width=2)
    for x in range(18,245,17):
        d.line((x,10,x,22),fill=edge if name=='track' else bottom,width=2)
    return im


def glyph(name):
    """Hand-drawn small pictograms with restrained engraved linework."""
    s=4
    im=Image.new('RGBA',(64*s,64*s))
    d=ImageDraw.Draw(im)
    def line(points,width=3):
        d.line([(round(x*s),round(y*s)) for x,y in points],fill='white',width=width*s,joint='curve')
    def poly(points):
        d.polygon([(x*s,y*s) for x,y in points],fill='white')
    def ring(box,width=3):
        d.ellipse(tuple(v*s for v in box),outline='white',width=width*s)
    if name == 'box':
        line([(5,20),(32,8),(59,20),(59,49),(32,59),(5,47),(5,20),(32,32),(59,20)])
        line([(32,32),(32,59),(32,32),(18,26),(18,52)],2)
        line([(12,36),(26,42),(26,48),(12,42),(12,36)],2)
        line([(18,14),(45,26)],2)
    elif name == 'furnace':
        line([(9,56),(9,29),(15,17),(25,12),(25,5),(39,5),(39,12),(49,17),(55,29),(55,56),(9,56)])
        line([(17,49),(17,35),(22,28),(42,28),(47,35),(47,49),(17,49)],2)
        poly([(24,45),(23,38),(30,31),(30,38),(36,34),(42,44),(36,48),(28,48)])
        line([(9,25),(18,25)],2);line([(45,25),(55,25)],2)
    elif name == 'forge':
        poly([(4,22),(59,22),(53,30),(38,35),(38,45),(48,49),(48,55),(16,55),(16,49),(26,45),(26,35),(12,31)])
        line([(11,9),(20,17),(27,9),(18,3),(11,9)],3)
        line([(24,16),(40,3)],4)
    elif name == 'research':
        line([(8,22),(56,22),(56,31),(8,31),(8,22),(12,31),(12,56),(20,56),(20,31)])
        line([(44,31),(44,56),(52,56),(52,31),(44,31)])
        line([(18,8),(44,8),(48,13),(48,21),(18,21),(18,8)],2)
        line([(24,13),(40,13),(40,18),(24,18)],2)
        line([(21,45),(43,45)],4)
    elif name == 'claim':
        line([(5,27),(32,7),(59,27),(54,33),(32,16),(10,33),(5,27)])
        line([(13,32),(13,56),(51,56),(51,32)])
        line([(25,56),(25,37),(39,37),(39,56)])
        ring((26,22,38,34),2)
        line([(30,26),(34,30)],2)
    elif name == 'ore':
        line([(6,41),(17,18),(37,10),(58,29),(52,51),(26,57),(6,41)])
        line([(17,18),(29,34),(58,29),(29,34),(26,57)],2)
        line([(37,10),(29,34)],2)
    elif name == 'fuel':
        for x,y in ((8,29),(25,18),(19,37)):
            line([(x,y),(x+31,y-13),(x+39,y-4),(x+8,y+9)],6)
            ring((x-2,y-2,x+10,y+10),2)
    elif name == 'product':
        line([(8,28),(32,15),(56,28),(50,46),(32,55),(14,46),(8,28)])
        line([(8,28),(32,38),(56,28),(32,38),(32,55)],2)
    elif name == 'charcoal':
        for points in ([(7,36),(19,23),(33,29),(31,48),(15,51),(7,36)],
                       [(28,25),(40,11),(54,18),(60,35),(43,42),(28,25)],
                       [(31,49),(43,42),(57,48),(51,58),(34,58),(31,49)]):
            line(points,3)
    elif name == 'power':
        line([(32,5),(32,29)],5)
        d.arc((10*s,10*s,54*s,54*s),-62,242,fill='white',width=4*s)
    elif name == 'transfer':
        line([(7,19),(53,19),(43,9),(53,19),(43,29)],4)
        line([(57,44),(11,44),(21,34),(11,44),(21,54)],4)
    elif name == 'save':
        line([(10,8),(49,8),(56,15),(56,56),(10,56),(10,8),(19,8),(19,24),(45,24),(45,8)])
        line([(20,56),(20,35),(46,35),(46,56)],3)
    elif name == 'upgrade':
        line([(12,37),(32,17),(52,37),(32,17),(32,57)],5)
        line([(20,10),(44,10)],3)
    elif name == 'locked':
        line([(18,27),(18,15),(25,7),(39,7),(46,15),(46,27)])
        line([(12,27),(52,27),(52,56),(12,56),(12,27)])
        ring((28,34,36,42),3);line([(32,42),(32,49)],3)
    elif name in ('back','next'):
        points=[(39,12),(19,32),(39,52)]
        line(points if name=='back' else [(64-x,y) for x,y in points],5)
    elif name == 'learned':
        ring((7,7,57,57));line([(18,32),(28,42),(47,22)],5)
    return im.resize((128,128),concept.RESAMPLE.LANCZOS)


def export(output):
    output.mkdir(parents=True,exist_ok=True)
    resources.folder_meta(output,output.parent)
    art={}
    for state in STATES:
        for family in ('card','command'):
            art[f'{family}_{state}']=plate(family,state)
        art['dial_'+state]=dial(state)
    art['panel']=plate('panel','normal')
    for name in ('track','fill','blocked_fill'):
        art[name]=progress_art(name)
    for name in GLYPHS:
        art['station_'+name]=glyph(name)
    for name,image in art.items():
        border=(0,)*4 if name.startswith(('station_','dial_')) else (12,8,12,8) if name in ('track','fill','blocked_fill') else (24,)*4
        path=output/(name+'.png')
        image.save(path,compress_level=6)
        resources.texture_meta(path,output.parent,image,border)
        image.info['hud_border']=border
    return art


def command(im,art,rect,title,icon,state='normal'):
    if state=='pressed':
        rect=craft.region(rect,.04,.04,.92,.92)
    x,y,w,h=rect
    hud.paste(im,art['command_'+state],rect)
    z=min(h*.84,w*.22)
    color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    hud.paste(im,art['dial_'+state],(x+h*.08,y+(h-z)/2,z,z))
    hud.paste(im,hud.tint(art['station_'+icon],color),(x+h*.08+z*.25,y+(h-z)/2+z*.25,z*.5,z*.5))
    hud.text(im,(x+h*.16+z,y,w-h*.24-z,h),title,h*.39,color,True,True)


def heading(im,title,subtitle):
    concept.label(im,(44,31),title,38,bold=True)
    concept.label(im,(46,85),subtitle,22,concept.MUTED)


def base(size=(1600,900)):
    return concept.texture(concept.grad(size,'#38463E','#142321'),9)


def sheet(art):
    im=base((1600,1020));heading(im,'Станции • Полевые мастерские','Гравированные знаки, секции хранения и состояния инструментов')
    for i,(name,title) in enumerate(zip(GLYPHS,NAMES)):
        x=44+i%9*168;y=145+i//9*150
        hud.paste(im,art['dial_normal'],(x+32,y,98,98))
        hud.paste(im,hud.tint(art['station_'+name],concept.AMBER),(x+56,y+24,50,50))
        hud.text(im,(x,y+100,162,36),title,20,centered=True)
    for i,state in enumerate(STATES):
        x=44+i*382
        hud.text(im,(x,461,360,40),resources.STATE_LABELS[i],24,concept.MUTED,centered=True)
        command(im,art,(x,510,360,78),'Запустить печь','power',state)
        hud.paste(im,art['card_'+state],(x,610,360,192))
        craft.item(im,'wooden_storage',(x+100,625,160,140))
        hud.text(im,(x,753,360,38),'Ящик',24,centered=True)
    for i,(title,fraction,blocked) in enumerate((('Обработка • 12 с',.6,False),('Освободите выход',1,True),('Печь выключена',0,False))):
        x=44+i*508
        hud.text(im,(x,850,490,40),title,26,centered=True)
        craft.progress(im,art,(x,905,490,25),fraction,blocked)
    return im.convert('RGB')


def workshop(art):
    im=base();heading(im,'Печь и хранилища','Секции обработки, вместимость, расход ресурсов и обслуживание дома')
    for x,title,icon in ((44,'Печь','furnace'),(560,'Деревянный ящик','box'),(1076,'Сердце дома','claim')):
        hud.paste(im,art['panel'],(x,142,480,704))
        command(im,art,(x+15,158,450,58),title,icon)
        command(im,art,(x+15,228,450,57),'Сохранить имя','save')
        if icon=='furnace':
            for i,(role,item,count,sign) in enumerate(zip(NAMES[5:9],('iron_ore','wood','metal','charcoal'),(24,16,5,2),GLYPHS[5:9])):
                a=x+16+i%2*228;b=306+i//2*155
                hud.paste(im,art['card_active' if i<2 else 'card_normal'],(a,b,218,141))
                hud.text(im,(a+8,b+4,202,31),role,21,concept.AMBER,True,True)
                craft.item(im,item,(a+55,b+35,106,98))
                hud.text(im,(a+145,b+104,64,28),'×'+str(count),24,bold=True,centered=True)
            hud.text(im,(x+16,617,448,27),'10 сырья + 5 дерева → 5 продукта + 2 угля',19,centered=True)
            command(im,art,(x+15,651,450,58),'Остановить печь','power','active')
            hud.text(im,(x+15,722,450,34),'Обработка • 12 с',24,concept.AMBER,True,True)
            craft.progress(im,art,(x+18,763,444,20),.60)
        else:
            hud.text(im,(x+16,294,448,36),'Занято 7 / '+('30' if icon=='box' else '20'),24,centered=True)
            for i in range(12):
                a=x+16+i%4*113;b=338+i//4*92
                hud.paste(im,art['card_normal'],(a,b,105,84))
                if i<7:
                    craft.item(im,('wood','stone','metal')[i%3],(a+20,b+3,64,63))
                    hud.text(im,(a+52,b+59,49,22),'×'+str(30+i*5),17,bold=True,centered=True)
            command(im,art,(x+15,620,450,57),'Страница 1 / '+('3' if icon=='box' else '2'),'next')
            command(im,art,(x+15,688,450,56),'Перенести предмет','transfer','active')
            if icon=='box':
                command(im,art,(x+15,758,450,56),'До 48: 60 дерева, 30 камня','upgrade')
            else:
                hud.text(im,(x+15,755,450,30),'Прочность 210 / 250 • Запас: 36 ч',20,centered=True)
                craft.progress(im,art,(x+20,790,440,13),.84)
    return im.convert('RGB')


def research(art):
    im=base();heading(im,'Исследовательский стол и кузница','Изучение рецептов и требования к изготовлению оружия')
    hud.paste(im,art['panel'],(44,144,1000,700))
    command(im,art,(64,165,960,72),'Исследовательский стол','research')
    hud.text(im,(64,252,960,54),'Дерево 82 / 50     Камень 30 / 25',30,craft.READY,True,True)
    for i,(title,item,name,status,state) in enumerate(zip(('Строительство','Хозяйство','Оружие'),('building_hammer','wooden_storage','wooden_spear'),('Молоток','Деревянный ящик','Деревянное копьё'),('Изучено','Можно изучить','Можно изучить'),('normal','active','normal'))):
        x=66+i*321
        hud.paste(im,art['card_'+state],(x,330,307,374))
        hud.text(im,(x+6,343,295,49),title,26,concept.AMBER,True,True)
        craft.item(im,item,(x+49,405,210,210))
        hud.text(im,(x+8,620,291,39),name,24,bold=True,centered=True)
        hud.text(im,(x+8,660,291,32),status,21,craft.READY,centered=True)
    command(im,art,(330,748,430,72),'Изучить рецепт','research','active')
    hud.paste(im,art['panel'],(1070,144,486,700))
    command(im,art,(1090,166,446,72),'Кузница','forge','active')
    craft.item(im,'weapon_forge',(1185,255,255,255))
    hud.text(im,(1100,513,425,57),'Кузница рядом',32,craft.READY,True,True)
    command(im,art,(1090,596,446,70),'Оружие','forge','active')
    hud.text(im,(1095,687,436,50),'Рецепты и требования',26,centered=True)
    command(im,art,(1090,753,446,62),'Требуется кузница','forge','disabled')
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=ART)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    art=export(args.assets);args.previews.mkdir(parents=True,exist_ok=True)
    for name,image in [('34-station-storage.png',workshop(art)),('35-station-research.png',research(art)),('36-station-components.png',sheet(art))]:
        image.save(args.previews/name,compress_level=6)


if __name__=='__main__':
    main()
