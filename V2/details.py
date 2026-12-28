# sweep trims and hard-surface parts, skinned to the same chains
for k,col in enumerate([(0.025,.025,.031),(.18,.16,.14),(.042,.041,.047),(.008,.008,.009),(.38,.34,.28)]):
 atlas[1840:2020,30+k*200:180+k*200,:3]=col
def trim(points,radius,chain,shade=0,n=8):
 start=len(V)
 uv=((100+shade*200)/2048,.94)
 pts=[Vector(p) for p in points]
 normal=None
 for i,q in enumerate(pts):
  tang=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  if normal is None:normal=tang.orthogonal().normalized()
  normal=(normal-tang*tang.dot(normal)).normalized()
  bit=tang.cross(normal)
  for j in range(n):
   x,y,h=q+radius*(normal*cos(j*tau/n)+bit*sin(j*tau/n))
   V.append(pos(x,y,h));W.append(weights(h,chain))
   if i:
    a=start+(i-1)*n+j;b0=start+(i-1)*n+(j+1)%n
    F.append([a,a+n,b0+n,b0]);U.append([uv]*4)
 for i in [0,len(pts)-1]:
  F.append([start+n*i+j for j in (range(n) if not i else reversed(range(n)))]);U.append([uv]*n)
# stand collar, ribbed edges and zipper pulls
for s,L in [(1,'Left'),(-1,'Right')]:
 pathC=[(s*x,y,h) for x,y,h in [(0,54,148),(24,51,148),(42,34,149),(51,12,151),(52,-14,154),(47,-37,163),(49,-54,185),(59,-70,215),(64,-81,256),(69,-87,303),(76,-90,354),(79,-88,392),(79,-79,431),(77,-71,465)]]
 trim(pathC,2.4,body,0)
 trim([(x+s*2,y-1,h) for x,y,h in pathC[5:]],.86,body,1,6)
 trim([(s*77,-73,459),(s*77,-74,469),(s*77,-75,476),(s*73,-75,476),(s*73,-74,465),(s*77,-73,459)],1.15,body,1)
 # sole piping and laces
 foot=[(L+'Foot',0,0)]
 trim([(s*(80+45*copysign(abs(sin(j*tau/36))**.78,sin(j*tau/36))),-31-79*copysign(abs(cos(j*tau/36))**.84,cos(j*tau/36)),846) for j in range(37)],1.38,foot,3)
 for j in range(4):
  h=808+j*3.5;y=-54-j*9
  trim([(s*61,y+5,h+3),(s*79,y-3,h),(s*97,y+4,h+5)],1.6,foot,2)


# Curved high back collar with a rolled edge
for s in (-1,1):
 points=[]
 start=len(V)
 for i in range(23):
  a=i*pi/25
  x=50*sin(a)*s;y=54*cos(a)+3;h=133+28*(1-cos(a))
  points.append((x,y,h))
  for j in range(4):
   scale=[.89,1,1.06,1.17][j]
   V.append(pos(x*scale,y*scale,h+[4,0,8,33][j]));W.append({'Chest':1})
   if i and j:
    idx=len(V)-1
    F.append([idx-5,idx-1,idx,idx-4][::s]);U.append([(.05,.94)]*4)
 trim(points,1.85,body,2)
