# Набор уличных объектов Grand Theft Astra. Запуск: sh run.sh
# Метры, Z вверх, лицевая сторона смотрит на -Y. Цвет лежит в вершинах, альфа — сила зерна в шейдере Steppe.
import bpy, math, random, os
from mathutils import Vector as V, Matrix as M
HERE=os.path.dirname(os.path.abspath(__file__))
OUT=os.path.join(HERE,'../asstra/Assets/Highway/Props/Street.fbx')
FONT=os.path.join(HERE,'../asstra/Assets/MendeleevHero/Resources/Street.ttf')
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1967)
verts=[];faces=[];cols=[]
font=bpy.data.fonts.load(FONT)
PROPS={}
def rgb(h,g=.12):
    f=lambda c:(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)
    return (f((h>>16&255)/255),f((h>>8&255)/255),f((h&255)/255),g)
def mesh(vs,fs,c,g=.12):
    n=len(verts);verts.extend(V(v) for v in vs)
    for f in fs:faces.append([n+i for i in f]);cols.append(rgb(c,g))
def shade(c,k):
    return sum(int(min(255,(c>>s&255)*k))<<s for s in(16,8,0))
def box(x,y,z,w,d,h,c,g=.12,rz=0,rx=0,ry=0,taper=1):
    """x,y — центр, z — низ"""
    m=M.Translation((x,y,z+h/2))@M.Rotation(rz,4,'Z')@M.Rotation(rx,4,'X')@M.Rotation(ry,4,'Y')
    p=[m@V((a*w/2*(taper if e>0 else 1),b*d/2*(taper if e>0 else 1),e*h/2)) for e in(-1,1) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]
    mesh(p,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,g)
def tube(a,b,r,c,n=6,r2=None,caps=True,g=.12):
    a=V(a);b=V(b);r2=r if r2 is None else r2;d=(b-a).normalized()
    u=d.orthogonal().normalized();w=d.cross(u)
    ring=lambda p,q:[p+q*(u*math.cos(t*2*math.pi/n)+w*math.sin(t*2*math.pi/n)) for t in range(n)]
    f=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    if caps:f+=[tuple(range(n))[::-1],tuple(range(n,2*n))]
    mesh(ring(a,r)+ring(b,r2),f,c,g)
def path(ps,r,c,n=6):
    for a,b in zip(ps,ps[1:]):tube(a,b,r,c,n)
def slab(ps,y,d,c,g=.12):
    """Контур в плоскости XZ, вытянутый по Y"""
    n=len(ps);area=sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(ps,ps[1:]+ps[:1]))
    if area<0:ps=ps[::-1]
    mesh([(x,y-d/2,z) for x,z in ps]+[(x,y+d/2,z) for x,z in ps],
        [tuple(range(n)),tuple(range(2*n-1,n-1,-1))]+[(i,n+i,n+(i+1)%n,(i+1)%n) for i in range(n)],c,g)
def disc(x,y,z,r,c,d=.04,n=20):slab([(x+r*math.cos(t*2*math.pi/n),z+r*math.sin(t*2*math.pi/n)) for t in range(n)],y,d,c)
def quad(a,b,c_,d,c,g=.12):mesh([a,b,c_,d],[(0,1,2,3)],c,g)
def shadow(w,d,x=0,y=0):box(x,y,.012,w,d,.006,0x4a4234,.35)
def text(s,x,y,z,size,c,back=False):
    """Плоская надпись, центр в x,z. Лицом к -Y, с back — к +Y"""
    cu=bpy.data.curves.new('t','FONT');cu.body=s;cu.font=font;cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER';cu.resolution_u=1
    ob=bpy.data.objects.new('t',cu);bpy.context.scene.collection.objects.link(ob)
    me=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    k=-1 if back else 1
    mesh([(x+k*v.co.x,y,z+v.co.y) for v in me.vertices],[tuple(p.vertices) for p in me.polygons],c,0)
    bpy.data.objects.remove(ob)
def done(name):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    at=me.color_attributes.new('Col','FLOAT_COLOR','CORNER')
    for p in me.polygons:
        for l in p.loop_indices:at.data[l].color=cols[p.index]
    me.validate(clean_customdata=False)
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob)
    PROPS[name]=ob;verts.clear();faces.clear();cols.clear()

CONC,CONC2,IRON,WOOD,RUST,WHITE=0xa39c90,0x857e74,0x3a3b40,0x8a6440,0x7d4a30,0xe9dfcd
TEAL,YEL,RED,BLUE,GLASS,WARM,RUB=0x2f8580,0xdba53c,0xa8392c,0x3565a0,0x40505f,0xffce7a,0x1d1c20

# --- обочина ---------------------------------------------------------------
def pole(h=8.2):
    box(0,0,0,.34,.34,h,CONC,.3,taper=.6);box(0,0,0,.6,.6,.16,CONC2)
shadow(.9,.9);pole();path([(0,0,8.1),(0,-.5,8.75),(0,-1.4,9.05),(0,-2.1,9.05)],.045,IRON)
box(0,-2.35,8.96,.3,.78,.13,0x767a7c);box(0,-2.38,8.9,.24,.62,.07,0xfff0b8,0)
box(0,-.19,1.1,.2,.05,.34,0x6d7274);text('17',0,-.2,2.1,.24,0x2b2b2e);done('Lamp')

shadow(6.6,3.2)                                        # автобусный павильон
box(0,0,0,6.2,2.7,.16,CONC,.35);box(0,1.18,.16,5.8,.14,2.42,WHITE,.3)
for s in(-1,1):
    slab([(s*2.9,.16),(s*2.9,2.58),(s*2.76,2.58),(s*2.76,.16)],.2,2,TEAL)
    for i in range(5):box(s*2.92,-.55+i*.36,.62+(i%2)*.5,.03,.24,.24,[YEL,RED,WHITE][i%3],0,rx=.785)
slab([(-3.3,2.72),(0,2.5),(3.3,2.72),(3.3,2.92),(0,2.7),(-3.3,2.92)],-.05,3,CONC2)
box(0,-1.58,2.66,3.6,.07,.42,TEAL);text('МЕНДЕЛЕЕВСК',0,-1.625,2.87,.34,WHITE)
pal=[0x2f8580,0x4c9d94,YEL,0xc8693a,WHITE,0x3f6f94]     # мозаика: солнце, волна, цех
for i in range(26):
    for j in range(9):
        x=-2.5+i*.2;z=.62+j*.2;r=math.hypot(x-.9,z-1.72)
        c=YEL if r<.34 else 0xc8693a if r<.52 else TEAL if z<.95+.16*math.sin(x*3) else 0x3f6f94 if z<1.12+.16*math.sin(x*3) else WHITE
        if -2.1<x<-.9 and .9<z<1.4+(.5 if abs(x+1.8)<.15 or abs(x+1.2)<.15 else 0):c=RED
        box(x,1.1,z,.18,.03,.18,shade(c,random.uniform(.84,1.06)),0)
for i in range(4):box(0,.62+i*.11,.6,4.4,.09,.05,shade(WOOD,.9+.06*(i%2)))
for x in(-1.8,0,1.8):box(x,.78,.16,.12,.42,.44,CONC2)
box(2.25,1.09,1.3,.5,.02,.7,0xd9cfb4);text('ВЫВОЗ\nМУСОРА',2.25,1.075,1.65,.1,0x3a2f2f)
box(-2.2,-.9,.16,.2,.14,.03,0xc7b89a,rz=.4);tube((1.5,-.8,.18),(1.72,-.7,.18),.035,0x4f7a48)
done('BusStop')

