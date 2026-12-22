#!/usr/bin/env python3
"""D10 field construction kit: hand-drawn isometric timber, material swatches and lock instruments."""
import argparse
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources
import author_access_ui as access
import author_gameplay_hud as hud
import author_craft_ui as craft
import author_inventory_ui as inventory

ART = concept.ART / 'Construction'
STATES = resources.STATES
PIECES = ('foundation', 'wall', 'doorway', 'door', 'roof')
PIECE_NAMES = ('Фундамент', 'Стена', 'Проём', 'Дверь', 'Крыша')
MATERIALS = ('twig', 'timber', 'stone', 'steel', 'concrete')
MATERIAL_NAMES = ('Ветки', 'Дерево', 'Камень', 'Металл', 'Железобетон')
TOOLS = ('rotate', 'place', 'upgrade', 'repair', 'demolish', 'locked', 'unlocked', 'key', 'pick', 'door_open', 'door_closed', 'access', 'blocked', 'clock')
READY, MISSING = craft.READY, craft.MISSING
PALETTE = {
    'normal': ('#354640', '#172725', '#91A499'),
    'pressed': ('#514330', '#252B24', '#F3D1A0'),
    'active': ('#554833', '#292D26', '#E5B574'),
    'disabled': ('#323938', '#202927', '#717F77'),
}


def frame(kind, size, state='normal'):
    top, bottom, edge = PALETTE[state]
    if kind == 'panel':
        top, bottom, edge = '#2C3935', '#142220', '#8F9A85'
    im = access.plate(size, edge, top, bottom, 246 if kind != 'panel' else 231)
    d = ImageDraw.Draw(im)
    w, h = size
    # Stamped angle brackets, pin heads and a recessed lower bevel.
    for x, direction in ((13, 1), (w-14, -1)):
        for y, dy in ((13, 1), (h-18, -1)):
            d.line([(x, y+dy*10), (x, y), (x+direction*10, y)], fill=edge, width=2)
    if kind == 'card':
        d.line((25, h-16, w-26, h-16), fill=edge if state == 'active' else '#45574D', width=2)
    if kind == 'command':
        d.line((w-19, 28, w-19, h-29), fill=edge, width=3)
    return im


def dial(state):
    im = craft.dial_art(state)
    d = ImageDraw.Draw(im)
    edge = PALETTE[state][2]
    for x,y in ((72,12),(72,124),(16,68),(128,68)):
        d.ellipse((x-2,y-2,x+2,y+2), fill=edge)
    return im


