# Переводит данные OpenStreetMap (osm.json, © участники OpenStreetMap, ODbL) в координаты игры.
# Выход: asstra/Assets/Highway/Editor/Town.txt. Точка старта 55.871052, 52.297829, ось Z вдоль трассы.
import json,math,os,random
HERE=os.path.dirname(os.path.abspath(__file__));D=json.load(open(HERE+'/osm.json'))['elements']
LAT,LON,HEAD,OX=55.871052,52.297829,math.radians(29.801094),23.789
S,C=math.sin(HEAD),math.cos(HEAD)
def G(p):
    e=(p['lon']-LON)*111320*math.cos(math.radians(LAT));n=(p['lat']-LAT)*111320
    return(e*C-n*S+OX,e*S+n*C)
shore=lambda t:228+.033*t+7*math.sin(t*.016)+4*math.sin(t*.037)
Z0,Z1,X0=560,3780,-1000
WX,WZ=-1830,2955                                   # к северу от WZ карта шире: улица Гассара, Тойма, парки
north=lambda p:WX<p[0]<shore(p[1])-12 and WZ<p[1]<Z1
def inside(p):return(X0<p[0]<shore(p[1])-12 or north(p)) and Z0<p[1]<Z1 and not(p[0]>100 and p[1]<1290)
def pip(q,P):
    r=False
    for a,b in zip(P,P[1:]+P[:1]):
        if (a[1]>q[1])!=(b[1]>q[1]) and q[0]<(b[0]-a[0])*(q[1]-a[1])/(b[1]-a[1])+a[0]:r=not r
    return r
def signed(P):return sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(P,P[1:]+P[:1]))/2
def clean(P,tol=.25):
    if math.dist(P[0],P[-1])<.1:P=P[:-1]
    go=True
    while go and len(P)>4:
        go=False
        for i in range(len(P)):
            a,b,c=P[i-1],P[i],P[(i+1)%len(P)];l=math.dist(a,c)
            if math.dist(a,b)<.3 or l>0 and abs((c[0]-a[0])*(b[1]-a[1])-(c[1]-a[1])*(b[0]-a[0]))/l<tol:P=P[:i]+P[i+1:];go=True;break
    return P
def obb(P):
    best=None
    for a,b in zip(P,P[1:]+P[:1]):
        l=math.dist(a,b)
        if l<1:continue
        u=((b[0]-a[0])/l,(b[1]-a[1])/l);s=[p[0]*u[0]+p[1]*u[1] for p in P];t=[-p[0]*u[1]+p[1]*u[0] for p in P]
        w,h=max(s)-min(s),max(t)-min(t)
        if not best or w*h<best[0]:best=(w*h,min(w,h),max(w,h))
    return best[1:]
F=lambda P:' '.join('%.2f %.2f'%p for p in P)
ways=[w for w in D if w['type']=='way' and w.get('geometry')]
for w in ways:w['P']=[G(p) for p in w['geometry']]
byid={w['id']:w for w in ways};out=[]
garages=[w['P'] for w in ways if w['tags'].get('landuse')=='garages']
industry=[w['P'] for w in ways if w['tags'].get('landuse')=='industrial']
# --- дороги
WID={'secondary':(8.4,2),'tertiary':(8,2),'residential':(5.6,1),'unclassified':(5.2,1),'service':(4,0),'pedestrian':(4,-1),'footway':(1.9,-1),'cycleway':(1.9,-1),'path':(1.2,-2),'steps':(2,-1),'track':(2.6,-2)}
SKIP={113994593,96630519,306141546}
names={}
for w in ways:
    k=w['tags'].get('highway')
    if k not in WID or w['id'] in SKIP:continue
    run=[]
    for p in w['P']+[None]:
        if p and inside(p) and not(p[1]<1290 and p[0]>-30):run.append(p)
        else:
            if len(run)>1:
                out.append('R|%g|%d|%s'%(*WID[k],F(run)))
                if k!='service' and w['tags'].get('name'):names.setdefault(w['tags']['name'],[]).append((run,WID[k][0]))
            run=[]
