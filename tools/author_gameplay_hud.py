#!/usr/bin/env python3
"""D07: original HUD sprites and landscape studies, using the D01 art direction."""
import argparse
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources
import author_main_menu as menu
import author_access_ui as access
import author_ui_components as components

HUD = concept.ART / 'Hud'
SAMPLE = concept.RESAMPLE.LANCZOS
STATES = resources.STATES
PALETTES = {
    'normal': ('#465651', '#162321', '#9BA99C', 221),
    'pressed': ('#594B37', '#28271F', '#F6CC88', 247),
    'active': ('#514936', '#192923', '#E5B574', 240),
    'disabled': ('#39413E', '#242C2A', '#707B74', 220),
}
VITALS = {'health': ('#EAAA94', '#9C493D'), 'hunger': ('#EBC183', '#A66D36'),
          'thirst': ('#A6D3DD', '#487F91'), 'energy': ('#C4D99D', '#758A4D')}
ICONS = ('attack', 'jump', 'run', 'heart', 'food', 'water', 'energy', 'bleeding')


def disc(state, kind):
    """Layered instrument glass, engraved bezel, directional marks and contact shadow."""
    top, bottom, edge, opacity = PALETTES[state]
    size = 512
    im = Image.new('RGBA', (size, size))
    shadow = Image.new('RGBA', im.size)
    ImageDraw.Draw(shadow).ellipse((19, 29, 493, 503), fill=(0, 0, 0, 184))
    shadow = shadow.filter(ImageFilter.GaussianBlur(10))
    interior = Image.new('L', im.size)
    ImageDraw.Draw(interior).ellipse((20,20,492,492),fill=255)
    shadow.putalpha(ImageChops.subtract(shadow.getchannel('A'),interior))
    im.alpha_composite(shadow)
    if state == 'normal':
        opacity = 205
    radius = 236
    face = concept.texture(concept.grad((radius*2, radius*2), top, bottom, opacity), 15)
    mask = Image.new('L', face.size)
    ImageDraw.Draw(mask).ellipse((0, 0, radius*2-1, radius*2-1), fill=opacity)
    face.putalpha(mask)
    im.alpha_composite(face, (20, 20))
    d = ImageDraw.Draw(im)
    d.ellipse((20,20,492,492), outline=(8,16,16,230), width=7)
    d.ellipse((28,28,484,484), outline=edge, width=4)
    d.arc((35,35,477,477), 208, 332, fill=(242,237,225,155), width=5)
    d.arc((35,35,477,477), 26, 154, fill=(0,0,0,175), width=7)
    d.ellipse((47,47,465,465), outline=(187,198,181,70), width=3)
    if kind == 'stick_track':
        # Open central glass makes terrain visible through the floating base.
        d.ellipse((71,71,441,441), fill=(16,25,24,105), outline=(155,169,152,125), width=4)
        d.ellipse((135,135,377,377), outline=(170,181,165,65), width=3)
        for i in range(32):
            angle = i*math.tau/32
            point = lambda r: (256+math.cos(angle)*r, 256+math.sin(angle)*r)
            d.line((point(191 if i%8 == 0 else 207), point(220)), fill=edge, width=5 if i%8 == 0 else 2)
        for i in range(4):
            angle = i*math.pi/2
            p = lambda r,a: (256+math.cos(a)*r,256+math.sin(a)*r)
            d.polygon([p(172,angle), p(151,angle-.06), p(151,angle+.06)], fill=edge)
    elif kind == 'stick_knob':
        d.ellipse((67,67,445,445), fill=(22,36,33,190), outline=edge, width=4)
        d.arc((76,76,436,436), 205,335, fill=(245,238,216,135), width=9)
        for x in range(202, 321, 27):
            for y in range(202, 321, 27):
                d.ellipse((x-5,y-5,x+5,y+5), fill=(7,15,14,192))
                d.arc((x-5,y-5,x+7,y+7), 12, 150, fill=edge, width=2)
    else:
        d.arc((53,53,459,459), 35, 145, fill=edge, width=6)
        for x in (94, 418):
            d.ellipse((x-4,252,x+4,260), fill=edge)
        if state == 'active':
            d.arc((17,17,495,495), 205,335, fill='#F8D398', width=8)
    return im.resize((256,256), SAMPLE)