def timber_piece(name):
    """Orthographic blocks drawn back to front, with plank seams and end grain."""
    im = Image.new('RGBA', (384,384))
    d = ImageDraw.Draw(im)
    rng = random.Random(39)
    def p(x,y,z):
        return round(192+(x-y)*44), round(218+(x+y)*22-z*48)
    shadow = Image.new('RGBA',im.size)
    ImageDraw.Draw(shadow).ellipse((60,228,324,329),fill=(0,0,0,165))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(13)))
    def beam(x,y,z,w,l,h):
        a,b,c,e = p(x,y,z+h),p(x+w,y,z+h),p(x+w,y+l,z+h),p(x,y+l,z+h)
        f,g,k = p(x+w,y,z),p(x+w,y+l,z),p(x,y+l,z)
        tone=rng.randint(-9,9)
        color=lambda rgb: tuple(max(0,min(255,v+tone)) for v in rgb)
        d.polygon([e,c,g,k],fill=color((113,79,49)),outline='#503822',width=2)
        d.polygon([b,c,g,f],fill=color((83,58,39)),outline='#493523',width=2)
        d.polygon([a,b,c,e],fill=color((177,139,92)),outline='#D0A976',width=2)
        # Grain on the visible top and front faces follows the timber length.
        for t in (.23,.49,.77):
            d.line([p(x+.04*w,y+t*l,z+h),p(x+.58*w,y+t*l+.02*l,z+h),p(x+.96*w,y+t*l,z+h)],fill=color((131,96,63)),width=2)
            d.line([p(x+.04*w,y+l,z+t*h),p(x+.96*w,y+l,z+t*h)],fill=color((147,103,63)),width=1)
    if name in ('foundation','roof'):
        z=.45 if name=='foundation' else 1.25
        if name=='foundation':
            for x,y in ((-1.28,-1.28),(1.05,-1.28),(-1.28,1.05),(1.05,1.05)):
                beam(x,y,-.55,.23,.23,1)
        for y in (-1.35,1.12): beam(-1.5,y,z-.18,3,.23,.24)
        for i in range(8): beam(-1.5,-1.5+i*.375,z,3,.35,.17)
    else:
        # A wall, framed opening and narrow door share the same construction language.
        x0=-1.42 if name!='door' else -.77
        w=-x0*2
        for i in range(9 if name!='door' else 5):
            count=9 if name!='door' else 5
            x=x0+i*w/count
            if name=='doorway' and 2<=i<=6:
                beam(x,-.1,2.1,w/count-.035,.27,.54)
            else:
                beam(x,-.1,-.38,w/count-.035,.27,3.02)
        for z in (-.38,2.48): beam(x0-.08,.15,z,w+.16,.17,.19)
        if name=='doorway': beam(-.86,.14,2.02,1.72,.20,.16)
        if name=='door':
            beam(x0,.15,.65,w,.13,.17)
            beam(x0,.15,1.75,w,.13,.17)
            pt=p(.50,.34,1.13)
            d.ellipse((pt[0]-6,pt[1]-6,pt[0]+6,pt[1]+6),fill='#DEC492',outline='#57452E',width=2)
    # Remove empty projection margins while retaining the complete soft shadow.
    bounds=im.getchannel('A').point(lambda alpha: 255 if alpha>14 else 0).getbbox()
    cropped=im.crop(bounds); cropped.thumbnail((176,176),concept.RESAMPLE.LANCZOS)
    tile=Image.new('RGBA',(192,192));tile.alpha_composite(cropped,((192-cropped.width)//2,(192-cropped.height)//2))
    return tile


def material(name):
    im=Image.new('RGBA',(384,384))
    d=ImageDraw.Draw(im)
    rng=random.Random(39)
    shadow=Image.new('RGBA',im.size)
    ImageDraw.Draw(shadow).ellipse((42,250,342,334),fill=(0,0,0,175))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(12)))
    if name=='twig':
        for i in range(15):
            y=94+i*12
            path=[(55+rng.randint(-10,10),y),(180,y+rng.randint(-18,18)),(320+rng.randint(-12,12),y-23)]
            d.line(path,fill='#543D29',width=15,joint='curve')
            d.line([(x,y-3) for x,y in path],fill=rng.choice(('#A7804B','#C19A65','#8E714A')),width=8,joint='curve')
        for x in (132,258):
            d.line([(x-12,80),(x+18,292)],fill='#D0BE8C',width=15)
            for y in range(91,287,11):d.line((x-12+(y-80)*.14,y,x+1+(y-80)*.14,y-4),fill='#85724E',width=3)
    else:
        top,side,front={'timber':('#B18B61','#6D4A32','#936844'), 'stone':('#9D9F94','#505A57','#717A74'),
                        'steel':('#9BAEB2','#405058','#62777D'),'concrete':('#AFABA0','#72766E','#92958A')}[name]
        d.polygon([(43,145),(191,70),(341,145),(192,222)],fill=top,outline='#D4CCB8',width=3)
        d.polygon([(43,145),(192,222),(192,308),(43,231)],fill=front,outline='#353C35',width=3)
        d.polygon([(192,222),(341,145),(341,231),(192,308)],fill=side,outline='#353C35',width=3)
        for i in range(1,5):
            t=i/5
            if name in ('timber','steel'):
                d.line([(43+149*t,145+77*t),(191+150*t,70+75*t)],fill=side,width=3)
                d.line([(43,145+86*t),(192,222+86*t)],fill=side,width=3)
            elif name=='stone':
                d.line([(43,145+86*t),(192,222+86*t),(341,145+86*t)],fill='#414B46',width=3)
                for j in range(1,3):
                    q=(j+(i%2)*.35)/3
                    d.line([(43+149*q,145+77*q+86*(t-.2)),(43+149*q,145+77*q+86*t)],fill='#414B46',width=3)
        # Fine material flecks on the top face, clipped by the diamond boundaries.
        for i in range(440):
            a,b=rng.random(),rng.random()
            x=43+148*a+149*b; y=145-75*a+77*b
            d.line((x,y,x+rng.randint(1,4),y-1),fill=side,width=1)
        if name=='steel':
            for x,y in ((58,145),(192,82),(325,145),(192,209)):
                d.ellipse((x-5,y-5,x+5,y+5),fill='#293C42',outline='#CAD4D3',width=2)
        if name=='concrete':
            d.line([(118,184),(118,270)],fill='#666E65',width=3)
            d.line([(267,184),(267,270)],fill='#666E65',width=3)
            for x,y in ((72,192),(145,230),(239,230),(313,192)):
                d.ellipse((x-5,y-5,x+5,y+5),fill='#4B534D',outline='#C5C6B8',width=2)
    return im.resize((144,144),concept.RESAMPLE.LANCZOS)


