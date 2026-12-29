"""Rebuild the original Island 39 field meshes. Python 3 + NumPy. Units: metres, Y up, +Z forward."""
from pathlib import Path
import gzip
import io
import struct
from math import sin, cos, pi
import numpy as np

OUT = Path(__file__).resolve().parents[1] / "IslandSurvival/Assets/_Game/Resources/FieldModels.bytes"
models = {}
IRON, STEEL, RUST, BRASS = "414849", "a6afae", "924627", "c88e4c"
OAK, PINE, END, BARK = "825437", "a57b50", "c49664", "513929"
INK, ASH, TAN, MOSS, PELT = "222829", "535650", "ab9063", "515940", "67482e"
ORANGE, RED, BLUE, CANVAS = "d98e34", "aa3d26", "416776", "b6ad88"


def begin(name, pivot=(0, 0, 0)):
    global points, triangles, shades
    points, triangles, shades = [], [], []
    models[name] = (pivot, points, triangles, shades)


def part(v, f, c):
    offset = len(points)
    points.extend(v)
    triangles.extend(tuple(offset + i for i in t) for t in f)
    shades.extend([list(bytes.fromhex(c))] * len(v))


def face(v, c):
    part(v, [(0, i, i+1) for i in range(1, len(v)-1)], c)


def frame(axis):
    y = np.array(axis, dtype=float)
    y /= np.linalg.norm(y)
    x = np.cross(y, [0, 0, 1] if abs(y[2]) < .98 else [0, 1, 0])
    x /= np.linalg.norm(x)
    return x, y, np.cross(x, y)


def hull(p, profiles, c, n=12, axis=(0, 1, 0), bevel=None):
    """Ring heights, X and Z radii and optional forward offset. Keep caps hard."""
    x, y, z = frame(axis)
    if bevel is None:
        ring = [(cos(i*2*pi/n), sin(i*2*pi/n)) for i in range(n)]
    else:
        t = 1 - bevel
        ring = [(1,t),(t,1),(-t,1),(-1,t),(-1,-t),(-t,-1),(t,-1),(1,-t)]
        n = len(ring)
    v, f = [], []
    for j, (h, w, d, *move) in enumerate(profiles):
        v.extend(p + x*a*w + y*h + z*(b*d + (move[0] if move else 0)) for a,b in ring)
        if j:
            for i in range(n):
                a = (j-1)*n+i
                b = (j-1)*n+(i+1)%n
                f.extend([(a,a+n,b),(b,a+n,b+n)])
    part(v, f, c)
    face(v[:n], c)
    face(v[-n:][::-1], c)


def box(p, size, c, bevel=0, axis=(0,1,0)):
    a,b,d = np.array(size)*.5
    if bevel:
        r = min(a,b,d)*bevel
        hull(p, [(-b,a-r,d-r),(-b+r,a,d),(b-r,a,d),(b,a-r,d-r)], c, axis=axis, bevel=bevel)
        return
    x,y,z = frame(axis)
    x,y,z = a*x,b*y,d*z
    for i,j,k in [(x,y,z),(y,z,x),(z,x,y)]:
        for sign in (-1,1):
            face([p+i*sign+j*u*sign+k*v for u,v in [(1,1),(-1,1),(-1,-1),(1,-1)]], c)


def rod(a, b, r, c, n=10, end=None):
    axis = np.subtract(b,a)
    h = np.linalg.norm(axis)
    t = r if end is None else end
    hull(np.array(a), [(0,r,r),(h,t,t)],c,n,axis)


def pole(x, y, z, h, r, c, n=12):
    rod((x,y,z),(x,y+h,z),r,c,n)


