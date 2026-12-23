#!/usr/bin/env python3
"""D12: field instruments, alert plates, and pause/settings screen studies."""
import argparse
import math
from pathlib import Path
from PIL import Image, ImageDraw

import author_ui_concept as concept
import author_ui_resources as resources
import author_access_ui as access
import author_gameplay_hud as hud
import author_station_ui as station

ART = concept.ART / 'SystemUI'
STATES = resources.STATES
GLYPHS = ('pause', 'play', 'audio', 'camera', 'scale', 'joystick', 'gyro', 'reset',
          'graphics', 'fps', 'save', 'exit', 'back', 'retry', 'info', 'waiting',
          'success', 'offline', 'error')
TITLES = ('Пауза', 'Продолжить', 'Звук', 'Камера', 'Размер', 'Джойстик', 'Гироскоп', 'Сброс',
          'Графика', 'Частота', 'Сохранить', 'Выход', 'Назад', 'Повторить', 'Сведения', 'Ожидание',
          'Готово', 'Нет связи', 'Ошибка')
TONES = {
    'info': ('#293D39', '#172622', '#ADC3B3', '#C7DDD0'),
    'waiting': ('#493B28', '#29261E', '#D6AF75', '#F3CAA0'),
    'success': ('#354636', '#1D2D24', '#96B393', '#CBE3B3'),
    'offline': ('#493C2D', '#2C2520', '#C6A27B', '#F0D0A7'),
    'error': ('#50332E', '#302321', '#D18D78', '#F4B6A3'),
}
COLORS = {'normal': ('#34433E', '#1B2825', '#82958A'),
          'pressed': ('#53432E', '#2C2922', '#F1CB91'),
          'active': ('#53452F', '#292B22', '#E5B574'),
          'disabled': ('#343D39', '#222C28', '#687970')}


def plate(kind, state='normal'):
    dims = {'command': (320, 96), 'panel': (320, 256), 'notice': (320, 112)}
    w, h = dims[kind]
    top, bottom, edge = COLORS[state] if kind != 'notice' else TONES[state][:3]
    im = access.plate((w, h), edge, top, bottom, 245 if kind != 'panel' else 241)
    d = ImageDraw.Draw(im)
    # Inset stamped corners and fine bevels remain in the sprite borders.
    for x, direction in ((12, 1), (w-13, -1)):
        for y, dy in ((12, 1), (h-15, -1)):
            d.line([(x, y+dy*9), (x, y), (x+direction*11, y)], fill=edge, width=2)
            d.ellipse((x+direction*13-1, y-1, x+direction*13+1, y+1), fill=edge)
    if kind == 'notice':
        d.rounded_rectangle((12, 25, 16, h-26), 2, fill=edge)
        d.rounded_rectangle((w-17, 25, w-13, h-26), 2, fill=edge)
    elif kind == 'panel':
        d.line((27, 11, w-28, 11), fill=edge, width=2)
        d.line((27, h-14, w-28, h-14), fill=edge, width=2)
    else:
        d.line((25, h-15, w-26, h-15), fill=edge, width=2)
    return im


def dial(state):
    im = hud.disc(state, 'stick_knob').resize((144, 144), concept.RESAMPLE.LANCZOS)
    d = ImageDraw.Draw(im)
    edge = COLORS[state][2]
    d.arc((19, 19, 125, 125), 205, 335, fill=edge, width=3)
    for i in range(12):
        a = i * math.tau / 12
        def p(r): return (72 + math.cos(a)*r, 72 + math.sin(a)*r)
        d.line((p(56), p(61)), fill=edge, width=2)
    return im


def meter(name):
    w, h = 256, 32
    top,bottom,edge = ('#24332F','#101A18','#84968A') if name == 'track' else ('#F1CA83','#AA692E','#F9D8A0')
    im = concept.grad((w,h),top,bottom)
    im.putalpha(concept.rounded_mask((w,h),9))
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((0,0,w-1,h-1),9,outline=edge,width=2)
    for x in range(14,w-13,19):
        d.line((x,8,x,23),fill=edge if name=='track' else bottom,width=2)
    return im