def glyph(name):
    # Engraved workshop symbols drawn at four times resolution.
    im=Image.new('RGBA',(256,256)); d=ImageDraw.Draw(im)
    def line(points,width=4):d.line([(x*4,y*4) for x,y in points],fill='white',width=width*4,joint='curve')
    def poly(points):d.polygon([(x*4,y*4) for x,y in points],fill='white')
    def arc(box,start,end,width=4):d.arc(tuple(v*4 for v in box),start,end,fill='white',width=width*4)
    if name=='rotate':
        arc((9,9,55,55),215,495,5); poly([(7,18),(26,16),(15,33)])
        line([(26,27),(37,27),(37,38),(26,38),(26,27)],3)
    elif name=='place':
        line([(32,5),(32,31)],5); poly([(20,22),(44,22),(32,36)])
        line([(7,39),(32,29),(57,39),(32,52),(7,39),(7,49),(32,60),(57,49),(57,39)],3)
    elif name=='upgrade':
        for y in (8,28):poly([(32,y),(54,y+17),(46,y+24),(32,y+13),(18,y+24),(10,y+17)])
    elif name in ('repair','demolish'):
        poly([(9,7),(28,7),(39,18),(31,28),(22,18),(15,24),(5,14)])
        line([(25,22),(52,54)],7)
        if name=='demolish':line([(8,51),(18,42),(15,56),(28,49)],4)
        else:line([(43,9),(43,25)],4);line([(35,17),(51,17)],4)
    elif name in ('locked','unlocked'):
        if name=='locked':
            arc((18,7,46,35),180,360,5)
            line([(18,21),(18,28)],5);line([(46,21),(46,28)],5)
        else:
            arc((18,3,46,29),180,360,5)
            line([(18,16),(18,28)],5);line([(46,16),(46,19)],5)
        d.rounded_rectangle((11*4,28*4,53*4,58*4),radius=5*4,fill='white')
        d.ellipse((28*4,36*4,36*4,44*4),fill=(0,0,0,0)); d.rectangle((30*4,42*4,34*4,50*4),fill=(0,0,0,0))
    elif name=='key':
        arc((7,6,36,35),0,360,5);line([(31,30),(54,53),(48,59)],6);line([(44,43),(52,35)],5)
    elif name=='pick':
        line([(10,53),(25,40),(50,13),(56,10)],5);line([(12,23),(24,15),(36,23)],4);line([(24,15),(20,9)],4)
    elif name in ('door_open','door_closed'):
        line([(11,57),(11,6),(52,6),(52,57)],4)
        if name=='door_open':line([(12,8),(39,17),(39,53),(12,58),(12,8)],4);line([(33,34),(33,40)],4)
        else:line([(20,14),(44,14),(44,57),(20,57),(20,14)],3);line([(37,34),(37,40)],4)
    elif name in ('access','blocked'):
        line([(32,7),(54,15),(51,39),(44,49),(32,58),(20,49),(13,39),(10,15),(32,7)],4)
        if name=='access':line([(21,31),(29,39),(44,22)],5)
        else:line([(22,24),(42,42)],5);line([(42,24),(22,42)],5)
    elif name=='clock':
        arc((7,7,57,57),0,360,4);line([(32,15),(32,33),(43,38)],5)
    return im.resize((128,128),concept.RESAMPLE.LANCZOS)