def bag(p=(0,0,0), s=1):
    def pocket(x,y,z,w,h,d,c):
        box(np.array(p)+np.array([x,y,z])*s, np.array([w,h,d])*s,c,.35)
    pocket(0,.27,0,.43,.54,.27,MOSS)
    pocket(0,.51,0,.46,.13,.31,PELT)
    pocket(0,.215,.133,.36,.25,.115,"706843")
    pocket(0,.33,.15,.38,.07,.11,"827851")
    for sign in (-1,1):
        pocket(sign*.218,.205,0,.105,.27,.21,"605936")
        pocket(sign*.108,.31,.16,.038,.49,.038,INK)
        pocket(sign*.108,.37,.185,.054,.047,.028,BRASS)
        pocket(sign*.108,.38,-.146,.053,.37,.064,INK)
    pocket(0,.165,.196,.10,.045,.01,ORANGE)
    a=np.array(p)+np.array([-.235,.585,0])*s
    rod(a,a+np.array([.47*s,0,0]),.068*s, "887b5c")
    for x in (.076,.368):
        rod(a+[x*s,0,0],a+[(x+.031)*s,0,0],.073*s,INK)


def equipment():
    begin("scrap")
    for i in range(3):
        box((0,.027+i*.044,0),(.33-i*.044,.045,.17),[RUST,IRON,STEEL][i],.18,(.12*i,1,.08))
    for x in (-.12,.06):
        pole(x,.11,0,.04,.027,BRASS,6)
    begin("webbing")
    for y,c,r in [(0,PELT,.108),(.012,TAN,.104),(.038,OAK,.104),(.06,TAN,.108),(.073,INK,.052),(.075,OAK,.036)]:
        pole(0,y,0,.014 if y>=.06 else .028,r,c,20)
    box((.124,.043,.041),(.172,.069,.018),TAN)
    box((.177,.043,.055),(.049,.079,.023),STEEL,.20)
    begin("ferrule")
    for y,h,r,c in [(0,.028,.087,IRON),(.028,.12,.064,BRASS),(.044,.014,.072,PELT),(.121,.014,.072,PELT),(.148,.028,.087,STEEL),(.176,.003,.05,INK)]:
        pole(0,y,0,h,r,c,16)
    for name,height in (("cleaver",.53),("cudgel",.74),("harpoon",1.56)):
        begin(name)
        rod((0,0,0),(0,height*.78,0),.026,PELT,12,.019)
        for i in range(11):
            pole(0,.02+i*.014,0,.013,.028,OAK if i%2 else BARK)
        for y in (0,.176):
            pole(0,y,0,.021,.034,BRASS)
        if name == "cleaver":
            box((.012,.194,0),(.146,.021,.041),IRON,.3)
            xy=[(-.022,.19),(.03,.20),(.087,.38),(.106,.48),(-.035,.53),(-.041,.41)]
            for sign in (-1,1):
                face([(x,y,sign*.011) for x,y in xy[::sign]],"819195")
                face([(x,y,sign*.012) for x,y in [(.023,.2),(.03,.2),(.087,.38),(.106,.48),(.084,.486),(.067,.38)][::sign]],"dae5dd")
                box((-.009,.36,sign*.012),(.009,.215,.003),IRON)
            for i,(x,y) in enumerate(xy):
                u,v=xy[i-1]
                face([(u,v,-.011),(x,y,-.011),(x,y,.011),(u,v,.011)],STEEL)
        elif name == "cudgel":
            hull((0,0,0),[(.19,.025,.025),(.41,.043,.043),(.67,.071,.071),(.74,.055,.055)],OAK,10)
            for y,r in [(.468,.053),(.59,.066),(.68,.075)]:
                pole(0,y,0,.038,r,IRON)
                for i in range(7):
                    v=np.array([sin(i*.898),0,cos(i*.898)])
                    rod(v*r+[0,y+.018,0],v*(r+.012)+[0,y+.018,0],.01,STEEL,6)
        else:
            pole(0,.18,0,1.08,.023,PINE)
            for i in range(8):
                pole(0,1.113+.014*i,0,.012,.029,TAN)
            pole(0,1.231,0,.113,.034,IRON)
            hull((0,0,0),[(1.31,.025,.018),(1.39,.052,.023),(1.56,.002,.003)],STEEL,6)
            for x in (-.087,.087):
                rod((0,1.39,0),(x,1.295,0),.024,STEEL,6,.002)