def signpost(h=2.7):shadow(.4,.4);tube((0,0,0),(0,0,h),.035,0x8d9091,8)
signpost();box(0,-.05,2.0,.6,.03,.9,BLUE,0);box(0,-.07,2.08,.46,.01,.5,WHITE,0)
box(0,-.08,2.24,.32,.01,.22,0x26272b,0);box(0,-.08,2.17,.32,.01,.05,0x26272b,0)
for s in(-1,1):box(s*.1,-.08,2.13,.06,.01,.04,0x26272b,0)
box(0,-.05,1.55,.6,.03,.36,0xe9dfcd,0);text('№ 3  5  11',0,-.07,1.77,.1,0x26272b);text('6:20 – 22:40',0,-.07,1.64,.07,0x26272b);done('StopSign')

def rhomb(z,r,c,y):slab([(0,z-r),(r,z),(0,z+r),(-r,z)],y,.02,c,0)
signpost();rhomb(2.3,.5,WHITE,-.05);rhomb(2.3,.36,0xe7ab2b,-.07);done('PrioritySign')
signpost();box(0,-.05,1.95,.7,.03,.7,BLUE,0);slab([(-.29,2.03),(.29,2.03),(0,2.6)],-.07,.02,WHITE,0)
for a in[((0,2.38),(0,2.22)),((0,2.22),(-.09,2.08)),((0,2.22),(.09,2.08)),((0,2.33),(-.1,2.24)),((0,2.33),(.09,2.26))]:
    tube((a[0][0],-.085,a[0][1]),(a[1][0],-.085,a[1][1]),.018,0x1c1c20,4)
for i in range(4):box(-.15+i*.1,-.085,2.05,.05,.01,.03,0x1c1c20,0)
done('CrossSign')
for i,s in enumerate(('1','2','3')):
    signpost(2.4);box(0,-.05,2.0,.62,.03,.42,BLUE,0);text(s+' км',0,-.07,2.21,.22,WHITE);done('Km'+s)

shadow(5,.7);[tube((x,0,0),(x,0,3.6),.06,0x8d9091,8) for x in(-1.7,1.7)]
box(0,-.09,1.75,4.6,.05,1.85,WHITE,0);box(0,-.12,1.81,4.48,.02,1.73,0x2c5c9a,0)
for z,s,k in((3.12,'Набережные Челны',24),(2.68,'Ижевск',131),(2.24,'Парк, пруд',3)):
    text(s,-.35,-.14,z,.32,WHITE);text(str(k),1.85,-.14,z,.32,WHITE)
slab([(-2.1,2.14),(-1.95,2.32),(-1.8,2.14)],-.135,.01,WHITE,0);done('RoadBoard')

shadow(8,1.2);[tube((x,.2,0),(x,.2,3),.12,IRON,8) for x in(-2.4,2.4)]       # рекламный щит
box(0,.1,2.7,6.3,.3,3.3,IRON);box(0,-.08,2.8,6.1,.06,3.1,0xd8b271,0)
slab([(-3.04,2.82),(3.04,2.82),(3.04,3.5),(1.6,3.9),(.2,3.45),(-1.4,3.8),(-3.04,3.4)],-.12,.02,0x4d6a3b,0);disc(1.9,-.115,4.7,.62,0xf4e1a0,.01)
text('РЫНОК «КАМА»',-.4,-.14,5.35,.52,0x7d2a22);text('рассада · инструмент · пельмени',-.35,-.14,4.72,.24,0x43281f);text('с 8 до 18, въезд со двора',-.6,-.14,4.36,.2,0x43281f)
for s in(-1,1):tube((s*1.7,0,6),(s*1.7,-.7,6.25),.03,IRON);box(s*1.7,-.75,6.15,.4,.18,.12,0x60656a)
box(2.6,-.13,3.1,.7,.01,.5,0xc49d63,0,ry=.3);done('Billboard')

prof=[(-.02,.42),(.05,.47),(.05,.53),(-.03,.57),(.05,.61),(.05,.67),(-.02,.72)]          # отбойник, 4 м по X
for a,b in zip(prof,prof[1:]):quad((-2,-.08-a[0],a[1]),(2,-.08-a[0],a[1]),(2,-.08-b[0],b[1]),(-2,-.08-b[0],b[1]),0x9da1a0,.2)
for x in(-1,1):box(x,.03,0,.1,.12,.74,0x7b7f7f)
box(0,-.145,.55,.07,.02,.05,RED,0);box(0,0,.012,4,.35,.006,0x4a4234,.35);done('Rail')
shadow(.3,.3);box(0,0,0,.12,.12,.95,WHITE,taper=.85);box(0,0,.6,.125,.125,.17,0x1e1e22);box(0,-.066,.65,.05,.01,.09,0xff6a35,0);done('Marker')

# --- благоустройство --------------------------------------------------------
def bench():
    for x in(-.75,.75):
        box(x,0,0,.1,.5,.42,IRON);tube((x,.2,.4),(x,.34,.92),.03,IRON)
    for i in range(4):box(0,-.19+i*.125,.42,1.9,.1,.045,shade(0x5b7f62,.92+.08*(i%2)))
    for i in range(3):box(0,.24+i*.035,.55+i*.13,1.9,.035,.1,shade(0x5b7f62,.95+.05*(i%2)),rx=-.24)
shadow(2.1,.8);bench();done('Bench')
def bin_(x=0,y=0):
    tube((x,y,.06),(x,y,.62),.17,0x54695e,8,.23);tube((x,y,.6),(x,y,.63),.2,0x1f1f1f,8);box(x,y,0,.36,.3,.07,CONC2)
shadow(.6,.6);bin_();box(.31,-.1,.015,.14,.09,.02,0xd8cbb0,rz=.5);done('Bin')
shadow(1.7,1.7)                                                              # клумба из покрышки
for i in range(12):
    a=i*math.pi/6;b=a+math.pi/6
    P=lambda t,r,z:(r*math.cos(t),r*math.sin(t),z)
    c=0x3f6f94 if i%2 else 0xd9d2c2
    quad(P(a,.62,0),P(b,.62,0),P(b,.72,.16),P(a,.72,.16),c);quad(P(a,.72,.16),P(b,.72,.16),P(b,.6,.3),P(a,.6,.3),c);quad(P(a,.6,.3),P(b,.6,.3),P(b,.42,.24),P(a,.42,.24),RUB)
tube((0,0,.1),(0,0,.22),.46,0x3d2f26,12)
for i in range(10):
    a=random.uniform(0,6.28);r=random.uniform(.05,.36);x,y=r*math.cos(a),r*math.sin(a);h=random.uniform(.38,.62)
    tube((x,y,.2),(x*1.2,y*1.2,h),.014,0x4d6a35,3);tube((x*1.2,y*1.2,h),(x*1.2,y*1.2,h+.07),.03,[0xd9562f,YEL,0xb64a7c,WHITE][i%4],5,.07)
done('TyreBed')