def glyph(name):
    s=4
    im=Image.new('RGBA',(64*s,64*s))
    d=ImageDraw.Draw(im)
    def line(points,width=4):
        d.line([(round(x*s),round(y*s)) for x,y in points],fill='white',width=width*s,joint='curve')
    def poly(points):
        d.polygon([(x*s,y*s) for x,y in points],fill='white')
    def ring(box,width=3):
        d.ellipse(tuple(v*s for v in box),outline='white',width=width*s)
    def arc(box,a,b,width=3):
        d.arc(tuple(v*s for v in box),a,b,fill='white',width=width*s)
    if name=='pause':
        for x in (20,38): poly([(x,11),(x+8,11),(x+8,53),(x,53)])
    elif name=='play': poly([(20,10),(53,32),(20,54)])
    elif name=='audio':
        poly([(6,23),(17,23),(31,10),(31,54),(17,41),(6,41)])
        arc((21,16,51,48),-65,65,4);arc((13,7,60,57),-65,65,3)
    elif name=='camera':
        line([(5,21),(19,21),(24,13),(43,13),(49,21),(59,21),(59,51),(5,51),(5,21)],3)
        ring((22,25,44,47),4);line([(9,28),(15,28)],3)
    elif name=='scale':
        line([(6,23),(6,6),(23,6),(6,6),(23,23)],3)
        line([(58,41),(58,58),(41,58),(58,58),(41,41)],3)
        ring((24,24,40,40),3)
    elif name=='joystick':
        ring((7,7,57,57));ring((20,20,44,44),4)
        line([(32,7),(32,15)],2);line([(32,49),(32,57)],2)
        line([(7,32),(15,32)],2);line([(49,32),(57,32)],2)
    elif name=='gyro':
        ring((6,6,58,58),3); d.ellipse((20*s,6*s,44*s,58*s),outline='white',width=3*s)
        d.ellipse((6*s,20*s,58*s,44*s),outline='white',width=3*s)
        line([(12,51),(52,13)],3)
    elif name in ('reset','retry'):
        arc((8,8,56,56),-55,255,4)
        poly([(9,9),(9,25),(25,16)])
        if name=='reset': line([(32,20),(32,34),(40,39)],3)
        else: poly([(28,24),(42,32),(28,40)])
    elif name=='graphics':
        line([(5,49),(19,25),(29,38),(43,12),(59,49),(5,49)],3)
        line([(36,25),(43,12),(49,25)],2);ring((8,10,19,21),2)
    elif name=='fps':
        arc((6,9,58,61),190,350,4)
        for a in range(200,341,35):
            t=math.radians(a); line([(32+20*math.cos(t),35+20*math.sin(t)),(32+25*math.cos(t),35+25*math.sin(t))],2)
        line([(32,35),(45,19)],4);ring((28,31,36,39),2);line([(14,49),(50,49)],3)
    elif name=='save':
        line([(10,8),(48,8),(56,16),(56,56),(10,56),(10,8),(19,8),(19,25),(44,25),(44,8)],3)
        line([(20,56),(20,36),(46,36),(46,56)],3);line([(30,13),(30,20)],3)
    elif name=='exit':
        line([(32,7),(9,7),(9,57),(32,57),(32,46)],3)
        line([(32,7),(32,18)],3);line([(24,32),(57,32),(45,20),(57,32),(45,44)],4)
    elif name=='back': line([(51,32),(11,32),(28,15),(11,32),(28,49)],4)
    elif name=='info':
        ring((7,7,57,57),3);line([(32,27),(32,45)],5);ring((29,17,35,23),3)
    elif name=='waiting':
        arc((7,7,57,57),15,305,5);ring((27,27,37,37),2)
    elif name=='success':
        ring((7,7,57,57),3);line([(17,32),(28,43),(48,21)],5)
    elif name=='offline':
        for r in (14,24,34): arc((32-r,37-r,32+r,37+r),225,315,3)
        ring((28,42,36,50),3);line([(9,54),(55,8)],4)
    elif name=='error':
        line([(32,6),(59,54),(5,54),(32,6)],3);line([(32,23),(32,37)],5);ring((29,43,35,49),3)
    return im.resize((128,128),concept.RESAMPLE.LANCZOS)


def compass():
    s=512
    im=Image.new('RGBA',(s,s))
    d=ImageDraw.Draw(im)
    center=s/2
    for radius,color,width in ((244,'#83988B',3),(230,'#35463D',10),(206,'#B6A381',2),(166,'#4B5D53',2),(90,'#6B7868',2)):
        d.ellipse((center-radius,center-radius,center+radius,center+radius),outline=color,width=width)
    for i in range(72):
        a=i*math.tau/72
        def p(r): return (center+math.cos(a)*r,center+math.sin(a)*r)
        d.line((p(214 if i%6==0 else 224),p(240)),fill='#D2B989' if i%6==0 else '#798E81',width=4 if i%6==0 else 2)
    d.polygon([(256,54),(294,256),(256,228),(218,256)],fill='#E7B97A')
    d.polygon([(256,458),(218,256),(256,284),(294,256)],fill='#779087')
    d.polygon([(54,256),(256,218),(228,256),(256,294)],fill='#4B6157')
    d.polygon([(458,256),(256,294),(284,256),(256,218)],fill='#4B6157')
    d.ellipse((231,231,281,281),fill='#26352E',outline='#E7B97A',width=4)
    return im.resize((256,256),concept.RESAMPLE.LANCZOS)