def caches():
    begin("field_pack")
    bag()
    begin("supply_crate")
    box((0,.31,0),(.98,.57,.67),BARK)
    for i in range(6):
        box((0,.634,-.305+.122*i),(1.03,.078,.115),[PINE,OAK,END][i%3],.09)
    for side in (-1,1):
        for i in range(4):
            box((0,.111+i*.135,.343*side),(1,.127,.039),PINE if i%2 else OAK,.07)
        for x in (-.39,.39):
            box((x,.34,side*.364),(.079,.666,.027),IRON)
            for y in (.075,.579):
                rod((x,y,side*.375),(x,y,side*.387),.015,STEEL,6)
        box((side*.504,.295,0),(.04,.58,.68),OAK)
        box((side*.519,.414,0),(.06,.068,.302),IRON,.18)
        box((side*.39,.673,0),(.08,.02,.72),IRON)
        box((0,.53,.376*side),(.12,.18,.04),BRASS,.18)
        box((0,.28,.366*side),(.265,.14,.012),CANVAS)
        box((0,.28,.377*side),(.074,.10,.012),RED)
        box((0,.28,.377*side),(.191,.042,.012),RED)
    begin("scrap_heap")
    for x,y,z,r,h,c in [(-.22,0,.06,.265,.82,RUST),(.29,0,-.12,.194,.61,BLUE)]:
        pole(x,y,z,h,r,c,16)
        for f in (0,.28,.68,.98):
            pole(x,y+f*h,z,.024,r+.013,IRON,16)
        pole(x,y+h*.51,z,.096,r+.003,END,16)
        pole(x+.07,y+h,z,.027,.039,STEEL)
    for i in range(10):
        box((.47*sin(i*3),.038+i*.024,.3*cos(i*4)),(.43,.063,.151),[RUST,IRON,BARK][i%3],.16,(.24*cos(i),1,.21*sin(i)))
    for i in range(3):
        rod((-.22+i*.099,.203,.41),(.31+i*.099,.31,.49),.046,[RUST,STEEL,ASH][i])