def plate(state, size, kind):
    top, bottom, edge, opacity = PALETTES[state]
    w, h = size
    im = access.plate(size, edge, top, bottom, opacity)
    d = ImageDraw.Draw(im)
    if kind == 'nav':
        # Recessed icon bed and a short amber state marker.
        d.line((24, h-16, w-25, h-16), fill=(8,15,14,160), width=2)
        if state == 'active':
            d.line((24,h-16,w-25,h-16),fill=edge,width=3)
    elif kind == 'slot':
        for x, direction in [(16,1),(w-17,-1)]:
            d.line([(x,30),(x,16),(x+direction*16,16)],fill=edge,width=3)
            d.line([(x,h-32),(x,h-19),(x+direction*16,h-19)],fill=edge,width=3)
        if state == 'active':
            d.rounded_rectangle((24,h-17,w-25,h-12),2,fill=concept.AMBER)
    elif kind == 'panel':
        d.line((24,13,w-25,13),fill=(191,204,186,100),width=2)
        d.line((14,24,14,h-27),fill=(158,174,157,120),width=2)
    elif kind == 'hint':
        d.line((15,18,15,h-20),fill=concept.AMBER,width=4)
    return im


def bar(kind):
    size=(192,32)
    im=Image.new('RGBA',size)
    d=ImageDraw.Draw(im)
    if kind=='track':
        d.rounded_rectangle((1,1,190,30),7,fill=(10,18,18,230),outline=(125,147,133,185),width=2)
        d.line((9,5,182,5),fill=(0,0,0,200),width=2)
    else:
        top,bottom=VITALS[kind]
        face=concept.grad((186,26),top,bottom)
        face.putalpha(concept.rounded_mask(face.size,5))
        im.alpha_composite(face,(3,3))
        d=ImageDraw.Draw(im)
        d.rounded_rectangle((3,3,188,28),5,outline=top,width=1)
        d.line((10,7,181,7),fill=(255,247,226,145),width=2)
    return im