def export(output):
    output.mkdir(parents=True,exist_ok=True)
    resources.folder_meta(output,output.parent)
    art={}
    for state in STATES:
        for kind,size in (('card',(320,120)),('command',(320,96))):art[f'{kind}_{state}']=frame(kind,size,state)
        art['dial_'+state]=dial(state)
    art['panel']=frame('panel',(384,288))
    for name in PIECES:art['piece_'+name]=timber_piece(name)
    for name in MATERIALS:art['material_'+name]=material(name)
    for name in TOOLS:art['tool_'+name]=glyph(name)
    for name,source in (('track','track'),('safe_fill','fill'),('risk_fill','blocked_fill')):
        art[name]=craft.progress_art(source)
    art['safe_fill']=concept.grad((256,32),'#D5E4AC','#739452')
    art['safe_fill'].putalpha(concept.rounded_mask((256,32),8))
    d=ImageDraw.Draw(art['safe_fill']);d.rounded_rectangle((0,0,255,31),8,outline='#D8E9AC',width=2)
    for x in range(17,250,12):d.line((x,24,x+6,12),fill=(229,246,193,120),width=2)
    # A green timing window is painted at its exact fractional position in Unity.
    art['pick_zone']=concept.grad((96,40),'#D4E7A8','#6F975D')
    d=ImageDraw.Draw(art['pick_zone']);d.rectangle((0,0,95,39),outline='#EDFACF',width=2)
    for x in range(5,96,13):d.line((x,36,x+12,4),fill=(218,244,183,120),width=2)
    art['pick_marker']=Image.new('RGBA',(24,80))
    d=ImageDraw.Draw(art['pick_marker']);d.polygon([(0,0),(23,0),(16,14),(16,65),(23,79),(0,79),(7,65),(7,14)],fill='#15231F');d.polygon([(3,2),(20,2),(12,13),(14,14),(14,66),(20,77),(3,77),(9,66),(9,14)],fill='#FFF1D4')
    for name,im in art.items():
        border=(24,)*4 if name.startswith(('card_','command_')) or name=='panel' else (12,8,12,8) if name in ('track','safe_fill','risk_fill') else (0,)*4
        path=output/(name+'.png');im.save(path,compress_level=6)
        resources.texture_meta(path,output.parent,im,border);im.info['hud_border']=border
    return art


def row(im,art,rect,title,detail,icon,state='normal',command=False,color=None,meter=None,warning=False):
    if state=='pressed':rect=craft.region(rect,.04,.04,.92,.92)
    x,y,w,h=rect
    hud.paste(im,art[('command_' if command else 'card_')+state],rect)
    z=min(h*.84,w*.22); pad=h*.08
    pic=(x+pad,y+(h-z)/2,z,z)
    fg=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    if command:
        hud.paste(im,art['dial_'+state],pic)
        pic=craft.region(pic,.21,.21,.58,.58)
    image=art[icon]
    if icon.startswith('tool_'):image=hud.tint(image,fg if command else color or fg)
    if state=='disabled' and not icon.startswith('tool_'):image=hud.tint(image,'#C2C2C2')
    hud.paste(im,image,pic)
    text=(x+z+pad*2,y,w-z-pad*3,h)
    hud.text(im,craft.region(text,0,.05,1,.43),title,h*.36,fg,True)
    hud.text(im,craft.region(text,0,.49,1,.27 if meter is not None else .42),detail,h*(.26 if meter is not None else .31),color or concept.MUTED)
    if meter is not None:
        bar=craft.region(text,0,.80,.98,.10)
        hud.paste(im,art['track'],bar)
        hud.paste(im,art['risk_fill' if warning else 'safe_fill'],craft.region(bar,.015,.1,.97*meter,.8))