for n,L in names.items():
    run,wd=max(L,key=lambda q:sum(math.dist(a,b) for a,b in zip(q[0],q[0][1:])))
    for a,b in((run[0],run[1]),(run[-1],run[-2])):
        l=math.dist(a,b)or 1;u=((b[0]-a[0])/l,(b[1]-a[1])/l);s=min(9,l*.8)
        out.append('P|%s|%.2f %.2f %.1f'%(n,a[0]+u[0]*s+u[1]*(wd/2+1.3),a[1]+u[1]*s-u[0]*(wd/2+1.3),math.degrees(math.atan2(-u[0],-u[1]))))
# --- железная дорога
for w in ways:
    if w['tags'].get('railway')=='rail':
        run=[]
        for p in w['P']+[None]:
            if p and -1100<p[0]<320 and -900<p[1]<3900:run.append(p)
            else:
                if len(run)>1:out.append('T|'+F(run))
                run=[]
    if w['tags'].get('railway')=='platform' and -30<w['P'][0][0]<40:out.append('L|platform|'+F(clean(w['P'])))
    k=w['tags'].get('leisure')
    if k in('park','pitch') and inside(w['P'][0]) and len(w['P'])>3:
        P=clean(w['P']);P=P if signed(P)>0 else P[::-1];out.append('L|%s|%s'%(k,F(P)))
# --- вода и мосты
def clip(P):
    for k,lim,s in((0,WX-120,1),(1,Z1+160,-1),(1,WZ-60,1)):
        R=[]
        for a,b in zip(P,P[1:]+P[:1]):
            u,v=(a[k]-lim)*s,(b[k]-lim)*s
            if u>=0:R.append(a)
            if (u>=0)!=(v>=0):q=u/(u-v);R.append((a[0]+(b[0]-a[0])*q,a[1]+(b[1]-a[1])*q))
        P=R
        if len(P)<3:break
    return P
pools=[]
for w in ways:
    if w['tags'].get('natural')=='water' and w['tags'].get('water')!='wastewater' and any(north(p) for p in w['P']):
        P=clean(clip(w['P'][:-1]),.4)
        if len(P)>2:P=P if signed(P)>0 else P[::-1];pools.append(P);out.append('L|water|'+F(P))
for w in ways:
    t=w['tags'];k=t.get('waterway')
    if k in('river','stream') and not t.get('tunnel'):
        wide=13 if t.get('name') else 8 if k=='river' else 2.6;run=[]
        for p in w['P']+[None]:
            if p and WX-60<p[0]<200 and WZ-60<p[1]<Z1+100:run.append(p)
            else:
                if len(run)>1 and any(not any(pip(q,P) for P in pools) for q in run):out.append('W|%g|%s'%(wide,F(run)))
                run=[]
    if t.get('bridge') and t.get('highway') in WID and any(north(p) for p in w['P']):
        wd,kind=WID[t['highway']];out.append('G|%g|%d|%s'%(wd,kind,F(w['P'])))