def hud_glyph(name):
    """Solid field-instrument signs, drawn on a 64-unit grid with a thin dark keyline."""
    s=4
    im=Image.new('RGBA',(64*s,64*s))
    d=ImageDraw.Draw(im)
    def poly(points):
        d.polygon([(round(x*s),round(y*s)) for x,y in points],fill='white')
    def path(points,width=4,fill='white'):
        d.line([(round(x*s),round(y*s)) for x,y in points],fill=fill,width=round(width*s),joint='curve')
    def ellipse(box,fill='white'):
        d.ellipse(tuple(round(x*s) for x in box),fill=fill)
    if name=='attack':
        poly([(15,53),(14,37),(8,27),(10,18),(17,16),(21,19),(23,11),(30,9),(34,14),
              (38,10),(44,12),(46,17),(51,16),(56,21),(55,38),(46,49),(46,55),(16,55)])
        path([(22,19),(22,29),(30,35),(39,28),(48,28)],3,fill=(0,0,0,0))
        path([(33,15),(33,25)],2.5,fill=(0,0,0,0))
        path([(45,18),(45,25)],2.5,fill=(0,0,0,0))
    elif name=='jump':
        ellipse((27,5,38,16))
        path([(32,20),(32,36),(17,47)],5)
        path([(32,35),(47,47)],5)
        path([(32,25),(18,15),(12,7)],4)
        path([(32,25),(46,15),(52,7)],4)
        path([(10,56),(54,56)],3)
    elif name=='run':
        ellipse((35,5,47,17))
        path([(35,21),(26,35),(40,42),(35,57)],6)
        path([(26,35),(15,48),(5,47)],5)
        path([(34,22),(45,31),(57,25)],5)
        path([(34,22),(20,19),(11,28)],5)
    elif name=='heart':
        poly([(32,55),(9,34),(6,23),(11,13),(21,9),(32,18),(43,9),(53,13),(58,23),(55,34)])
        path([(9,31),(23,31),(29,23),(35,39),(41,31),(55,31)],3,fill=(0,0,0,0))
    elif name=='food':
        poly([(28,10),(39,8),(50,15),(55,27),(50,39),(39,44),(29,40),(23,46),(24,50),(20,55),(14,55),(11,51),(7,51),(7,45),(12,41),(17,42),(24,35),(19,25)])
        path([(34,16),(43,18),(48,25)],3,fill=(0,0,0,0))
    elif name in ('water','bleeding'):
        poly([(32,5),(16,24),(9,38),(12,49),(21,56),(32,59),(43,56),(52,49),(55,38),(48,24)])
        if name=='water':
            path([(20,34),(18,42),(23,49)],4,fill=(0,0,0,0))
        else:
            path([(32,23),(32,43)],5,fill=(0,0,0,0))
            ellipse((29,47,35,53),fill=(0,0,0,0))
    elif name=='energy':
        poly([(34,3),(10,36),(28,36),(24,61),(55,25),(36,25),(42,3)])
    else:
        raise ValueError(name)
    alpha=im.getchannel('A')
    key=Image.new('RGBA',im.size,(5,12,12,0))
    key.putalpha(alpha.filter(ImageFilter.MaxFilter(9)).point(lambda v:v*220//255))
    key.alpha_composite(im)
    return key.resize((128,128),SAMPLE)


def reticle():
    im=Image.new('RGBA',(256,256))
    d=ImageDraw.Draw(im)
    # Four optical ticks. Their centre remains completely unobstructed.
    for width,color in [(17,(6,12,13,220)),(7,'white')]:
        for segment in [(128,28,128,92),(128,164,128,228),(28,128,92,128),(164,128,228,128)]:
            d.line(segment,fill=color,width=width)
        d.ellipse((119,119,137,137),outline=color,width=max(2,width//3))
    return im.resize((128,128),SAMPLE)


def export(output):
    output.mkdir(parents=True,exist_ok=True)
    resources.folder_meta(output,output.parent)
    art={}
    for state in STATES:
        for kind in ('action','stick_track','stick_knob'):
            art[f'{kind}_{state}']=disc(state,kind)
        for kind,size in [('nav',(384,96)),('slot',(160,160))]:
            art[f'{kind}_{state}']=plate(state,size,kind)
    art['panel']=plate('normal',(384,256),'panel')
    art['hint']=plate('active',(320,96),'hint')
    for kind in ('track',*VITALS):
        art[kind]=bar(kind)
    for name in ICONS:
        art['hud_'+name]=hud_glyph(name)
    art['hud_reticle']=reticle()
    for name,im in art.items():
        path=output/(name+'.png')
        im.save(path,compress_level=6)
        border=(24,)*4 if name.startswith(('nav_','slot_')) or name in ('panel','hint') else (12,8,12,8) if name in ('track',*VITALS) else (0,)*4
        resources.texture_meta(path,output.parent,im,border)
        im.info['hud_border'] = border
    return art


def paste(im, graphic, rect):
    x,y,w,h=map(round,rect)
    if w>0 and h>0:
        border = graphic.info.get('hud_border', (0,)*4)
        if border[0]:
            components.slice_sprite(im,graphic,(x,y),(w,h),border)
        else:
            im.alpha_composite(graphic.resize((w,h),SAMPLE),(x,y))


def tint(graphic,color):
    # Preserve dark keyline as in Unity's GUI.color multiplication.
    rgb=ImageChops.multiply(graphic.convert('RGB'),Image.new('RGB',graphic.size,color))
    rgb.putalpha(graphic.getchannel('A'))
    return rgb


def text(im,rect,value,size,color=concept.TEXT,bold=False,centered=False):
    access.text(im,rect,value,max(8,round(size)),color,bold,centered,wrap=False)


def action(im,art,rect,name,title,state):
    x,y,w,h=rect
    paste(im,art['action_'+state],rect)
    color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    z=h*.47
    paste(im,tint(art['hud_'+name],color),(x+(w-z)/2,y+h*.16,z,z))
    text(im,(x+w*.1,y+h*.62,w*.8,h*.22),title,h*.19,color,True,True)


def metric(im,art,rect,name,value,kind,icon,display=None):
    x,y,w,h=rect
    color=VITALS[kind][0]
    z=h*.81
    paste(im,tint(art['hud_'+icon],color),(x,y+(h-z)/2,z,z))
    text(im,(x+z+h*.12,y,w*.48-z-h*.12,h),name,h*.57,concept.TEXT,True)
    track=(x+w*.49,y+h*.35,w*.35,h*.30)
    paste(im,art['track'],track)
    paste(im,art[kind],(track[0],track[1],track[2]*(value if display is None else display)/100,track[3]))
    text(im,(x+w*.86,y,w*.13,h),str(value),h*.63,concept.AMBER if value<=25 else color,True,True)


def preview(art,size=(1600,900),mirrored=False,scale=1,safe=None):
    w,h=size
    # Illustrative scene from D05, explicitly a graphic study rather than a game capture.
    with Image.open(menu.MENU/'panorama.png') as source:
        im=ImageOps.fit(source,size,method=SAMPLE,centering=(.5,.65)).convert('RGBA')
    sx,sy,sw,sh=safe or (0,0,w,h)
    unit=min(sh,sw*.75); gap=unit*.012
    tw=(sw-7*gap)/6; th=unit*.085
    for i,(icon,title) in enumerate([('bag','Инвентарь'),('hammer','Крафт'),('build','Строить'),(None,None),('map','Карта • Б4'),('pause','Меню')]):
        if not icon: continue
        x=sx+gap+i*(tw+gap); y=sy+gap
        paste(im,art['nav_normal'],(x,y,tw,th))
        z=min(th*.54,tw*.19)
        paste(im,resources.glyph(icon),(x+th*.13,y+(th-z)/2,z,z))
        text(im,(x+th*.19+z,y,tw-th*.28-z,th),title,th*.39,concept.TEXT,True,True)
    px=sx+gap; py=sy+gap+th+gap; pw=min(sw*.32,unit*.62); ph=unit*.285
    paste(im,art['panel'],(px,py,pw,ph))
    pad=max(gap*.95,ph*.065); row=(ph-2*pad)/7
    for i,(name,v,kind,icon) in enumerate([('Здоровье',78,'health','heart'),('Голод',62,'hunger','food'),('Жажда',43,'thirst','water'),('Выносливость',24,'energy','energy')]):
        metric(im,art,(px+pad,py+pad+i*row,pw-pad*2,row),name,v,kind,icon)
    for i,line in enumerate(['18 °C • Влажность 65%','Ясно • Комфорт 100%','Открытая местность']):
        text(im,(px+pad,py+pad+(i+4)*row,pw-pad*2,row),line,row*.60,concept.MUTED)
    radius=min(min(sw,sh)*.115,min(sw*.14,sh*.18))*scale
    envelope=min(min(sw,sh)*.115,min(sw*.14,sh*.18))*1.4+unit*.014
    cx=sx+sw-unit*.23 if mirrored else sx+unit*.23; cy=sy+sh-envelope-unit*.018
    paste(im,art['stick_track_active'],(cx-radius,cy-radius,radius*2,radius*2))
    kr=radius*.36; kx=cx+radius*.42; ky=cy-radius*.21
    paste(im,art['stick_knob_pressed'],(kx-kr,ky-kr,kr*2,kr*2))
    button=unit*.12*scale; inset=unit*.025; bgap=unit*.014
    outer=sx+inset if mirrored else sx+sw-inset-button
    inner=outer+button+bgap if mirrored else outer-button-bgap
    bottom=sy+sh-inset-button
    action(im,art,(outer,bottom,button,button),'jump','Прыжок','normal')
    action(im,art,(outer,bottom-button-bgap,button,button),'attack','Удар','pressed')
    action(im,art,(inner,bottom,button,button),'run','Бег','disabled')
    # Quickbar reserves the maximum thumb envelopes, as GameplayHudLayout does.
    maxbutton=unit*.12*1.4
    reserve=2*maxbutton+bgap+inset
    left=sx+(reserve if mirrored else unit*.23+envelope)+gap
    right=sx+sw-(unit*.23+envelope if mirrored else reserve)-gap
    width=min(right-left,unit*.79); cell=(width-5*gap)/6
    x=min(max(sx+(sw-width)/2,left),right-width); y=sy+sh-gap-cell
    label=(x,y-gap-unit*.047,width,unit*.047)
    paste(im,art['hint'],label); text(im,label,'Топор',unit*.029,concept.TEXT,True,True)
    for i,item in enumerate(['stone_axe','stone_pickaxe','wood','berries','drinking_water',None]):
        r=(x+i*(cell+gap),y,cell,cell); paste(im,art['slot_active' if i==0 else 'slot_normal'],r)
        if item:
            with Image.open(concept.ART/'Items'/f'{item}.png') as source:
                paste(im,source.convert('RGBA'),(r[0]+cell*.13,y+cell*.1,cell*.74,cell*.65))
            text(im,(r[0]+cell*.09,y+cell*.74,cell*.82,cell*.18),['44/60','53/60','×120','×8','×2'][i],cell*.18,concept.TEXT,True,True)
            if i<2:
                barx=r[0]+cell*.075; bary=y+cell*.885; barw=cell*.85; barh=cell*.04
                paste(im,art['track'],(barx,bary,barw,barh))
                paste(im,art['energy'],(barx,bary,barw*([44,53][i]/60),barh))
        else:
            text(im,r,'—',cell*.26,concept.MUTED,False,True)
    reticle_size=unit*.046
    paste(im,tint(art['hud_reticle'],concept.AMBER),(w/2-reticle_size/2,h/2-reticle_size/2,reticle_size,reticle_size))
    hintw=min(sw*.32,unit*.48); hinth=unit*.077
    hx=w/2-hintw/2; hy=h/2+unit*.03
    paste(im,art['hint'],(hx,hy,hintw,hinth))
    z=hinth*.65; paste(im,tint(art['hud_attack'],concept.AMBER),(hx+hinth*.16,hy+(hinth-z)/2,z,z))
    text(im,(hx+hinth*.9,hy,hintw-hinth,hinth*.54),'Дерево',hinth*.39,concept.TEXT,True)
    text(im,(hx+hinth*.9,hy+hinth*.54,hintw-hinth,hinth*.46),'Осталось: 85 • Удар',hinth*.32,concept.MUTED)
    return im.convert('RGB')


def sheet(art):
    im=concept.texture(concept.grad((1600,1220),'#344541','#172322'),10)
    concept.label(im,(36,28),'Полевые приборы • Игровой интерфейс',34,bold=True)
    for i,state in enumerate(STATES):
        x=310+i*290
        concept.label(im,(x,92),resources.STATE_LABELS[i],23,concept.MUTED)
        diameter=142*.92 if state=='pressed' else 142
        action(im,art,(x+119-diameter/2,203-diameter/2,diameter,diameter),'attack','Удар',state)
        paste(im,art['stick_track_'+state],(x+32,290,176,176))
        paste(im,art['stick_knob_'+state],(x+88,346,64,64))
        paste(im,art['nav_'+state],(x,490,240,64))
        color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
        paste(im,tint(resources.glyph('bag'),color),(x+14,507,30,30))
        text(im,(x+56,490,174,64),'Инвентарь',22,color,True,True)
        paste(im,art['slot_'+state],(x+62,574,116,116))
    for y,title in [(190,'Действие'),(366,'Джойстик'),(512,'Навигация'),(615,'Быстрый слот')]:
        concept.label(im,(36,y),title,25,bold=True)
    concept.label(im,(36,716),'Собственные пиктограммы и шкалы',28,bold=True)
    for i,name in enumerate(ICONS):
        x=40+i*190
        paste(im,art['hud_'+name],(x,766,90,90))
        concept.label(im,(x,872),{'attack':'Удар','jump':'Прыжок','run':'Бег','heart':'Здоровье','food':'Голод','water':'Жажда','energy':'Силы','bleeding':'Кровотечение'}[name],18)
    for i,(kind,icon,title) in enumerate(zip(VITALS,('heart','food','water','energy'),('Здоровье','Голод','Жажда','Выносливость'))):
        x=40+(i%2)*770; y=946+(i//2)*76
        metric(im,art,(x,y,700,60),title,74-i*17,kind,icon)
    # Render one genuine frame of the already deployed D03 cooldown atlas.
    action(im,art,(1260,1080,110,110),'attack','Удар','active')
    paste(im,list(components.cooldown_frames())[12],(1260,1080,110,110))
    concept.label(im,(1250,1192),'Интервал удара',15,concept.MUTED)
    paste(im,art['hud_reticle'],(1454,1110,58,58))
    concept.label(im,(1434,1192),'Прицел',15,concept.MUTED)
    metric(im,art,(40,1104,700,60),'Здоровье',23,'health','heart',display=58)
    concept.label(im,(40,1178),'Промежуточный кадр снижения шкалы',17,concept.MUTED)
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output',type=Path,default=HUD)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    art=export(args.output)
    args.previews.mkdir(parents=True,exist_ok=True)
    preview(art).save(args.previews/'21-gameplay-hud.png')
    sheet(art).save(args.previews/'22-hud-components.png')
    compact=preview(art,(1200,540),True,.75,(44,16,1112,508))
    compact.save(args.previews/'23-hud-mirrored.png')
    print(f'{len(art)} PNG, 3 previews')


if __name__=='__main__':
    main()