def picking(im,art,rect,zone,width,phase):
    hud.paste(im,art['card_normal'],rect)
    bar=craft.region(rect,.04,.18,.92,.64)
    hud.paste(im,art['track'],bar)
    hud.paste(im,art['pick_zone'],craft.region(bar,zone-width/2,0,width,1))
    x,y,w,h=bar; marker=max(2,w*.027)
    hud.paste(im,art['pick_marker'],(min(max(x+phase*w-marker/2,x),x+w-marker),y-h*.12,marker,h*1.24))


def draw_context(im,mode):
    w,h=im.size;u=min(h,w*.75);gap=u*.012
    sprites={}
    for name in ('stick_track_normal','stick_knob_normal','action_normal','hud_jump','hud_attack','hud_run','panel','hint','slot_normal','slot_active','track','health','hunger','thirst','energy','hud_heart','hud_food','hud_water','hud_energy'):
        with Image.open(hud.HUD/(name+'.png')) as src:sprites[name]=src.convert('RGBA')
        if name in ('panel','hint','slot_normal','slot_active'):sprites[name].info['hud_border']=(24,)*4
        if name in ('track','health','hunger','thirst','energy'):sprites[name].info['hud_border']=(12,8,12,8)
    radius=min(min(w,h)*.115,min(w*.14,h*.18));envelope=radius*1.4+u*.014
    cx,cy=u*.23,h-envelope-u*.018
    hud.paste(im,sprites['stick_track_normal'],(cx-radius,cy-radius,radius*2,radius*2))
    kr=radius*.36;hud.paste(im,sprites['stick_knob_normal'],(cx-kr,cy-kr,kr*2,kr*2))
    button=u*.12;inset=u*.025;bgap=u*.014
    outer=w-inset-button;bottom=h-inset-button
    hud.action(im,sprites,(outer,bottom,button,button),'jump','Прыжок','normal')
    hud.action(im,sprites,(outer-button-bgap,bottom,button,button),'run','Бег','normal')
    if mode!='build':hud.action(im,sprites,(outer,bottom-button-bgap,button,button),'attack','Удар','normal')
    left=u*.23+envelope+gap;right=w-(2*u*.12*1.4+bgap+inset)-gap
    width=min(right-left,u*.79);cell=(width-5*gap)/6
    x=min(max((w-width)/2,left),right-width);y=h-gap-cell
    label=(x,y-gap-u*.047,width,u*.047)
    hud.paste(im,sprites['hint'],label);hud.text(im,label,'Молоток' if mode!='picking' else 'Отмычка',u*.029,concept.TEXT,True,True)
    items=('building_hammer','wood','stone','metal','lockpick',None) if mode!='picking' else ('lockpick','wood','stone','metal','building_hammer',None)
    inv={}
    for name in ('badge','glyph_empty'):
        with Image.open(inventory.ART/(name+'.png')) as src:inv[name]=src.convert('RGBA')
        if name=='badge':inv[name].info['hud_border']=(24,)*4
    for i,name in enumerate(items):
        rect=(x+i*(cell+gap),y,cell,cell);hud.paste(im,sprites['slot_active' if i==0 else 'slot_normal'],rect)
        if name:
            craft.item(im,name,craft.region(rect,.075,.075,.85,.67))
            hud.paste(im,inv['badge'],craft.region(rect,.26,.745,.67,.17))
            amount=('85/100' if mode!='picking' else '×1') if i==0 else ('×85','×42','×35','×2' if mode!='picking' else '85/100')[i-1]
            hud.text(im,craft.region(rect,.30,.745,.60,.17),amount,cell*.18,concept.TEXT,True,True)
        else:hud.paste(im,hud.tint(inv['glyph_empty'],concept.MUTED),craft.region(rect,.31,.31,.38,.38))
    values=(('Здор.',78,'health','heart'),('Голод',62,'hunger','food'),('Жажда',43,'thirst','water'),('Силы',84,'energy','energy'))
    if mode!='picking':
        compact=(x,label[1]-gap-u*.05,min(width,w*.64-x),u*.05)
        hud.paste(im,sprites['panel'],compact)
        px,py,pw,ph=compact;pad=ph*.10;available=pw-2*pad
        for i,(name,value,kind,icon) in enumerate(values):
            rect=(px+pad+i*available/4,py+pad*.25,available/4,ph-pad*.5)
            a,b,c,d=rect;z=min(d*.67,c*.22)
            hud.paste(im,hud.tint(sprites['hud_'+icon],hud.VITALS[kind][0]),(a,b+(d*.73-z)/2,z,z))
            hud.text(im,(a+z,b,c*.70-z,d*.73),name,d*.50)
            hud.text(im,(a+c*.70,b,c*.30,d*.73),str(value),d*.48,hud.VITALS[kind][0],True,True)
            track=(a+2,b+d*.76,c-4,d*.17);hud.paste(im,sprites['track'],track);hud.paste(im,sprites[kind],craft.region(track,0,0,value/100,1))
    else:
        panel=(gap,2*gap+u*.085,min(w*.32,u*.62),u*.285)
        hud.paste(im,sprites['panel'],panel);px,py,pw,ph=panel;pad=max(gap*.95,ph*.065);row=(ph-2*pad)/7
        for i,(name,value,kind,icon) in enumerate(values):hud.metric(im,sprites,(px+pad,py+pad+i*row,pw-pad*2,row),name,value,kind,icon)
        for i,line in enumerate(('18 °C • Влажность 65%','Ясно • Комфорт 100%','Открытая местность')):
            hud.text(im,(px+pad,py+pad+(i+4)*row,pw-pad*2,row),line,row*.60,concept.MUTED)