def character(hostile,player=False):
    name = "survivor" if player else "raider" if hostile else "traveller"
    coat = "46525a" if player else "514941" if hostile else "354c42"
    hood = "493d36" if hostile else "3e4a3e"
    accent = "973820" if hostile else "bf7e3b"
    begin(name)
    hull((0,0,0),[(.80,.183,.129),(.88,.193,.144),(1.02,.16,.106),(1.27,.218,.14), (1.38,.245,.136),(1.45,.167,.122),(1.47,.085,.081)],coat,16)
    hull((0,0,0),[(1.40,.17,.14),(1.50,.152,.145),(1.54,.12,.112)],hood,14)
    hull((0,0,0),[(1.47,.091,.085,.025),(1.53,.113,.112,.021),(1.677,.108,.122,.009),(1.74,.083,.086),(1.757,.05,.05)],"ae7852",16)
    # Brow, eyes, nose, balaclava and rolled hood.
    box((0,1.615,.122),(.186,.054,.03),INK,.44)
    for x in (-.11,.11):
        box((x,1.572,.036),(.031,.158,.092),hood,.42)
        rod((x,1.588,.064),(.085*np.sign(x),1.531,.117),.013,PELT)
    box((0,1.607,.132),(.028,.053,.041),INK,.49)
    for side in (-1,1):
        box((side*.046,1.614,.144),(.079,.042,.016),IRON,.36)
        box((side*.045,1.614,.154),(.066,.032,.008),"20282a",.31)
        box((side*.046,1.624,.16),(.049,.004,.002),"76695a")
        box((side*.048,1.646,.14),(.067,.013,.01),PELT,.13,(side*.19,1,0))
    hull((0,0,0),[(1.49,.082,.08,.063),(1.532,.102,.107,.049),(1.592,.109,.115,.041)],INK if hostile else PELT,12)
    box((0,1.59,.154),(.042,.038,.023),INK if hostile else PELT,.39)
    hull((0,0,0),[(1.64,.132,.148),(1.717,.122,.137),(1.765,.082,.096),(1.781,.035,.038)],IRON if hostile else hood,16)
    hull((0,0,0),[(1.638,.134,.161),(1.652,.136,.164),(1.662,.132,.153)],INK if hostile else MOSS,18)
    if hostile:
        for i in range(-2,3):
            box((.012*i,1.548,.161),(.006,.026,.008),IRON,.15)
        for side in (-1,1):
            rod((side*.082,1.55,.085),(side*.106,1.55,.15),.033,IRON)
            rod((side*.106,1.55,.15),(side*.11,1.55,.163),.026,INK)
    else:
        for i in range(3):
            hull((0,0,0),[(1.462+i*.021,.127-i*.008,.122,.049),(1.491+i*.021,.109-i*.007,.115,.049)],["5e4d35","736347",PELT][i],14)
    if hostile:
        box((0,1.689,.144),(.064,.037,.018),RED,.17)
    else:
        box((0,1.654,.138),(.193,.02,.12),MOSS,.25)
    hull((0,0,0),[(.93,.19,.132),(1.007,.182,.128)],BARK,14)
    box((0,.969,.132),(.079,.059,.022),BRASS,.16)
    for side in (-1,1):
        box((side*.136,1.233,.112),(.056,.444,.046),PELT,.28,(-side*.107,1,0))
        box((side*.13,.946,.114),(.103,.13,.061),PELT,.26)
        box((side*.13,.989,.142),(.108,.043,.033),TAN,.2)
        box((side*.086,1.245,.143),(.145,.141,.064),hood,.19)
        box((side*.086,1.286,.178),(.144,.043,.022),INK,.18)
        box((side*.086,1.279,.194),(.022,.036,.012),BRASS)
    box((0,1.39,.136),(.237,.025,.02),accent,.16)
    for side in (-1,1):
        for i in range(3):
            box((side*.101,1.056+.028*i,.109),(.13,.018,.036),PELT,.17)
        box((side*.13,1.349,.148),(.058,.048,.015),IRON,.12)
        box((side*.13,1.349,.157),(.04,.03,.008),TAN,.12)
        box((side*.13,1.345,.162),(.038,.02,.005),PELT,.12)
    box((0,1.18,.149),(.011,.34,.008),INK)
    box((.153,1.31,.154),(.053,.108,.069),INK,.15)
    pole(.153,1.356,.154,.165,.006,INK)
    for i in range(4):
        box((.153,1.283+i*.011,.191),(.039,.004,.004),ASH)
    if not player:
        bag((0,.94,-.231),.84)
    for side in (-1,1):
        sign = "L" if side < 0 else "R"
        begin(name+"_arm"+sign,(side*.226,1.372,0))
        hull((0,0,0),[(-.515,.045,.049,.153),(-.41,.066,.071,.092),(-.29,.072,.077,.007),(-.17,.071,.077),(-.018,.088,.087),(.048,.064,.067),(.067,.02,.027)],coat,10)
        pole(0,-.163,0,.049,.087,accent)
        pole(0,-.175,0,.011,.084,PELT)
        box((side*.076,-.073,0),(.025,.081,.102),hood,.21)
        box((side*.094,-.073,0),(.01,.017,.068),TAN)
        for h,z in ((-.369,.059),(-.443,.108)):
            hull((0,h,z),[(-.013,.064,.071),(.006,.073,.079),(.019,.065,.071)],coat,12,axis=(.03,1,-.53))
        pole(0,-.292,.009,.071,.084,hood)
        hull((0,0,0),[(-.614,.04,.044,.214),(-.577,.05,.062,.197),(-.505,.054,.054,.159),(-.466,.051,.056,.142)],INK,10)
        for k in range(4):
            x=(k-1.5)*.021
            rod((x,-.587,.213),(x,-.616,.245),.013,"393931")
            rod((x,-.616,.245),(x,-.595,.256),.011,INK)
        rod((-side*.05,-.544,.191),(-side*.041,-.568,.252),.021,INK)
        if hostile and side>0:
            rod((0,-.65,.112),(0,-.285,.67),.024,PINE)
            rod((0,-.372,.538),(0,-.285,.67),.048,IRON)
        begin(name+"_leg"+sign,(side*.101,.859,0))
        hull((0,0,0),[(-.437,.072,.084,.024),(-.34,.079,.091,.027),(-.18,.094,.11),(-.046,.097,.116),(.032,.077,.089)],ASH,12)
        box((side*.081,-.22,.013),(.068,.175,.152),MOSS,.28)
        box((side*.109,-.171,.013),(.032,.054,.16),hood,.24)
        for i in (-.074,-.327):
            pole(0,i,0,.016,.103 if i>-.10 else .096,hood)
        box((0,-.397,.092),(.132,.157,.062),INK,.37)
        begin(name+"_shin"+sign,(0,-.4,.022))
        hull((0,0,0),[(-.354,.055,.062,-.026),(-.179,.073,.083,-.021),(-.059,.064,.076),(.01,.065,.074)],ASH,10)
        hull((0,0,0),[(-.403,.073,.084,-.014),(-.303,.079,.087,-.018),(-.239,.084,.093,-.025)],BARK,12)
        pole(0,-.262,-.026,.03,.091,PELT)
        box((0,-.395,.031),(.158,.096,.264),PELT,.38)
        box((0,-.439,.031),(.16,.039,.266),INK,.27)
        for y in (-.317,-.292,-.268):
            box((0,y,.045),(.094,.011,.029),TAN)