shadow(3.6,2.9);box(0,0,0,3.1,2.4,.14,CONC2);box(0,.05,.14,2.9,2.1,2.3,0x3c7480,.2)          # ларёк
box(0,-1.02,1.05,2.3,.06,1.05,GLASS,0)
for i in range(4):box(-1.15+i*.767,-1.06,1.0,.05,.05,1.15,WHITE)
for i in range(22):box(-1.0+(i%11)*.2,-1.055,1.1+.42*(i//11),.11,.02,.2+.08*random.random(),random.choice([RED,YEL,0x5b8f4e,WHITE,0xc8693a,0x3f6f94]),0)
box(.75,-1.09,1.05,.5,.05,.4,WARM,0);box(.75,-1.2,1.0,.6,.26,.04,0x8d9091);box(0,-.15,2.44,3.3,2.7,.12,0x2d5963)
box(0,-1.5,2.42,3.1,.12,.46,RED);text('ПРОДУКТЫ 24',0,-1.575,2.65,.32,0xffe7b4)
box(-1.47,.3,.5,.04,.8,1.7,0x2f5b64);box(1.8,.4,.14,.5,.45,.28,0x9d7746,rz=.2);box(1.78,.42,.42,.46,.42,.26,0xb38a55,rz=-.1);box(-1.0,-1.15,.45,.3,.02,.42,WHITE,0);text('ЧАЙ\nКОФЕ',-1.0,-1.165,.66,.11,RED)
done('Kiosk')

shadow(9,7.4);box(0,0,0,8.4,6.4,.35,CONC2);box(0,0,.35,8,6,3.1,0xc9b494,.3)                    # сельский магазин
box(0,0,3.45,8.5,6.5,.2,0x5e5450);box(0,-3.14,2.75,5.4,.14,.62,BLUE);text('МАГАЗИН «КАМА»',0,-3.225,3.06,.42,WHITE)
for x in(-2.6,2.6):
    box(x,-3.03,1.05,1.9,.08,1.4,WHITE);box(x,-3.06,1.13,1.74,.06,1.24,0xf0b45c,0)
    for i in range(7):box(x-.75+i*.25,-3.12,1.1,.02,.02,1.3,IRON)
box(0,-3.05,.35,1.15,.1,2.15,0x5b3e33);box(0,-3.11,1.45,.4,.03,.6,GLASS,0);box(.42,-3.13,1.3,.05,.06,.25,0xb7b7b0)
box(0,-3.75,0,2.3,1.3,.32,CONC,.35);box(0,-4.5,0,2.3,.35,.16,CONC,.35);box(0,-3.8,2.62,2.6,1.5,.09,RUST)
for x in(-1.15,1.15):path([(x,-4.35,.3),(x,-4.35,1.2),(x,-3.1,1.2)],.025,IRON);tube((x,-4.4,.3),(x,-4.4,2.65),.035,IRON)
box(3.2,3.06,1.6,.9,.3,.6,0xc9c9c0);tube((-3,2.2,3.6),(-3,2.2,4.6),.1,RUST);box(1.7,-3.6,.0,.5,.4,.9,0xd9d3c5);text('ХЛЕБ',1.7,-3.81,.6,.16,RED)
done('Shop')

for k,(c,name) in enumerate(((0x4d6d5a,'GarageA'),(0x8a5038,'GarageB'),(0x5a6b7d,'GarageC'))):   # гаражи
    shadow(3.7,6.4);box(0,0,0,3.4,6,2.35,shade(c,.95),.3)
    slab([(-1.78,2.35),(1.78,2.35),(1.6,2.52),(0,2.72),(-1.6,2.52)],0,6.3,shade(RUST,.8+.15*k),.4)
    for s in(-1,1):
        box(s*.72,-3.04,.1,1.38,.07,2.05,c);box(s*.72,-3.09,.2,1.2,.04,.07,shade(c,.7));box(s*.72,-3.09,1.95,1.2,.04,.07,shade(c,.7));tube((s*.12,-3.1,.25),(s*1.3,-3.1,1.95),.022,shade(c,.7),4)
    box(.1,-3.12,1.0,.22,.07,.2,IRON);box(random.uniform(-.7,.7),-3.085,.12,.7,.02,.28,RUST,.6);text(str(17+k*3),-.75,-3.09,1.55,.3,WHITE)
    for y in(-1.8,0,1.8):
        for s in(-1,1):box(s*1.72,y,0,.06,.09,2.35,shade(c,.7))
    done(name)

shadow(6.4,2.4);box(0,.2,0,6,2.2,.1,CONC2,.4)                                                # мусорка
for x in(-3,3):box(x,.3,.1,.08,2,1.35,0x5c7f6a)
box(0,1.28,.1,6,.08,1.35,0x5c7f6a)
for i,c in enumerate((0x4b6a80,0x587a52,0x4b6a80)):
    x=-1.85+i*1.85;box(x,.3,.24,1.15,.95,.95,c,.3,taper=1.12)
    box(x,.3,1.16,1.38,1.16,.06,shade(c,.75));box(x,.3,1.2,1.1,.9,.04,0x26221f)
    for a in(-.45,.45):
        for b in(-.03,.63):tube((x+a,b,.1),(x+a,b,.24),.07,RUB,6)
    for _ in range(5):box(x+random.uniform(-.35,.35),.3+random.uniform(-.25,.25),1.15,.35,.3,.24,random.choice([0x23242a,0xb9b2a3,0x97724a,0x3f6f94]),rz=random.random()*3,taper=.7)
box(2.6,-.55,.1,.5,.4,.35,0x23242a,rz=.4,taper=.6);box(-.95,-.6,.02,.6,.45,.3,0xa27c4e,rz=.3);done('Dumpsters')

# --- двор ------------------------------------------------------------------
def frame(w,h,c,y=0):
    for s in(-1,1):
        tube((s*w/2,y-.55,0),(s*w/2,y,h),.04,c);tube((s*w/2,y+.55,0),(s*w/2,y,h),.04,c)
    tube((-w/2-.1,y,h),(w/2+.1,y,h),.045,c)
shadow(3.4,1.6);frame(3,2.2,RED)
for x in(-.7,.7):
    for s in(-1,1):tube((x+s*.22,0,2.2),(x+s*.22,.12*(1 if x>0 else -1),.5),.012,IRON,4)
    box(x,.12*(1 if x>0 else -1),.47,.5,.22,.04,YEL)
done('Swing')
shadow(1.2,4.2)                                                                              # горка
for s in(-1,1):
    tube((s*.35,.9,0),(s*.35,.9,2.3),.035,BLUE);tube((s*.35,.2,0),(s*.35,.2,2.3),.035,BLUE);tube((s*.35,.9,2.3),(s*.35,.2,2.3),.03,BLUE)
    tube((s*.3,1.75,0),(s*.35,.9,1.5),.03,RED);slab([(0,0)]*0 or [(s*.36-.02,.0),(s*.36+.02,0),(s*.36+.02,.01)],0,.01,BLUE)
    quad((s*.36,.2,1.5),(s*.36,.2,1.72),(s*.36,-2,.42),(s*.36,-2,.2),RED)
box(0,.55,1.46,.76,.75,.06,WOOD);quad((-.36,.2,1.5),(.36,.2,1.5),(.36,-2,.2),(-.36,-2,.2),0xa5abad)
for i in range(5):z=.25+i*.27;tube((-.32,1.75-z*.567,z),(.32,1.75-z*.567,z),.022,RED,4)
done('Slide')
shadow(3.4,3.4)                                                                              # песочница с грибком
for s in(-1,1):box(s*1.4,0,0,.16,2.96,.3,YEL);box(0,s*1.4,0,2.64,.16,.3,BLUE)
box(0,0,.02,2.64,2.64,.13,0xc7a468,.5);tube((0,0,.1),(0,0,2),.09,WHITE,8);tube((0,0,1.85),(0,0,2.5),1.25,RED,10,.12)
for i in range(7):
    a=i*.9;r=.55+.25*(i%2);box(r*math.cos(a),r*math.sin(a),2.14+(.8-r)*.33,.24,.24,.06,WHITE,0,rz=a)
tube((.8,.7,.15),(.8,.7,.42),.28,0xcfae74,8,.03);done('Sandbox')
shadow(2.6,2.6);n=8                                                                          # ракета-лазалка
for i in range(n):
    a=i*2*math.pi/n;c,s=math.cos(a),math.sin(a);path([(1.1*c,1.1*s,0),(.8*c,.8*s,1.2),(.8*c,.8*s,2.6),(.45*c,.45*s,3.4),(0,0,4.1)],.028,[RED,YEL,BLUE][i%3],5)
for z,r in((.5,.98),(1.2,.8),(1.9,.8),(2.6,.8),(3.1,.58)):
    for i in range(n):a=i*2*math.pi/n;b=a+2*math.pi/n;tube((r*math.cos(a),r*math.sin(a),z),(r*math.cos(b),r*math.sin(b),z),.022,WHITE,4)
done('Rocket')
shadow(2.6,.9)                                                                               # ковровыбивалка
for s in(-1,1):path([(s*1.2,0,0),(s*1.2,0,2),(s*1.2,0,2.02)],.04,0x5b7f62)
tube((-1.2,0,2),(1.2,0,2),.04,0x5b7f62);tube((-1.2,0,1.2),(1.2,0,1.2),.03,0x5b7f62)
box(-.1,-.06,.75,1.5,.03,1.3,0x8b2f2c);box(-.1,.06,.95,1.5,.03,1.1,0x7a2926);box(-.1,0,2.02,1.5,.15,.035,0x8b2f2c)
box(-.1,-.08,.85,1.3,.01,1.05,0xd2a45c,0);box(-.1,-.09,.92,1.16,.01,.9,0x6d2430,0)
for i in range(3):slab([(-.1,1.0+i*.26),(.12,1.13+i*.26),(-.1,1.26+i*.26),(-.32,1.13+i*.26)],-.098,.01,0xe2bf7d,0)
done('CarpetRack')
shadow(6.4,.6)                                                                               # бельё
for s in(-1,1):tube((s*3,0,0),(s*3,0,2.1),.045,0x6f767a);tube((s*3,-.45,2.1),(s*3,.45,2.1),.035,0x6f767a)
for y in(-.4,.4):tube((-3,y,2.1),(3,y,2.05),.008,WHITE,3)
for x,w,h,c,y in((-2.1,1.3,1.35,WHITE,-.4),(-.6,1.2,1.3,0x9fb6c9,-.4),(.9,.55,.7,RED,-.4),(1.7,.6,.75,0x5b7f62,-.4),(-1.6,.5,1.0,0x3b4a66,.4),(-.4,1.4,1.4,0xe5c9a8,.4),(1.6,1.3,1.2,0xd6d9d3,.4)):
    for i in range(4):
        a=x-w/2+w*i/4;b=a+w/4;q=.05*(-1)**i;quad((a,y+q,2.07-h),(b,y-q,2.07-h),(b,y,2.07),(a,y,2.07),shade(c,.93+.07*(i%2)),.05)
done('Laundry')
shadow(1.9,.6);[box(x,0,0,.09,.09,1.95,0x5a4636) for x in(-.75,.75)]                         # доска объявлений
box(0,0,.85,1.6,.06,1.0,0x6d7f6f);slab([(-1,1.95),(1,1.95),(.95,2.0),(0,2.2),(-.95,2.0)],0,.4,RED)
for i in range(11):box(-.62+(i%5)*.31,-.04-.002*i,.93+(i//5)*.27+random.uniform(-.03,.05),.2,.005,.25,random.choice([WHITE,0xd9cfa2,0xb9cdd2,0xe0b9a0]),0,ry=random.uniform(-.12,.12))
text('ОБЪЯВЛЕНИЯ',0,-.04,1.79,.13,WHITE);done('Board')
shadow(1.3,1.3);box(0,0,0,.95,.95,.1,CONC2)                                                  # таксофон
for x in(-.43,.43):
    for y in(-.43,.43):box(x,y,.1,.06,.06,2.1,BLUE)
box(0,0,2.2,1,1,.24,BLUE);text('ТЕЛЕФОН',0,-.51,2.32,.16,WHITE)
for a in((0,.43,.9,.02),(-.43,0,.02,.9),(.43,0,.02,.9)):box(a[0],a[1],.75,a[2],a[3],1.4,0x74909c,0)
box(0,.33,1.15,.36,.16,.5,0xb8472f);box(-.09,.24,1.2,.07,.07,.36,RUB);box(.08,.245,1.36,.14,.02,.17,0xc9c9c4);path([(-.09,.22,1.2),(.02,.15,.95),(.14,.24,1.18)],.012,0x8d9091,4);done('Phone')
shadow(3.4,3.4);box(0,0,0,3,3,2.9,0xb7a590,.35);box(0,0,2.9,3.3,3.3,.16,CONC2);box(0,0,0,3.05,3.05,.4,CONC2)   # подстанция
for x in(-.62,.62):box(x,-1.52,.4,1.1,.06,1.95,0x6b7580);[box(x,-1.56,1.5+i*.12,.7,.04,.05,0x3c4247) for i in range(5)]
slab([(-.82,1.15),(-.42,1.15),(-.62,1.5)],-1.56,.02,YEL,0);slab([(-.6,1.44),(-.7,1.29),(-.63,1.29),(-.65,1.18),(-.55,1.33),(-.61,1.33)],-1.575,.01,RUB,0)
text('ТП-114',.9,-1.52,2.62,.24,0x3a3430);done('Substation')

# --- частный сектор ----------------------------------------------------------
shadow(.7,.9);tube((0,0,0),(0,0,1.05),.11,BLUE,8);tube((0,0,1.05),(0,0,1.18),.14,BLUE,8,.06);path([(0,-.08,.85),(0,-.34,.85),(0,-.38,.72)],.035,BLUE);tube((0,.05,1),(.42,.1,1.16),.02,IRON)
tube((0,-.4,.02),(0,-.4,.3),.12,0x9aa0a2,8,.16);box(0,-.35,0,.8,.8,.03,CONC2,.4);done('Pump')
shadow(2.6,1.2)                                                                              # поленница
for j in range(6):
    for i in range(9-(j%2)):
        r=.12;x=-1.05+i*.26+(j%2)*.13;tube((x,-.35,.12+j*.215),(x,.35,.12+j*.215),r,shade(0x7a5a3c,random.uniform(.8,1.1)),6,caps=False)
        slab([(x+r*.95*math.cos(t*math.pi/3),.12+j*.215+r*.95*math.sin(t*math.pi/3)) for t in range(6)],0,.71,shade(0xd0a56c,random.uniform(.85,1.05)))
box(0,0,1.42,2.6,1.05,.04,0x6e7478,rx=.09);done('Woodpile')
shadow(1.9,1.9)                                                                              # колодец
for j in range(4):
    for s in(-1,1):box(s*.55,0,j*.22,.16,1.35,.2,shade(WOOD,.9+.05*j));box(0,s*.55,j*.22+.05,1.35,.16,.2,shade(WOOD,.95))
box(0,0,.7,.94,.94,.03,0x15181c)
for s in(-1,1):box(s*.62,0,.8,.1,.1,1.3,WOOD);quad((-.95,s*.85,1.85),(.95,s*.85,1.85),(.95,0,2.6),(-.95,0,2.6),0x6e3034,.3)
for x in(-.8,.8):mesh([(x,-.75,1.9),(x,.75,1.9),(x,0,2.55)],[(0,1,2)],WOOD)
tube((-.6,0,1.55),(.75,0,1.55),.09,0x6d5136,8);path([(.75,0,1.55),(.75,0,1.25),(.95,0,1.25)],.022,IRON);tube((0,.02,1.5),(0,.02,1.1),.01,IRON,3);tube((0,.02,.84),(0,.02,1.1),.11,0x9aa0a2,8,.14);done('Well')
for s in(-3,3):tube((s,0,0),(s,0,4.6),.075,YEL,8);box(s,0,.0,.3,.3,.1,CONC2)                  # газовая труба над проездом
tube((-3,0,4.6),(3,0,4.6),.075,YEL,8);tube((-9,0,2.3),(-3,0,2.3),.075,YEL,8);tube((3,0,2.3),(9,0,2.3),.075,YEL,8)
for x in(-9,-6,6,9):tube((x,0,0),(x,0,2.3),.045,0x8a8478)
tube((3,0,1.5),(3,0,1.62),.17,RED,10);done('GasPipe')
shadow(3.05,.4);box(0,0,0,2.9,.32,.3,CONC2);box(0,0,.3,2.98,.12,2.2,CONC,.35)                 # забор ПО-2
for i in range(7):
    for j in range(5):
        x=-1.2+i*.4;z=.52+j*.42
        for s in(-1,1):
            p=[(x-.17,s*.06,z),(x,s*.06,z-.18),(x+.17,s*.06,z),(x,s*.06,z+.18)];t=(x,s*.125,z)
            for a in range(4):mesh([p[a],p[(a+1)%4],t],[(0,1,2)],shade(CONC,[.8,1.08,1.16,.9][a]),.2)
done('ConcreteFence')
tube((-.75,0,.75),(.75,0,.75),.75,0xb08f45,14,g=.6)                                           # рулон соломы
for s in(-1,1):
    for r in(.52,.26):tube((s*.755,0,.75),(s*(.76+.02*(1-r)),0,.75),r,shade(0xd0b064,.8+.4*(r!=.4)*.5),14,g=.5)
for x in(-.4,0,.4):tube((x-.02,0,.75),(x+.02,0,.75),.76,0x8d7136,14)
shadow(1.9,1.6);done('HayBale')

# --- кузов без колёс -----------------------------------------------------------
shadow(2.1,4.6);C=0xa5752f
for x in(-.7,.7):
    for y in(-1.35,1.35):box(x,y,0,.36,.28,.2,0x96503a);box(x,y,.2,.28,.36,.1,0x96503a)
box(0,0,.32,1.62,4.05,.24,shade(C,.8),.4);box(0,0,.5,1.64,4.1,.36,C,.45)
slab([(0,0)]*0 or [(-.8,.84),(.8,.84),(.66,1.38),(-.66,1.38)],.25,2.0,0x2a2d31)
box(0,.25,1.36,1.38,1.75,.06,C,.45)
for s in(-1,1):
    for y,k in((-.75,.42),(.3,0),(1.24,-.42)):tube((s*.8,y,.84),(s*.67,y+k,1.38),.045,C,4)
    disc(s*.58,-2.07,.7,.13,0x34363a);box(s*.62,2.06,.62,.22,.03,.14,0x6d2420)
    for y in(-1.35,1.35):
        n=10;tube((s*.72,y,.44),(s*.83,y,.44),.36,0x1b1a1c,n)
box(0,-2.08,.6,.9,.03,.2,0x26272b);box(0,-2.12,.42,1.7,.1,.1,0x8d9091,rz=.05);box(.3,-1.35,.86,.8,.95,.02,RUST,.7);box(-.84,.2,.55,.02,.8,.25,RUST,.7);done('Wreck')

# --- дорога --------------------------------------------------------------------
tube((0,0,.0),(0,0,.022),.42,CONC2,14);tube((0,0,.02),(0,0,.03),.34,0x4b4643,14)
for i in range(3):box(-.12+i*.12,0,.03,.05,.4,.006,0x6a625c)
done('Manhole')
def blot(rx,ry,c,z,g,n=11):
    p=[(rx*random.uniform(.7,1.1)*math.cos(i*2*math.pi/n),ry*random.uniform(.7,1.1)*math.sin(i*2*math.pi/n),z) for i in range(n)];mesh(p,[tuple(range(n))],c,g)
blot(1.5,.9,0x463f41,.024,.3);blot(.9,.4,0x3c3638,.028,.2);done('PatchA')
box(0,0,.018,1.7,3.4,.008,0x4a4345,.35);box(.05,.2,.022,1.3,1.1,.008,0x3f393b,.3);done('PatchB')
def crack(x,y,a,l,w):
    for i in range(l):
        nx,ny=x+.45*math.cos(a),y+.45*math.sin(a);u=V((-math.sin(a),math.cos(a),0))*w
        quad((x-u.x,y-u.y,.026),(nx-u.x,ny-u.y,.026),(nx+u.x,ny+u.y,.026),(x+u.x,y+u.y,.026),0x2f2a2c,.1)
        if i==3:crack(nx,ny,a+.9,3,w*.7) if l>4 else None
        x,y,a=nx,ny,a+random.uniform(-.55,.55)
crack(-1.6,-.3,.1,8,.022);crack(-.6,.6,-.5,4,.016);done('Crack')

# --- деревья --------------------------------------------------------------------
def soil(r):tube((0,0,.008),(0,0,.014),r,0x5c5a30,9,g=.7)
def blob(x,y,z,rx,rz,c,n=5):
    """Листва: неровный многогранник с разным тоном граней"""
    rings=[(-.95,.35),(-.45,.9),(.2,1),(.7,.62)];P=[]
    for h,r in rings:
        o=random.random()
        for i in range(n):a=(i+o)*2*math.pi/n;q=r*random.uniform(.78,1.16);P.append((x+rx*q*math.cos(a),y+rx*q*math.sin(a),z+rz*(h+random.uniform(-.12,.12))))
    P.append((x,y,z+rz*1.08));P.append((x,y,z-rz))
    for j in range(3):
        for i in range(n):mesh([P[j*n+i],P[j*n+(i+1)%n],P[j*n+n+(i+1)%n],P[j*n+n+i]],[(0,1,2),(0,2,3)],shade(c,random.uniform(.82,1.12)),.7)
    for i in range(n):mesh([P[3*n+i],P[3*n+(i+1)%n],P[-2]],[(0,1,2)],shade(c,random.uniform(.95,1.18)),.7);mesh([P[(i+1)%n],P[i],P[-1]],[(0,1,2)],shade(c,.7),.7)
for k,name in enumerate(('BirchA','BirchB')):
    soil(.95);h=7.5+k*1.5;b=.35-.6*k
    P=[V((b*math.sin(t*1.3)*t,.2*t*t,h*.92*t)) for t in(0,.22,.45,.7,1)]
    for i in range(4):
        r=lambda j:.15*(1-j/5);tube(P[i],P[i+1],r(i),0xe2ddd0,7,r(i+1),False)
        for _ in range(6-i):
            q=P[i].lerp(P[i+1],random.random());a=random.random()*6.28;box(q.x+r(i)*.8*math.cos(a),q.y+r(i)*.8*math.sin(a),q.z,.13,.06,.07,0x2a2726,0,rz=a+1.57)
    for i in range(6):
        z=h*(.42+.094*i);a=i*2.4+k;l=1.35*(1-i/8.5);c=P[2].lerp(P[4],i/6);e=V((c.x+l*math.cos(a),c.y+l*math.sin(a),z+.5))
        tube((c.x,c.y,z-.25),e,.035,0x8d8577,4,.015,False);blob(e.x,e.y,e.z-.15,1.02-.06*i,1.15,[0x6f7f33,0x8a8a36,0xa8923a][(i+k)%3])
    blob(P[4].x,P[4].y,h*.97,.75,1.1,0x7f8635);done(name)
soil(1.5);tube((0,0,0),(0,0,2),.17,0x5a4232,7,.14)           # ель
for i in range(6):
    z=1.1+i*1.15;r=1.9*(1-i/6.6);n=9;o=random.random();c=shade(0x35502f,.9+.06*i)
    for j in range(n):
        a=(j+o)*2*math.pi/n;b=a+2*math.pi/n;m=(a+b)/2;q=r*random.uniform(.88,1.12);t=(0,0,z+1.75)
        A=(r*.72*math.cos(a),r*.72*math.sin(a),z+.12);B=(r*.72*math.cos(b),r*.72*math.sin(b),z+.12);T=(q*math.cos(m),q*math.sin(m),z-.22)
        mesh([A,T,t],[(0,1,2)],shade(c,random.uniform(.85,1.1)),.6);mesh([T,B,t],[(0,1,2)],shade(c,random.uniform(.75,1)),.6)
done('Spruce')
soil(1.05);[blob(x,y,z,r,r*.85,c,7) for x,y,z,r,c in((-.55,0,.55,.7,0x586b34),(.5,.15,.62,.78,0x4a6030),(.05,-.35,.45,.6,0x6a7a3a))]
for _ in range(14):a=random.random()*6.28;tube((.9*math.cos(a),.75*math.sin(a),.5+.5*random.random()),(.95*math.cos(a),.8*math.sin(a),.62+.5*random.random()),.05,0x9d3b3a,4)
done('Bush')

# --- город ----------------------------------------------------------------------
def tree_low(name,h,c,n,seed):                                                 # лёгкие липы для улиц
    random.seed(seed);soil(.7);tube((0,0,0),(.08,0,h*.5),.13,0x54463a,5,.08,False)
    for i in range(n):
        a=i*2.3;r=0 if i==n-1 else .75;z=h*(.5+.17*i/n*2.2)
        x,y=r*math.cos(a),r*math.sin(a);q=1.45 if i<n-1 else 1.2;P=[];m=5
        for hh,rr in((-.8,.55),(.1,1)):
            o=random.random()
            for k in range(m):t=(k+o)*2*math.pi/m;P.append((x+q*rr*math.cos(t)*random.uniform(.85,1.15),y+q*rr*math.sin(t)*random.uniform(.85,1.15),z+q*hh))
        P.append((x,y,z+q*1.05))
        for k in range(m):
            j=(k+1)%m;mesh([P[k],P[j],P[m+j],P[m+k]],[(0,1,2,3)],shade(c,random.uniform(.78,1)),.7);mesh([P[m+k],P[m+j],P[-1]],[(0,1,2)],shade(c,random.uniform(.95,1.2)),.7)
    done(name)
tree_low('LindenA',6.6,0x5f7434,4,3);tree_low('LindenB',7.6,0x788037,5,8);tree_low('LindenC',5.4,0x94803a,3,5)

# подъезд: стена дома — плоскость y=0
box(0,-.9,0,2.8,1.8,.18,CONC,.35);box(0,-1.98,0,2.2,.36,.09,CONC2,.35)
box(0,-.1,.18,2.5,.2,2.5,0xb0a596,.3);box(0,-.22,.18,1.25,.06,2.15,0x5a4a40);box(-.05,-.26,.24,1.05,.04,2.0,0x6e5a4b);box(.4,-.3,1.2,.05,.05,.3,0xb9b9b4)
box(.98,-.22,1.3,.28,.05,.4,0x30343a);box(0,-.95,2.72,3,1.9,.14,CONC2,.3);box(0,-.24,2.45,.4,.06,.14,0xffe2a0,0)
for x in(-1.3,1.3):box(x,-1.7,.18,.12,.12,2.55,0x8d8577)
box(-.98,-.22,1.25,.4,.02,.52,0xd8cfb8,0);done('Porch')

def front(name,title,c,c2,w=6.4):                                              # витрина на стене
    box(0,-.75,0,w*.5,1.5,.15,CONC,.35);box(0,-.12,.0,w,.24,3.0,shade(c2,1),.15)
    for x in(-w*.3,w*.3):
        box(x,-.26,.75,w*.3,.05,1.75,WHITE);box(x,-.29,.83,w*.3-.16,.05,1.59,0xf2bd68,0);box(x,-.33,.83,.05,.03,1.59,WHITE)
        for i in range(4):box(x-w*.1+i*w*.066,-.325,.86,.2,.02,random.uniform(.3,.7),random.choice([c,0x6f8f4e,0xc8693a,0x3f6f94,WHITE]),0)
    box(0,-.27,.15,1.15,.06,2.2,0x4a4f55);box(0,-.31,.35,.95,.04,1.8,0x8aa3ad,0)
    box(0,-.3,2.72,w,.5,.72,c);text(title,0,-.56,3.08,.42 if len(title)<13 else .33,0xfff3d6);done(name)
front('FrontPharmacy','АПТЕКА',0x2f7d4f,0xd9d6c8);front('FrontFood','ПРОДУКТЫ',0xa8392c,0xd8c29c);front('FrontBank','СБЕРКАССА',0x2d6b4a,0xc9c4b4)
front('FrontCafe','ПЕЛЬМЕННАЯ',0x6d3b2c,0xd0a769);front('FrontBread','ГОРЯЧИЙ ХЛЕБ',0xc07a2c,0xe4d3b0);front('FrontFlowers','ЦВЕТЫ',0x9a4a78,0xd9d2c2)
front('FrontPhones','СВЯЗЬ · РЕМОНТ',0x3565a0,0xc4c9cc);front('FrontGoods','ХОЗТОВАРЫ',0x4d6d5a,0xcbbfa8)

def board(name,s,w,h,c,tc,size):box(0,-.1,-h/2,w,.2,h,c);text(s,0,-.215,0,size,tc);done(name)
board('SignStation','МЕНДЕЛЕЕВСК',9,1.1,0x6b3a2e,0xffe7b4,.85);board('SignCulture','ДВОРЕЦ КУЛЬТУРЫ',14,1.3,0x7a2f2c,0xffe7b4,1)
board('SignIce','ЛЕДОВЫЙ ДВОРЕЦ «АЙСБЕРГ»',21,1.6,0x2c5c9a,WHITE,1.15);board('SignAdmin','АДМИНИСТРАЦИЯ',9,.9,0x5a2a2a,0xffe7b4,.68)
board('SignSchool','ШКОЛА',4.4,.9,0x3565a0,WHITE,.66);board('SignKinder','ДЕТСКИЙ САД',6.2,.85,0xc8693a,WHITE,.6);board('SignMarket','МАГАЗИН',5.4,.95,RED,0xffe7b4,.7)

shadow(4.2,1.9);box(0,0,0,4,1.6,.1,CONC,.35)                                   # городская остановка
for x in(-1.8,1.8):
    for y in(-.55,.6):tube((x,y,.1),(x,y,2.35),.04,0x4d6d7c,5)
    box(x,.02,.5,.03,1.1,1.5,0x7fa0aa,0)
box(0,.62,.5,3.6,.03,1.5,0x7fa0aa,0);box(0,-.05,2.35,4.3,1.7,.1,0x34566a);box(0,-.93,2.25,2.6,.05,.32,YEL);text('ОСТАНОВКА',0,-.965,2.41,.22,0x26272b)
for i in range(3):box(0,.25+i*.12,.5,2.6,.1,.04,WOOD)
for x in(-1,1):box(x,.37,.1,.08,.3,.4,IRON)
box(1.4,.59,.95,.6,.02,.8,0xd8b271,0);done('CityStop')

STREETS=[l.split('|')[1] for l in open(os.path.join(HERE,'../asstra/Assets/Highway/Editor/Town.txt')) if l.startswith('P|')]
for s in sorted(set(STREETS)):
    t=s.replace('улица','ул.').replace('переулок','пер.').replace('бульвар','бул.')
    tube((0,0,0),(0,0,2.75),.03,0x8d9091,5);w=max(1.1,len(t)*.105+.2)
    box(0,0,2.42,w,.03,.3,0x2c5c9a,0);text(t,0,-.02,2.57,.17,WHITE);text(t,0,.02,2.57,.17,WHITE,True);done('Name '+s)

shadow(3.8,.5);[tube((x,0,0),(x,0,2.6),.05,0x8d9091,6) for x in(-1.5,1.5)]     # въезд в город
box(0,-.07,1.7,4,.05,1,WHITE,0);box(0,-.1,1.74,3.92,.01,.92,0x26272b,0);box(0,-.11,1.77,3.86,.01,.86,WHITE,0);text('МЕНДЕЛЕЕВСК',0,-.12,2.2,.48,0x26272b);done('TownSign')
shadow(5,.7);[tube((x,0,0),(x,0,3.6),.06,0x8d9091,6) for x in(-1.7,1.7)]
box(0,-.09,1.9,4.6,.05,1.7,WHITE,0);box(0,-.12,1.96,4.48,.02,1.58,0x2c5c9a,0)
text('← Менделеевск, центр',-.1,-.14,3.2,.33,WHITE);text('← Вокзал',-1.05,-.14,2.76,.3,WHITE);text('↑ Бизяки',-1.08,-.14,2.3,.33,WHITE);done('BoardTown')

shadow(1.2,1.2);box(0,0,0,.7,.9,1.1,0xb9b2a4,.3);box(0,-.1,1.1,.3,.5,.12,IRON)  # шлагбаум поднят
P0=V((0,-.5,1.0));dr=V((.28,0,.96)).normalized()
for i in range(9):tube(P0+dr*i*.6,P0+dr*(i+1)*.6,.055,RED if i%2 else WHITE,4)
box(-.35,-.5,.6,.5,.12,.6,0x4a4a4c);tube((-.9,0,0),(-.9,0,3),.05,0x8d9091,6)
for s in(-1,1):box(-.9,-.07,2.45,1.35,.04,.16,WHITE,0,ry=s*.52);box(-.9,-.095,2.51,1.2,.01,.04,RED,0,ry=s*.52)
for x in(-1.15,-.65):disc(x,-.08,1.9,.16,0x1c1c20,.1,10);disc(x,-.14,1.9,.11,0xc23a2a,.02,10)
done('Barrier')
shadow(.5,.5);tube((0,0,0),(0,0,3.3),.055,0x8d9091,6);box(0,-.1,2.35,.34,.24,.95,0x24262a)      # светофор
for z,c in((3.12,0x5a201c),(2.83,0x5e4a1c),(2.54,0x4fe07c)):disc(0,-.235,z,.1,c,.02,10);box(0,-.28,z+.09,.24,.12,.02,0x24262a)
done('TrafficLight')
shadow(1.9,1.9);tube((0,0,0),(0,0,.25),.8,CONC2,12);tube((0,0,.25),(0,0,2.7),.62,0xcbbd9f,12);tube((0,0,2.7),(0,0,2.85),.8,TEAL,12);tube((0,0,2.85),(0,0,3.35),.72,TEAL,12,.08)
for i in range(12):
    a=i*math.pi/6;b=a+math.pi/6;z=.5+.95*(i%2);u=.632
    quad((u*math.cos(a),u*math.sin(a),z),(u*math.cos(b),u*math.sin(b),z),(u*math.cos(b),u*math.sin(b),z+1),(u*math.cos(a),u*math.sin(a),z+1),[0xa8392c,0xe0b9a0,0x3f6f94,YEL,0xd9cfb4][i%5],0)
done('AdPillar')
for x in(-1.4,0,1.4):tube((x,0,0),(x,0,.95),.03,0x4d6d5a,4)                    # ограждение тротуара
for z in(.35,.92):tube((-1.45,0,z),(1.45,0,z),.025,0x4d6d5a,4)
for i in range(7):tube((-1.2+i*.4,0,.35),(-1.2+i*.4,0,.92),.012,WHITE,3)
done('Fence')
for r,z,c in((3.2,.32,CONC),(2.9,.36,0x3d2f26)):tube((0,0,0),(0,0,z),r,c,16,g=.4)               # клумба
random.seed(4)
for i in range(46):
    a=random.uniform(0,6.28);r=random.uniform(.2,2.7);x,y=r*math.cos(a),r*math.sin(a);h=random.uniform(.5,.72)
    tube((x,y,h-.2),(x,y,h),.11,RED if r<1.1 else YEL if r<1.9 else WHITE,4,.13)
done('FlowerBed')
for s in(-1,1):tube((s*2.5,0,0),(s*2.5,0,2.2),.06,WHITE,5);tube((s*2.5,0,2.2),(s*2.5,1.2,0),.03,WHITE,3)
tube((-2.5,0,2.2),(2.5,0,2.2),.06,WHITE,5);done('Goal')
n=12                                                                            # купол и минарет
for (r1,z1),(r2,z2) in zip([(3.4,0),(3.6,.9),(3.1,2.1),(1.9,3.2),(.5,3.9)],[(3.6,.9),(3.1,2.1),(1.9,3.2),(.5,3.9),(.03,5.3)]):tube((0,0,z1),(0,0,z2),r1,0x2f8580,n,r2,False)
done('Dome')
tube((0,0,0),(0,0,13),1.3,0xd9cdb4,8,1.0);tube((0,0,13),(0,0,13.5),1.6,WHITE,8);tube((0,0,13.5),(0,0,16.5),.85,0xd9cdb4,8,.8);tube((0,0,16.5),(0,0,21.5),1.1,0x2f8580,8,.03);disc(0,0,22,.32,YEL,.06,10);done('Minaret')

# --- улица Гассара: мосты, Тойма, парк, заводы --------------------------------
box(0,0,0,3,.34,.5,CONC,.35);box(0,0,.5,3.02,.42,.1,CONC2,.3)                    # перила моста
for x in(-1.45,0,1.45):box(x,0,.6,.1,.1,.62,0x3c6f7a)
for z in(.78,1.2):box(0,0,z,3,.06,.07,0x3c6f7a)
for i in range(4):box(-1.08+i*.72,0,.78,.05,.04,.45,WHITE,0)
done('BridgeRail')
for x in(-.95,.95):box(x,0,0,.1,.1,1,WOOD,.3)                                     # мостик в парке
for z in(.45,.92):box(0,0,z,2,.07,.09,0xa87b4e,.3)
done('WoodRail')
random.seed(12)
for i in range(16):
    a=random.uniform(0,6.28);r=random.uniform(.1,.95);x,y=r*math.cos(a),r*math.sin(a);h=random.uniform(1.1,2.1);l=random.uniform(-.25,.25)
    mesh([(x-.05,y,0),(x+.05,y,0),(x+l,y+l*.5,h)],[(0,1,2)],shade(0x6d7a3c,random.uniform(.8,1.25)),.4)
    if i%3==0:tube((x+l*.8,y+l*.4,h*.8),(x+l,y+l*.5,h*.98),.045,0x5a3a24,4)
done('Reeds')
random.seed(21);soil(.8);tube((0,0,0),(.25,0,3),.24,0x5b4a3a,6,.15,False)         # ива
blob(.2,0,4.6,1.9,1.5,0x76863a,6)
for i in range(13):
    a=i*.483;r=random.uniform(1.6,2.3);x,y=.2+r*math.cos(a),r*math.sin(a);z=random.uniform(4.2,4.9);w=.5;q=(-math.sin(a)*w,math.cos(a)*w)
    mesh([(x-q[0],y-q[1],z),(x+q[0],y+q[1],z),(x*1.16,y*1.16,random.uniform(.9,1.9))],[(0,1,2)],shade(0x7f8c3e,random.uniform(.8,1.2)),.5)
done('Willow')
P0=[(-.35,-1.5),(.35,-1.5),(.62,-.4),(.55,.9),(0,1.8),(-.55,.9),(-.62,-.4)]        # лодка
n=len(P0);mesh([(x*.7,y*.92,.02) for x,y in P0]+[(x,y,.42) for x,y in P0],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n))],0x3f6f94,.2)
for y in(-.7,.4):box(0,y,.28,1.1,.24,.05,WOOD)
tube((-.6,-.1,.42),(-1.7,-.5,.08),.025,WOOD,4);tube((.6,-.1,.42),(1.7,-.5,.08),.025,WOOD,4);done('Boat')
shadow(4.6,4.6);tube((0,0,0),(0,0,.18),2.3,CONC,8,g=.3)                            # беседка
for i in range(8):
    a=(i+.5)*math.pi/4;x,y=2.05*math.cos(a),2.05*math.sin(a);tube((x,y,.18),(x,y,2.5),.07,WHITE,5)
    b=a+math.pi/4
    if i!=5:
        X,Y=2.05*math.cos(b),2.05*math.sin(b)
        for z in(.55,.95):tube((x,y,z),(X,Y,z),.035,WHITE,4)
        tube((x*.86,y*.86,.6),(X*.86,Y*.86,.6),.14,WOOD,4)
tube((0,0,2.5),(0,0,3.7),2.65,0x365553,8,.05);done('Gazebo')
shadow(5,5);tube((0,0,0),(0,0,2.2),2.1,CONC2,10,1.9,g=.3)                          # заводская труба
hs=[2.2,9,16,22,26,30,34]
for i in range(6):r=lambda z:1.75-.75*(z/34);tube((0,0,hs[i]),(0,0,hs[i+1]),r(hs[i]),[0x9a5f48,0x94593f,0x9a5f48,WHITE,RED,WHITE][i],10,r(hs[i+1]),i==5,g=.35)
tube((0,0,33.4),(0,0,34.2),1.16,0x4a3a34,10);done('Chimney')
shadow(9,9);tube((0,0,0),(0,0,.3),4.1,CONC2,14,g=.3);tube((0,0,.3),(0,0,6.6),3.7,0xb9b5a8,14,g=.25);tube((0,0,6.6),(0,0,7.5),3.75,0x9b988e,14,.4)
for z in(2.3,4.4):tube((0,0,z),(0,0,z+.12),3.76,0x7d7a72,14)
tube((-.25,-3.85,0),(-.25,-3.85,7),.03,IRON,4);tube((.25,-3.85,0),(.25,-3.85,7),.03,IRON,4)
for i in range(11):box(0,-3.85,.5+i*.6,.5,.03,.03,IRON)
box(0,-3.62,3.2,3.2,.2,.7,0xb9b5a8);text('ХИМИЯ',0,-3.74,3.55,.55,RED);done('Tank')
for x in(-3.4,3.4):box(x,0,0,.7,.7,4.6,0xb67854,.3);box(x,0,4.6,.95,.95,.18,CONC)  # ворота завода
box(0,0,4.0,6.4,.3,.85,0x3565a0,0);text('ХИМЗАВОД ИМ. Л. Я. КАРПОВА',0,-.165,4.42,.36,WHITE)
shadow(8,1.2)
for s in(-1,1):
    for i in range(6):box(s*(2.95-.02)+(-s)*0,(-.1-i*.45),.15,.05,.05,1.9,0x4d6d5a)
    for z in(.3,1.9):box(s*2.93,-1.25,z,.05,2.6,.06,0x4d6d5a)
done('PlantGate')
board('SignMuseum','КРАЕВЕДЧЕСКИЙ МУЗЕЙ',6.6,.75,0x5a2f2a,0xffe7b4,.5);board('SignBread','ХЛЕБОЗАВОД',5.6,.9,0xc8963a,WHITE,.68)

# --- экспорт --------------------------------------------------------------------
os.makedirs(os.path.dirname(OUT),exist_ok=True)
for o in bpy.data.objects:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,
    apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',colors_type='LINEAR',bake_anim=False,add_leaf_bones=False)
tot=0
for n,o in PROPS.items():
    o.data.calc_loop_triangles();t=len(o.data.loop_triangles);tot+=t;print('PROP',n,t,[round(d,2) for d in o.dimensions])
print('TOTAL',len(PROPS),tot)

# --- контактный лист -------------------------------------------------------------
x=y=row=0
for n,o in PROPS.items():
    w,d=max(o.dimensions.x,1.2),max(o.dimensions.y,1.2)
    if x+w>44:x=0;y-=row+5.2;row=0
    o.location=(x+w/2,y,0);x+=w+1;row=max(row,d)
sc=bpy.context.scene;sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading
sh.light='STUDIO';sh.color_type='VERTEX';sh.show_cavity=True;sh.show_shadows=True
sc.world=bpy.data.worlds.new('w');sc.world.color=(.32,.27,.25);sh.background_type='WORLD'
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));sc.collection.objects.link(cam);sc.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=62;cam.data.clip_end=500
sc.render.resolution_x=2400;sc.render.resolution_y=1500
c=V((22,y/2,2));cam.rotation_euler=(math.radians(60),0,math.radians(0));cam.location=c+cam.rotation_euler.to_matrix()@V((0,0,120))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,'street.blend'))
sc.render.filepath=os.path.join(HERE,'street.png');bpy.ops.render.render(write_still=True)