def scene(art,mode):
    size=(1600,900);w,h=size
    with Image.open(hud.menu.MENU/'panorama.png') as src:im=ImageOps.fit(src,size,method=hud.SAMPLE).convert('RGBA')
    im.alpha_composite(Image.new('RGBA',size,(10,17,17,94)))
    r=lambda x,y,a,b:(x*w,y*h,a*w,b*h)
    left=lambda i:r(.022,.122+i*.097,.291,.09)
    right=lambda i:r(.687,.236+i*.076,.291,.07)
    def panel(which):hud.paste(im,art['panel'],r(.015,.115,.305,.495) if which=='left' else r(.68,.23,.305,.39))
    for i,(icon,title) in enumerate((('bag','Инвентарь'),('hammer','Крафт'),('build','Выйти' if mode=='build' else 'Строить'),('repair','Улучшение / ремонт'),('map','Карта'),('pause','Меню'))):
        if i==3 and mode!='build':continue
        state='active' if i==2 and mode=='build' else 'normal'
        rect=r(.009+i*.165,.012,.156,.085)
        sprite=hud.plate(state,(384,96),'nav');sprite.info['hud_border']=(24,)*4
        hud.paste(im,sprite,rect);x,y,a,b=rect;z=b*.54
        hud.paste(im,hud.tint(resources.glyph(icon),concept.AMBER if state=='active' else concept.TEXT),(x+b*.13,y+(b-z)/2,z,z))
        hud.text(im,(x+z+b*.2,y,a-z-b*.32,b),title,b*.39,concept.AMBER if state=='active' else concept.TEXT,True,True)
    if mode=='build':
        panel('left');panel('right')
        for i,(name,price) in enumerate(zip(PIECE_NAMES,(50,30,35,25,40))):row(im,art,left(i),name,f'{price} дерева','piece_'+PIECES[i],'active' if i==1 else 'normal',color=READY)
        row(im,art,right(0),'Стена','На краю фундамента','piece_wall','active')
        row(im,art,right(1),'Можно строить','Дерево 85/30','tool_access',color=READY)
        row(im,art,right(2),'Повернуть','Шаг 90° • 90°','tool_rotate',command=True)
        row(im,art,right(3),'Установить','Начальная прочность 50','tool_place','active',True)
    elif mode=='maintenance':
        panel('left');panel('right')
        row(im,art,left(0),'Дверь • Камень','Прочность 340/500','material_stone',color=READY,meter=.68)
        row(im,art,left(1),'Доступ к постройке','Молоток в руках','tool_access',color=READY)
        row(im,art,left(2),'До: Металл','Металл 35/50','material_steel','disabled',True,MISSING)
        row(im,art,left(3),'Ремонт','Камень 42/8','tool_repair',command=True,color=READY)
        row(im,art,left(4),'Подтвердить снос','Осталось 2 с','tool_demolish','active',True,MISSING,meter=.66,warning=True)
        row(im,art,right(0),'Дверь закрыта','Замок 2/3 • Заперт','tool_locked',color=concept.AMBER)
        row(im,art,right(1),'Отпереть замок','Вы управляете замком','tool_unlocked',command=True,color=READY)
        row(im,art,right(2),'Улучшить до 3','Металл 35/75','tool_upgrade','disabled',True,MISSING)
        row(im,art,right(3),'Открыть дверь','Доступ разрешён','tool_door_open','active',True,READY)
    else:
        panel('right')
        row(im,art,right(0),'Взлом замка • уровень 2','Успехи 2/5 • Ошибки 0/2','tool_pick',color=READY,meter=.4)
        picking(im,art,right(1),.59,.14,.56)
        row(im,art,right(2),'Нажать','Когда метка в зелёной зоне','tool_pick','active',True)
        row(im,art,right(3),'Не двигайтесь','Удерживайте замок в прицеле','tool_access')
        row(im,art,right(4),'Время попытки','38 с','tool_clock',meter=38/60)
    draw_context(im,mode)
    hud.paste(im,hud.reticle(),r(.486,.476,.028,.05))
    return im.convert('RGB')


