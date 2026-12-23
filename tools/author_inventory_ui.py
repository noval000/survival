#!/usr/bin/env python3
"""D08 field-pack artwork, reproducible Unity sprites and illustrative layouts."""
import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources
import author_access_ui as access
import author_gameplay_hud as hud

ART = concept.ART / 'Inventory'
STATES = resources.STATES
EQUIPMENT = ('head', 'face', 'body', 'hands', 'legs', 'feet', 'pack', 'accessory')
NAMES = ('Голова', 'Лицо', 'Тело', 'Руки', 'Ноги', 'Ступни', 'Рюкзак', 'Аксессуар')
COLORS = {'normal': ('#34443F', '#1B2827', '#788B80'),
          'pressed': ('#544738', '#292D26', '#F0C78C'),
          'active': ('#514936', '#26352C', '#E5B574'),
          'disabled': ('#303A37', '#232C2B', '#626F68')}


def surface(family, state):
    size = {'slot': (160, 160), 'equipment': (160, 160), 'action': (320, 96)}[family]
    top, bottom, edge = COLORS[state]
    w, h = size
    im = access.plate(size, edge, top, bottom, 246)
    d = ImageDraw.Draw(im)
    if family == 'equipment':
        # Recessed textile-lined compartment, with a sealed corner.
        for x in range(22, w-22, 7):
            d.line((x, 25, x, h-26), fill=(64, 77, 70, 235), width=1)
        d.rounded_rectangle((13, 13, w-14, h-16), 10, outline=(0, 0, 0, 105), width=3)
    elif family == 'slot':
        for x, direction in ((14, 1), (w-15, -1)):
            for y, dy in ((15, 1), (h-19, -1)):
                d.line([(x, y+dy*13), (x, y), (x+direction*13, y)], fill=edge, width=3)
        if state == 'active':
            d.rounded_rectangle((29, h-16, w-30, h-13), 1, fill=edge)
    else:
        d.line((23, h-17, w-24, h-17), fill=edge, width=2)
        d.line((17, 26, 17, h-27), fill=edge, width=3)
    return im


def frame(kind):
    if kind == 'panel':
        im = access.plate((384, 288), '#82958A', '#34433E', '#152422', 248)
        d = ImageDraw.Draw(im)
        for x in (13, 370):
            d.line((x, 26, x, 259), fill=(143, 166, 149, 100), width=2)
        d.line((24, 6, 359, 6), fill='#B4B49A', width=2)
        return im
    if kind == 'detail':
        im = access.plate((256, 224), '#9D9F84', '#35453E', '#1D2926', 251)
        d = ImageDraw.Draw(im)
        for x in (16, 239):
            d.line((x, 30, x, 190), fill=(178, 191, 170, 105), width=2)
        return im
    if kind == 'badge':
        return access.plate((128, 48), '#687B70', '#263631', '#14201E', 252)
    if kind == 'lift':
        return access.plate((160, 160), '#F2CC89', '#514B37', '#1B2B26', 255)
    color = '#B9D49B' if kind == 'target' else '#EAA38D'
    im = Image.new('RGBA', (160, 160))
    glow = Image.new('RGBA', im.size)
    ImageDraw.Draw(glow).rounded_rectangle((5, 5, 154, 151), 12, outline=color, width=7)
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(4)))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((5, 5, 154, 151), 12, outline=color, width=3)
    for x, dx in ((11, 1), (148, -1)):
        for y, dy in ((11, 1), (145, -1)):
            d.line([(x, y+dy*15), (x, y), (x+dx*15, y)], fill=color, width=4)
    return im