def export(output):
    output.mkdir(parents=True,exist_ok=True)
    resources.folder_meta(output,output.parent)
    art={}
    for state in STATES:
        art['command_'+state]=plate('command',state)
        art['dial_'+state]=dial(state)
    art['panel']=plate('panel')
    for tone in TONES: art['notice_'+tone]=plate('notice',tone)
    for name in ('track','fill'): art[name]=meter(name)
    for name in GLYPHS: art['system_'+name]=glyph(name)
    art['compass']=compass()
    for name,image in art.items():
        border=(0,)*4 if name.startswith(('system_','dial_')) or name=='compass' else (12,8,12,8) if name in ('track','fill') else (24,)*4
        path=output/(name+'.png')
        image.save(path,compress_level=6)
        resources.texture_meta(path,output.parent,image,border)
        image.info['hud_border']=border
    return art


def command(im,art,rect,title,icon=None,state='normal'):
    x,y,w,h=rect
    if state=='pressed':
        x,y,w,h=x+w*.04,y+h*.04,w*.92,h*.92
    hud.paste(im,art['command_'+state],(x,y,w,h))
    color=concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
    if icon:
        z=min(h*.84,w*.22)
        hud.paste(im,art['dial_'+state],(x+h*.08,y+(h-z)/2,z,z))
        hud.paste(im,hud.tint(art['system_'+icon],color),(x+h*.08+z*.25,y+(h-z)/2+z*.25,z*.5,z*.5))
        x+=z+h*.16;w-=z+h*.24
    hud.text(im,(x,y,w,h),title,min(h*.39,w*.15,42),color,True,True)


def notice(im,art,rect,text,tone):
    x,y,w,h=rect
    hud.paste(im,art['notice_'+tone],rect)
    z=min(h*.68,w*.15)
    hud.paste(im,hud.tint(art['system_'+tone],TONES[tone][3]),(x+h*.14,y+(h-z)/2,z,z))
    hud.text(im,(x+z+h*.25,y,w-z-h*.4,h),text,h*.36,concept.TEXT,centered=True)


def slider(im,art,rect,title,readout,value,icon):
    x,y,w,h=rect
    hud.paste(im,art['panel'],rect)
    z=h*.38
    hud.paste(im,hud.tint(art['system_'+icon],concept.AMBER),(x+16,y+12,z,z))
    hud.text(im,(x+z+28,y+4,w*.72-z-28,h*.49),title,min(h*.24,32),bold=True)
    hud.text(im,(x+w*.74,y+4,w*.22,h*.49),readout,min(h*.24,36),concept.AMBER,True,True)
    y+=h*.73
    left=x+32;right=x+w-32
    hud.paste(im,art['track'],(left,y-8,right-left,16))
    hud.paste(im,art['fill'],(left,y-8,(right-left)*value,16))
    z=h*.4
    cx=left+(right-left)*value
    hud.paste(im,art['dial_active'],(cx-z/2,y-z/2,z,z))


def settings(art):
    im=station.base()
    station.heading(im,'Настройки и пауза','Регуляторы полевого прибора • текущие параметры игры')
    hud.paste(im,art['panel'],(48,142,1504,701))
    command(im,art,(74,164,580,80),'Пауза','pause')
    command(im,art,(1012,164,514,80),'Продолжить','play','active')
    slider(im,art,(74,270,706,116),'Громкость','75%',.75,'audio')
    slider(im,art,(74,398,706,116),'Чувствительность камеры','0,12',.26,'camera')
    slider(im,art,(74,526,706,116),'Размер управления','100%',.39,'scale')
    command(im,art,(74,653,706,56),'Джойстик слева','joystick')
    command(im,art,(74,717,706,56),'Гироскоп недоступен','gyro','disabled')
    command(im,art,(74,781,706,48),'Сбросить настройки управления','reset')
    hud.text(im,(812,269,690,46),'Качество графики',31,concept.AMBER,True)
    for i,t in enumerate(('Низкое','Среднее','Высокое')): command(im,art,(812+i*238,320,228,76),t,state='active' if i==1 else 'normal')
    hud.text(im,(812,417,690,46),'Частота кадров',31,concept.AMBER,True)
    command(im,art,(812,468,348,76),'30 кадр/с',state='active')
    command(im,art,(1170,468,346,76),'60 кадр/с')
    command(im,art,(812,568,704,76),'Сохранить настройки','save')
    command(im,art,(812,657,704,76),'Выйти в главное меню','exit')
    return im.convert('RGB')