def wearables():
    # Coordinates are local to the hips, feet and torso joints.
    begin("cloth_cap")
    hull((0,0,0),[(-.055,.15,.177),(.002,.149,.174),(.071,.114,.137),(.10,.047,.067)],MOSS,18)
    hull((0,0,0),[(-.061,.155,.182),(-.026,.151,.181)],"414938",18)
    box((-.039,-.042,.174),(.039,.031,.009),PELT,.11)
    begin("cloth_jacket")
    hull((0,0,0),[(-.29,.214,.167),(-.255,.217,.173),(-.089,.185,.155),(.13,.249,.193),(.244,.242,.186),(.292,.149,.152)],MOSS,14)
    box((0,-.001,.178),(.017,.512,.024),PELT,.16)
    for x in (-.107,.107):
        box((x,.098,.182),(.151,.123,.051),MOSS,.19)
        box((x,.137,.207),(.159,.043,.018),"696a4b",.12)
        box((x,.132,.218),(.02,.018,.009),BRASS,.2)
        box((x,-.161,.15),(.132,.129,.062),"525236",.23)
    begin("cloth_pants")
    hull((0,0,0),[(-.52,.083,.101,.017),(-.385,.096,.129,.027),(-.19,.103,.119),(.029,.098,.121)],MOSS)
    box((0,-.354,.131),(.131,.164,.061),PELT,.27)
    for y in (-.281,-.424):
        pole(0,y,.024,.023,.114,PELT)
    begin("cloth_boots")
    box((0,-.396,.042),(.181,.133,.281),BARK,.38)
    box((0,-.445,.042),(.188,.047,.299),INK,.18)
    pole(0,-.382,-.023,.179,.093,PELT,12)
    for i in range(4):
        box((0,-.331+i*.022,.069),(.113,.012,.038),TAN,.23)
    for i,key in enumerate(("small_pack","medium_pack","large_pack","hiking_pack")):
        begin(key)
        bag((0,-.168-i*.031,0),.55+i*.104)
        if i>=1: box((0,-.05,.118+i*.022),(.104,.095,.036),PELT,.24)
        if i>=2: rod((-.18,-.226,0),(.18,-.226,0),.059,ASH)
        if i==3:
            for x in (-.183,.183): pole(x,-.203,0,.463,.014,STEEL)
    begin("gloved_hand")
    box((.012,0,-.027),(.086,.112,.082),PELT,.49)
    rod((.039,-.026,-.036),(.085,-.073,-.189),.049,INK,12,.061)
    rod((.051,-.041,-.069),(.064,-.048,-.093),.056,MOSS,12)
    box((.048,.002,-.04),(.036,.073,.063),BARK,.32)
    for i in range(4):
        y=.039-i*.025
        rod((.038,y,-.021),(.023,y,.034),.014,PELT,9)
        rod((.023,y,.034),(-.017,y,.041),.014,BARK,9)
        rod((-.017,y,.041),(-.037,y,.011),.013,INK,9)
    rod((-.011,.044,-.039),(-.043,.048,-.019),.021,PELT)
    rod((-.043,.048,-.019),(-.038,.036,.034),.018,PELT)