def glyph(name):
    """Engraved silhouettes of real field gear, drawn on a 64-unit grid."""
    s = 4
    im = Image.new('RGBA', (64*s, 64*s))
    d = ImageDraw.Draw(im)
    def poly(points, fill='white'):
        d.polygon([(x*s, y*s) for x,y in points], fill=fill)
    def line(points, width=3, fill='white'):
        d.line([(x*s,y*s) for x,y in points], fill=fill, width=width*s, joint='curve')
    def box(b, r=3, fill='white'):
        d.rounded_rectangle(tuple(x*s for x in b), r*s, fill=fill)
    def ellipse(b, fill='white'):
        d.ellipse(tuple(x*s for x in b), fill=fill)
    cut = (0,0,0,0)
    if name == 'head':
        d.pieslice((8*s, 7*s, 56*s, 55*s), 180, 360, fill='white')
        box((5,31,59,39),2)
        line([(18,39),(20,49),(32,55),(45,39)],3)
        line([(28,10),(28,29)],2,cut)
    elif name == 'face':
        box((7,21,57,38),7)
        box((11,24,28,34),4,cut); box((36,24,53,34),4,cut)
        poly([(16,40),(32,34),(48,40),(44,51),(32,56),(20,51)])
        line([(25,45),(39,45)],2,cut)
    elif name == 'body':
        poly([(17,8),(26,8),(32,17),(38,8),(47,8),(58,17),(51,31),(47,28),(47,56),(17,56),(17,28),(13,31),(6,17)])
        line([(32,19),(32,54)],2,cut); box((20,30,29,39),1,cut); box((35,30,44,39),1,cut)
    elif name == 'hands':
        poly([(16,56),(14,43),(6,29),(9,24),(15,26),(21,33),(21,11),(26,8),(30,12),
              (30,24),(34,7),(39,8),(40,24),(45,11),(50,13),(49,29),(53,22),(57,26),(53,44),(45,56)])
        line([(19,48),(47,48)],2,cut)
    elif name == 'legs':
        poly([(16,8),(48,8),(51,26),(48,57),(34,57),(32,31),(30,57),(16,57),(13,26)])
        line([(17,16),(47,16)],2,cut); line([(32,16),(32,25)],2,cut)
        line([(17,30),(25,30),(25,40)],2,cut); line([(47,30),(39,30),(39,40)],2,cut)
    elif name == 'feet':
        poly([(12,9),(33,9),(33,32),(43,38),(53,40),(58,48),(57,54),(9,54),(8,46),(12,36)])
        line([(10,49),(55,49)],2,cut)
        for y in (17,23,29): line([(17,y),(30,y)],2,cut)
    elif name == 'pack':
        box((13,13,51,58),9); box((25,6,39,18),4); box((29,9,35,13),2,cut)
        box((19,21,45,34),4,cut); box((19,38,45,51),4,cut)
        box((7,32,14,50),3); box((50,32,57,50),3)
    elif name == 'accessory':
        box((24,5,40,59),4); ellipse((13,14,51,52)); ellipse((19,20,45,46),cut)
        line([(32,24),(32,33),(39,36)],3)
    elif name == 'empty':
        for x,dx in ((14,1),(50,-1)):
            for y,dy in ((14,1),(50,-1)):
                line([(x,y+dy*9),(x,y),(x+dx*9,y)],2)
        line([(27,32),(37,32)],2)
    elif name == 'inspect':
        d.ellipse((9*s,7*s,43*s,41*s),outline='white',width=4*s)
        line([(39,37),(56,54)],7)
        poly([(21,20),(31,16),(38,24),(29,33),(19,29)])
    else:
        raise ValueError(name)
    return im.resize((128,128),concept.RESAMPLE.LANCZOS)


def export(output):
    output.mkdir(parents=True, exist_ok=True)
    resources.folder_meta(output, output.parent)
    art = {}
    for family in ('slot','equipment','action'):
        for state in STATES:
            art[f'{family}_{state}'] = surface(family,state)
    for name in ('panel','detail','badge','lift','target','blocked'):
        art[name] = frame(name)
    for name in (*EQUIPMENT,'empty','inspect'):
        art['glyph_'+name] = glyph(name)
    for name, image in art.items():
        border = (0,)*4 if name.startswith('glyph_') else (16,12,16,12) if name=='badge' else (24,)*4
        path = output/(name+'.png')
        image.save(path,compress_level=6)
        resources.texture_meta(path,output.parent,image,border)
        image.info['hud_border'] = border
    return art


def icon(im, art, name, rect, color=concept.TEXT):
    hud.paste(im,hud.tint(art['glyph_'+name],color),rect)