def menu_settings(art):
    panorama=Image.open(concept.ART/'Menu'/'panorama.png').convert('RGB')
    im=panorama.resize((1600,900),concept.RESAMPLE.LANCZOS).convert('RGBA')
    im.alpha_composite(Image.new('RGBA',im.size,(12,20,19,110)))
    hud.paste(im,art['panel'],(40,23,720,854))
    hud.paste(im,art['panel'],(776,23,784,854))
    hud.paste(im,hud.tint(art['system_pause'],concept.AMBER),(84,51,72,72))
    hud.text(im,(175,42,540,95),'Настройки',52,bold=True)
    slider(im,art,(88,174,624,204),'Громкость','75%',.75,'audio')
    slider(im,art,(88,488,624,204),'Чувствительность камеры','0,12',.26,'camera')
    hud.paste(im,hud.tint(art['system_graphics'],concept.AMBER),(824,55,62,62))
    hud.text(im,(904,40,608,100),'Качество графики',38,bold=True)
    for i,title in enumerate(('Низкое','Среднее','Высокое')):
        command(im,art,(816+i*236,155,224,182),title,state='active' if i==1 else 'normal')
    hud.paste(im,hud.tint(art['system_fps'],concept.AMBER),(824,365,62,62))
    hud.text(im,(904,352,608,92),'Частота кадров',38,bold=True)
    command(im,art,(816,470,336,180),'30 кадр/с',state='active')
    command(im,art,(1184,470,336,180),'60 кадр/с')
    command(im,art,(816,678,704,180),'Сохранить и назад','save')
    return im.convert('RGB')


def dialogs(art):
    im=station.base()
    station.heading(im,'Подтверждения и связь','Графика критических сообщений и перехода на остров')
    hud.paste(im,art['panel'],(44,150,740,330))
    hud.text(im,(62,165,700,60),'Выход в главное меню',38,bold=True,centered=True)
    notice(im,art,(64,245,700,100),'Локальный прогресс будет сохранён.','info')
    command(im,art,(64,367,338,82),'Назад','back')
    command(im,art,(414,367,350,82),'Подтвердить выход','exit','active')
    hud.paste(im,art['panel'],(44,506,740,330))
    hud.text(im,(62,522,700,60),'Сетевая игра недоступна',34,bold=True,centered=True)
    notice(im,art,(64,600,700,100),'Проверьте соединение и повторите.','error')
    command(im,art,(64,724,338,82),'Повторить','retry','active')
    command(im,art,(414,724,350,82),'В меню','back')
    hud.paste(im,art['panel'],(808,150,748,686))
    hud.paste(im,art['compass'],(1022,224,320,320))
    hud.text(im,(840,575,684,72),'Загрузка острова… 68%',41,bold=True,centered=True)
    hud.paste(im,art['track'],(868,680,628,32));hud.paste(im,art['fill'],(868,680,427,32))
    return im.convert('RGB')


def sheet(art):
    im=station.base((1600,1120))
    station.heading(im,'Системные компоненты','Гравированные знаки, четыре состояния и шкалы уведомлений')
    for i,(name,title) in enumerate(zip(GLYPHS,TITLES)):
        x=44+i%10*153;y=145+i//10*148
        hud.paste(im,art['dial_normal'],(x+27,y,90,90))
        hud.paste(im,hud.tint(art['system_'+name],concept.TEXT),(x+49,y+22,46,46))
        hud.text(im,(x,y+95,145,35),title,21,centered=True)
    for i,state in enumerate(STATES):
        x=44+i*382
        hud.text(im,(x,450,360,36),('Обычное','Нажатое','Активное','Недоступное')[i],25,centered=True)
        command(im,art,(x,495,360,76),'Сохранить','save',state)
        hud.paste(im,art['dial_'+state],(x+136,585,88,88))
    for i,(tone,message) in enumerate(zip(TONES,('Сведения','Подключение…','Предметы получены','Нет связи','Ошибка сохранения'))):
        x=44+i%2*765;y=699+i//2*116
        notice(im,art,(x,y,735,100),message,tone)
    return im.convert('RGB')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=ART)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    art=export(args.assets);args.previews.mkdir(parents=True,exist_ok=True)
    for name,image in [('37-system-settings.png',settings(art)),('38-system-dialogs.png',dialogs(art)),('39-system-components.png',sheet(art)),('40-menu-settings.png',menu_settings(art))]:
        image.save(args.previews/name,compress_level=6)


if __name__=='__main__':
    main()