# --- здания: этажность в OSM есть у немногих, остальное — оценка по размеру контура
stat={}
for w in ways:
    t=w['tags'];b=t.get('building')
    if not b or b=='roof':continue
    P=clean(w['P']);
    if len(P)<3:continue
    c=(sum(p[0] for p in P)/len(P),sum(p[1] for p in P)/len(P))
    if not inside(c):continue
    P=P if signed(P)>0 else P[::-1];A=abs(signed(P));wd,ln=obb(P);nm=t.get('name','');lv=t.get('building:levels')
    ind=any(pip(c,q) for q in industry);r=random.Random(w['id'])
    if b=='garages' or A>60 and any(pip(c,q) for q in garages) or ln/wd>4.5 and wd<9 and A>150 and not lv:k,f='garage',1
    elif b=='train_station':k,f='station',1
    elif b=='mosque':k,f='mosque',2
    elif 'Ледовый' in nm:k,f='ice',3
    elif 'Дворец культуры' in nm:k,f='culture',3
    elif 'Администрация' in nm:k,f='admin',3
    elif b=='school':k,f='school',3 if A>600 else 1
    elif b=='kindergarten':k,f='kinder',2
    elif b=='retail' or 'агнит' in nm or 'агазин' in nm or 'ссен' in nm:k,f='retail',1
    elif ind and A>150:k,f='works',2
    elif A<60:k,f='shed',1
    elif A<230:k,f='house',2 if A>150 and r.random()<.4 else 1
    elif 9<wd<19 and ln/wd>1.9:k,f='flat',(5 if c[1]<2330 and ln>34 else 3 if ln>45 else 2)
    elif A<420:k,f='old',2
    elif wd>19 and ln>60 and len(P)>5 and c[1]<2330:k,f='flat',5
    else:k,f='public',2
    if k=='works' and c[1]>3000 and A>1800:f=3
    if t.get('tourism')=='museum':k,f='museum',2
    if w['id']==353761276:nm='Хлебозавод'
    if lv and k not in('ice','culture'):
        f=int(float(lv))
        if f>=3 and k in('house','old','public'):k='flat'
    if k=='retail' and f>2:k='flat'
    stat[k]=stat.get(k,0)+1
    out.append('B|%s|%d|%s|%s'%(k,f,nm.replace('|',' '),F(P)))
# --- остановки и вывески
CAT={'pharmacy':'pharmacy','supermarket':'food','convenience':'food','bank':'bank','cafe':'cafe','bakery':'bread','alcohol':'food','florist':'flowers','mobile_phone':'phones','electronics':'phones','variety_store':'goods','furniture':'goods','tailor':'goods','outpost':'goods'}
for e in D:
    if e['type']!='node':continue
    t=e.get('tags',{});p=G(e)
    if t.get('highway')=='bus_stop' and X0<p[0]<160 and 1290<p[1]<Z1 or t.get('highway')=='bus_stop' and p[0]<-30 and inside(p):out.append('S|'+F([p]))
    k=CAT.get(t.get('shop') or t.get('amenity'))
    if k and inside(p):out.append('N|%s|%s'%(k,F([p])))
# --- кольца городских машин: едут против часовой, по правой полосе
def cat(*ids):
    R=[]
    for i in ids:
        P=byid[abs(i)]['P'][::1 if i>0 else -1];R+=P if not R else P[1:] if math.dist(R[-1],P[0])<2 else P
    return R
ring=cat(434587204,79308745,79308744);ring=ring[:-1] if math.dist(ring[0],ring[-1])<1 else ring
rc=(sum(p[0] for p in ring)/len(ring),sum(p[1] for p in ring)/len(ring))
rr=sum(math.dist(p,rc) for p in ring)/len(ring);print('ring',rc,rr,ring)
def arc(a,b):
    a0=math.atan2(a[1]-rc[1],a[0]-rc[0]);b0=math.atan2(b[1]-rc[1],b[0]-rc[0])
    while b0<=a0+.05:b0+=2*math.pi
    n=max(3,int((b0-a0)/.2));return[(rc[0]+rr*math.cos(a0+(b0-a0)*i/n),rc[1]+rr*math.sin(a0+(b0-a0)*i/n)) for i in range(n+1)]
def shift(P,d):
    R=[]
    for i,p in enumerate(P):
        a=P[max(0,i-1)];b=P[min(len(P)-1,i+1)];l=math.dist(a,b)or 1;R.append((p[0]+(b[1]-a[1])/l*d,p[1]-(b[0]-a[0])/l*d))
    return R