def sheet(art):
    im=concept.texture(concept.grad((1600,1120),'#354640','#172522'),10)
    concept.label(im,(36,28),'Строительство • Полевые конструкции и обслуживание',32,bold=True)
    for i,(name,label) in enumerate(zip(PIECES,PIECE_NAMES)):
        x=36+i*310
        hud.paste(im,art['card_normal'],(x,90,288,228));hud.paste(im,art['piece_'+name],(x+64,94,160,160));hud.text(im,(x+10,256,268,50),label,25,centered=True,bold=True)
    for i,(name,label) in enumerate(zip(MATERIALS,MATERIAL_NAMES)):
        x=36+i*310
        hud.paste(im,art['material_'+name],(x+78,334,132,132));hud.text(im,(x,468,288,36),label,24,centered=True)
    for i,state in enumerate(STATES):
        x=36+i*388
        concept.label(im,(x,544),resources.STATE_LABELS[i],22,concept.MUTED)
        row(im,art,(x,584,366,78),'Установить','Начальная прочность 50','tool_place',state,True)
        row(im,art,(x,674,366,90),'Фундамент','50 дерева','piece_foundation',state,color=MISSING if state=='disabled' else READY)
    for i,name in enumerate(TOOLS):
        x=38+i*110
        hud.paste(im,art['dial_normal'],(x,790,88,88));hud.paste(im,hud.tint(art['tool_'+name],concept.AMBER),(x+19,809,50,50))
    for i,(zone,width,phase) in enumerate(((.35,.20,.29),(.59,.14,.56),(.72,.10,.46))):
        x=36+i*510
        hud.text(im,(x,920,480,34),'Замок • уровень '+str(i+1),24,centered=True)
        picking(im,art,(x,963,480,96),zone,width,phase)
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=ART)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args();art=export(args.assets);args.previews.mkdir(parents=True,exist_ok=True)
    for name,image in [('30-construction.png',scene(art,'build')),('31-maintenance-locks.png',scene(art,'maintenance')),
                       ('32-lockpicking.png',scene(art,'picking')),('33-construction-components.png',sheet(art))]:
        image.save(args.previews/name,compress_level=6)

if __name__=='__main__':main()