def landmarks():
    begin("coastal_wreck")
    for s in (-1,1):
        for i in range(5):
            box((0,.086+i*.163,s*(.415+i*.083)),(4.5-.12*(i%2),.162,.094),[BARK,OAK,BLUE,BLUE,CANVAS][i],.08,(0,1,.5*s))
        for x in (-1.9,-1,-.05,.95,1.81):
            box((x,.40,s*.565),(.112,1.09,.11),BARK,.05,(0,1,.5*s))
    box((0,.09,0),(4.33,.183,.981),PINE)
    for x in (-1.6,.1,1.6):
        box((x,.61,0),(.32,.08,1.4),OAK)
    rod((-.7,.04,0),(.26,3.8,0),.087,PINE,10,.041)
    for s in (-1,1):
        rod((.21,3.6,0),(s*2,.7,.5*s),.016,PELT,6)
    begin("forest_camp")
    for s in (-1,1):
        box((s*.88,1.04,0),(2.84,.045,3.46),MOSS if s==1 else "66603f",0,(.78*s,.65,0))
        for z in (-1.85,1.85):
            rod((1.82*s,-.18,z),(0,2.2,z),.065,PELT)
            rod((0,2.14,z),(2.41*s,-.052,z),.013,TAN,6)
            pole(2.41*s,-.204,z,.40,.041,IRON)
    rod((0,2.16,-2),(0,2.16,2),.071,OAK)
    for i in range(3):
        box((-.07+i*.273,.059,-.12),(.262,.14,1.96),TAN,.38)
    begin("mountain_lookout")
    for x in (-1.28,1.28):
        for z in (-1.28,1.28):
            pole(x,-1,z,6.634,.156,BARK)
            rod((x,0,z),(-x,4.35,z),.059,PINE)
            rod((x,0,z),(x,4.35,-z),.059,OAK)
            rod((x,5.49,z),(-x,5.49,z),.068,PINE)
            rod((x,5.49,z),(x,5.49,-z),.068,OAK)
            pole(x,5.5,z,1.18,.076,OAK)
    for i in range(12):
        box((i*.26-1.42,4.41,0),(.255,.12,3.18),PINE if i%2 else OAK)
    for s in (-1,1):
        box((s*.877,6.88,0),(1.916,.132,3.58),RUST,0,(.31*s,1,0))
        rod((s*.32,-.25,2.3),(s*.32,4.52,1.61),.043,IRON)
    for i in range(15):
        rod((-.33,.2+i*.29,2.23-.04*i),(.33,.2+i*.29,2.23-.04*i),.029,STEEL)
    begin("dry_ruins")
    for i in range(7):
        for j in range(6-i//2):
            box((j*.81-2+.35*(i%2),i*.338-.25,0),(.79,.332,.475),[ASH,"756651","877666","756e5f"][(i+j)%4],.1)
    for s in (-1,1):
        pole(2.36*s,-.54,1.67,2.04+s*.62,.305,ASH,8)
        for i in range(3):
            box((s*1.76,.10+i*.18,.62+i*.26),(.75,.35,.654),"837764",.34,(.22,1,.06))
    begin("marsh_shack")
    for x in (-1.6,1.6):
        for z in (-1.27,1.27):
            pole(x,-1.23,z,4.34,.116,BARK)
        for i in range(7):
            box((x,.85+i*.30,0),(.102,.285,2.6),[PINE,BARK,OAK][i%3])
    for i in range(13):
        box((i*.275-1.65,.663,0),(.269,.132,3.27),PINE)
        box((i*.275-1.65,1.83,-1.27),(.263,2.24,.104),OAK)
        box((i*.292-1.75,3.19,0),(.302,.094,3.36),[RUST,IRON,RUST][i%3],.09,(0,1,.16))


def icon(points, triangles, shades):
    """Orthographic UI thumbnails rasterised from the very same geometry."""
    ax,ay,az=.38,-.50,-.62
    m=np.array([[cos(ay),0,sin(ay)],[0,1,0],[-sin(ay),0,cos(ay)]])
    m=np.array([[1,0,0],[0,cos(ax),-sin(ax)],[0,sin(ax),cos(ax)]])@m
    m=np.array([[cos(az),-sin(az),0],[sin(az),cos(az),0],[0,0,1]])@m
    p=np.asarray(points)@m.T
    p=(p-(p.max(0)+p.min(0))/2)*236/np.ptp(p[:,:2],axis=0).max()+128
    zbuf=np.full((256,256),-np.inf)
    img=np.zeros((256,256,4),np.uint8)
    for i,j,k in triangles:
        a,b,c=p[[i,j,k]]
        norm=np.cross(b-a,c-a)
        if norm[2]<=.00001: continue
        x,y=np.floor(np.min([a,b,c],axis=0)[:2]).astype(int)
        u,v=np.ceil(np.max([a,b,c],axis=0)[:2]).astype(int)
        Y,X=np.mgrid[y:v+1,x:u+1]
        l=((X-a[0])*(c[1]-a[1])-(Y-a[1])*(c[0]-a[0]))/norm[2]
        r=((Y-a[1])*(b[0]-a[0])-(X-a[0])*(b[1]-a[1]))/norm[2]
        z=a[2]+l*(b[2]-a[2])+r*(c[2]-a[2])
        good=(l>=0)&(r>=0)&(l+r<=1)&(z>zbuf[Y,X])
        zbuf[Y[good],X[good]]=z[good]
        lit=.76+.65*max(0,norm@[-.46,.68,.57]/np.linalg.norm(norm))
        img[Y[good],X[good]]=[*np.clip(np.array(shades[i])*lit+9,0,255),255]
    return img.reshape(128,2,128,2,4).mean((1,3)).astype(np.uint8).tobytes()


def build():
    models.clear()
    equipment()
    caches()
    character(True)
    character(False)
    character(False,True)
    wearables()
    landmarks()
    buf=io.BytesIO()
    buf.write(struct.pack("<IH",3901,len(models)))
    for index,(name,(pivot,v,f,c)) in enumerate(models.items()):
        assert len(v)<65536 and len(f)<65536
        buf.write(bytes([len(name)])+name.encode())
        buf.write(struct.pack("<fffHH",*pivot,len(v),len(f)))
        buf.write(np.round(np.array(v)*1000).astype("<i2").tobytes())
        buf.write(np.array(c,dtype="u1").tobytes())
        buf.write(np.array(f,dtype="<u2").tobytes())
        buf.write(bytes([int(index<6)]))
        if index<6:
            buf.write(icon(v,f,c))
    return gzip.compress(buf.getvalue(),mtime=0)


if __name__=="__main__":
    OUT.write_bytes(build())
    print(len(models),"meshes,",sum(len(f) for _,_,f,_ in models.values()),"triangles")