out_=lambda P:[p for p in P if math.dist(p,rc)>rr+7]
def part(P,a,b):
    i=min(range(len(P)),key=lambda k:math.dist(P[k],a));j=min(range(len(P)),key=lambda k:math.dist(P[k],b));return P[i:j+1] if i<=j else P[j:i+1][::-1]
def dense(P,s=6):
    R=[]
    for a,b in zip(P,P[1:]):
        n=max(1,int(math.dist(a,b)/s));R+=[(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(n)]
    return R+[P[-1]]
def loop(parts):
    P=[]
    for q in parts:P+=q
    P=dense(P+[P[0]],5)[:-1]
    for _ in range(3):P=[tuple((P[i-1][k]+2*P[i][k]+P[(i+1)%len(P)][k])/4 for k in(0,1)) for i in range(len(P))]
    return P
him=dense(out_(byid[79308741]['P']));yub=dense(out_(cat(29209884,29209885)))
west=dense(cat(-122062047,-29209374))
o=yub[::-1];A1=loop([shift(him,2),arc(him[-1],o[0]),shift(o,2),shift(west,2)])
prof=dense(out_(cat(1157634317,29214980)));sov=dense(byid[29211276]['P'][::-1]);oct_=dense(byid[29209929]['P'])
x=min(((math.dist(a,b),a) for a in sov for b in oct_))[1]
prof=part(prof,prof[0],min(prof,key=lambda p:math.dist(p,sov[0])));bur=dense(byid[79308739]['P'][::-1]);yb=[p for p in yub if p[0]>-384]
A2=loop([shift(prof,2),shift(part(sov,sov[0],x),2),shift(part(oct_,x,oct_[-1]),2),shift(bur,2),shift(yb,2),arc(yb[-1],prof[0])])
# Третье кольцо: Гассара от реки до Фомина, квартал по Трудовой, Советской и Октябрьской, обратно с разворотом у края карты
gas=dense(cat(-79498826,79498824,79498822,29208886,29208887));gas=[p for p in gas if p[0]>-1781]
E=(-1779.8,3216.8);R0=7.5
base=math.atan2(gas[4][1]-E[1],gas[4][0]-E[0])
turn=[(E[0]+R0*math.cos(base+t*math.pi/12),E[1]+R0*math.sin(base+t*math.pi/12)) for t in range(5,20)]
go=[p for p in gas if math.dist(p,E)>18]
fork=byid[79308754]['P'];slip=dense(fork);tail=dense(byid[79308748]['P'][::-1]);trud=dense(byid[29210062]['P'])
sv=dense(byid[29211276]['P']);x2=min(((math.dist(a,b),a) for a in sv for b in oct_))[1];x3=min(oct_,key=lambda p:math.dist(p,x2))
fom=dense(byid[29209295]['P'][::-1])
a_=min(go,key=lambda p:math.dist(p,slip[0]));b_=min(tail,key=lambda p:math.dist(p,slip[-1]))
f0=min(fom,key=lambda p:math.dist(p,oct_[0]))
A3=loop([turn,shift(part(go,go[0],a_),2),shift(slip,1.5),shift(part(tail,b_,tail[-1]),2),shift(trud,2),shift(part(sv,sv[0],x2),2),shift(part(oct_,x3,oct_[0]),2),shift(part(fom,f0,fom[-1]),2),shift(go[::-1],2)])
out.append('E|%.2f %.2f 11.5'%E)
for q in(A1,A2,A3):out.append('C|'+F(q));print('loop',len(q),round(sum(math.dist(a,b) for a,b in zip(q,q[1:]))),'maxstep',round(max(math.dist(a,b) for a,b in zip(q,q[1:]+q[:1])),1))
out.append('O|%.2f %.2f %.2f'%(rc[0],rc[1],rr))
open(HERE+'/../asstra/Assets/Highway/Editor/Town.txt','w').write('\n'.join(out))
print(stat,{k:sum(l[0]==k for l in out) for k in 'RPTLBSNCOWGE'},len('\n'.join(out)))