def tile(im, art, rect, item=None, amount='', state='normal', quick=False, number=None, wear=None, source=False, lifted=False):
    x,y,w,h = rect
    if quick:
        with Image.open(hud.HUD/f'slot_{state}.png') as src:
            sprite=src.convert('RGBA'); sprite.info['hud_border']=(24,)*4
    else:
        sprite=art['lift' if lifted else 'slot_'+state]
    hud.paste(im,sprite,rect)
    if item:
        with Image.open(concept.ART/'Items'/f'{item}.png') as src:
            picture=src.convert('RGBA')
        if source: picture.putalpha(picture.getchannel('A').point(lambda a:a*45//100))
        z=min(w*.82,h*.69)
        hud.paste(im,picture,(x+(w-z)/2,y+h*.06,z,z))
        hud.paste(im,art['badge'],(x+w*.31,y+h*.73,w*.64,h*.22))
        hud.text(im,(x+w*.35,y+h*.75,w*.55,h*.17),amount,h*.19,concept.TEXT,True,True)
        if wear is not None:
            for name, fraction in [('track',1),('health' if wear<=.25 else 'energy',wear)]:
                with Image.open(hud.HUD/f'{name}.png') as src:
                    hud.paste(im,src.convert('RGBA'),(x+w*.08,y+h*.93,w*.84*fraction,h*.045))
    else:
        z=h*.38
        icon(im,art,'empty',(x+(w-z)/2,y+(h-z)/2,z,z),'#89998F')
    if number is not None:
        hud.text(im,(x+w*.07,y+h*.035,w*.22,h*.19),str(number),h*.17,concept.AMBER if state=='active' else concept.MUTED,True,True)


def equipment(im, art, rect, index, state='disabled'):
    x,y,w,h=rect
    hud.paste(im,art['equipment_'+state],rect)
    z=h*.58
    icon(im,art,EQUIPMENT[index],(x+(w-z)/2,y+h*.05,z,z),concept.DISABLED if state=='disabled' else concept.TEXT)
    if state=='disabled':
        hud.paste(im,hud.tint(resources.glyph('lock'),concept.AMBER),(x+w-h*.26,y+h*.08,h*.19,h*.19))
    hud.text(im,(x+w*.06,y+h*.66,w*.88,h*.24),NAMES[index],h*.23,concept.DISABLED if state=='disabled' else concept.TEXT,True,True)


def action(im,art,rect,name,title,state):
    x,y,w,h=rect
    hud.paste(im,art['action_'+state],rect)
    color=concept.DISABLED if state=='disabled' else concept.TEXT
    z=h*.52
    hud.paste(im,hud.tint(resources.glyph(name),color),(x+h*.13,y+(h-z)/2,z,z))
    hud.text(im,(x+h*.77,y,w-h*.9,h),title,h*.39,color,True,True)


def preview(art,drag=False,size=(1600,900)):
    w,h=size
    with Image.open(hud.menu.MENU/'panorama.png') as src:
        im=ImageOps.fit(src,size,method=hud.SAMPLE).convert('RGBA')
    im.alpha_composite(Image.new('RGBA',size,(8,17,17,177)))
    u=min(h,w*.75); gap=u*.012; top=2*gap+u*.085
    cell=min((w-2*gap)/12.8,(h-gap-top)/7.9); g=cell*.08
    x=(w-12.8*cell)/2; y=top+(h-gap-top-7.9*cell)/2
    panels=[(x,y,2.5*cell,7*cell),(x+2.65*cell,y,6*cell,7*cell),(x+8.8*cell,y,4*cell,7*cell)]
    for p in panels: hud.paste(im,art['panel'],p)
    def row(p,cy,ch,col=0,cols=1):
        return (p[0]+p[2]*col/cols+g/2,p[1]+cy*cell,p[2]/cols-g,ch*cell)
    for i,(name,title) in enumerate([('bag','Закрыть'),('hammer','Крафт'),('build','Строить'),(None,None),('map','Карта'),('pause','Меню')]):
        if not name: continue
        r=(gap+i*((w-7*gap)/6+gap),gap,(w-7*gap)/6,u*.085)
        with Image.open(hud.HUD/f'nav_{"active" if i==0 else "normal"}.png') as src:
            img=src.convert('RGBA'); img.info['hud_border']=(24,)*4
        hud.paste(im,img,r)
        z=min(r[3]*.54,r[2]*.19)
        hud.paste(im,resources.glyph(name),(r[0]+r[3]*.13,r[1]+(r[3]-z)/2,z,z))
        hud.text(im,(r[0]+z+r[3]*.2,r[1],r[2]-z-r[3]*.32,r[3]),title,r[3]*.39,concept.TEXT,True,True)
    eq,pack,side=panels
    for p,title in [(eq,'Экипировка'),(pack,'Инвентарь   12 / 24'),(side,'Предмет')]:
        hud.text(im,row(p,.03,.53),title,cell*.29,concept.AMBER,True,True)
    for i in range(8): equipment(im,art,row(eq,.65+i//2,.92,i%2,2),i)
    access.text(im,row(eq,4.72,1.24),'Ячейки экипировки\nпока недоступны',round(cell*.24),concept.MUTED,False,True)
    action(im,art,row(eq,6.16,.72),'plus','Выдать предметы','normal')
    items=[('wood','×320'),('stone','×147'),('iron_ore','×56'),('metal','×18'),('charcoal','×82'),('bandage','×3'),
           ('berries','×12'),('cooked_berries','×4'),('furnace','×1'),('sleeping_bag','×1'),('lockpick','×2'),('wooden_storage','×1')]
    for i in range(24):
        r=row(pack,.65+i//6,.92,i%6,6)
        item,n=items[i] if i<len(items) else (None,'')
        tile(im,art,r,item,n,'active' if i==0 else 'normal',source=drag and i==0)
        if drag and i==13: hud.paste(im,art['target'],r)
    hud.text(im,row(pack,4.65,.4),'Быстрые слоты • Топор',cell*.23,concept.MUTED,False,True)
    for i,(item,n,wear) in enumerate([('stone_axe','44/60',44/60),('stone_pickaxe','12/60',.2),('wooden_spear','68/80',.85),('drinking_water','×2',None),(None,'',None),(None,'',None)]):
        tile(im,art,row(pack,5.12,.92,i,6),item,n,'active' if i==0 else 'normal',True,i+1,wear)
    for i,(name,title) in enumerate([('split','Разделить'),('drop','Выбросить'),('sort','Сортировать')]):
        action(im,art,row(pack,6.25,.68,i,3),name,title,'normal')
    hud.text(im,row(side,.7,.9),'Дерево',cell*.34,concept.TEXT,True,True)
    r=row(side,1.75,1.95); hud.paste(im,art['detail'],r)
    with Image.open(concept.ART/'Items/wood.png') as src:
        z=r[3]*.87; hud.paste(im,src.convert('RGBA'),(r[0]+(r[2]-z)/2,r[1]+r[3]*.055,z,z))
    access.text(im,row(side,3.9,1.1),'Количество: 320\nВ стопке до 1000',round(cell*.29),concept.TEXT,True,True)
    access.text(im,row(side,5.15,1.65),'Материал для изготовления предметов, построек и топливо для печи.',round(cell*.27),concept.MUTED,False,True)
    footer=(x,y+7.15*cell,12.8*cell,.75*cell); hud.paste(im,art['panel'],footer)
    hud.text(im,footer,'Отпустите над ячейкой для переноса' if drag else 'Выберите ячейку назначения или коснитесь выделенной для отмены',cell*.29,concept.TEXT,False,True)
    if drag:
        dest=row(pack,2.65,.92,1,6); z=cell*1.19
        r=(dest[0]+dest[2]/2-z/2,dest[1]-z-g,z,z)
        tile(im,art,r,'wood','×320','active',lifted=True)
    return im.convert('RGB')


def sheet(art):
    im=concept.texture(concept.grad((1500,1050),'#354640','#172522'),12)
    concept.label(im,(36,28),'Полевой инвентарь • Графика и состояния',32,bold=True)
    for i,state in enumerate(STATES):
        x=310+i*290
        concept.label(im,(x,94),resources.STATE_LABELS[i],25,concept.MUTED)
        z=145*.92 if state=='pressed' else 145
        tile(im,art,(x+(145-z)/2,145+(145-z)/2,z,z),'stone_axe','14/60',state,wear=.23)
        equipment(im,art,(x,312,145,145),6,state)
        action(im,art,(x,475,245,65),'split','Разделить',state)
    for label,y in [('Ячейка',205),('Экипировка',365),('Действие',492)]:
        concept.label(im,(36,y),label,25,bold=True)
    for i in range(8): equipment(im,art,(36+i*180,575,156,135),i)
    for i,(name,label) in enumerate([('normal','Пустая ячейка'),('lift','Перетаскивание'),('target','Назначение'),('blocked','Недоступно')]):
        r=(70+i*350,780,150,150)
        tile(im,art,r,None if i==0 else 'wood','×320',lifted=i==1)
        if i>1:
            hud.paste(im,art[name],r)
            hud.paste(im,hud.tint(resources.glyph('check' if i==2 else 'close'), '#B9D49B' if i==2 else '#EAA38D'),(r[0]+108,r[1]+12,30,30))
        concept.label(im,(r[0],950),label,23)
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--assets',type=Path,default=ART)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    art=export(args.assets)
    args.previews.mkdir(parents=True,exist_ok=True)
    for name,image in [('24-inventory.png',preview(art)),('25-inventory-drag.png',preview(art,True,(1400,680))),('26-inventory-components.png',sheet(art))]:
        image.save(args.previews/name,compress_level=6)

if __name__=='__main__':
    main()
