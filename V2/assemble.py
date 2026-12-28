s=open("Legacy/hero.py").read().replace("path=root+'asstra/Assets/MendeleevHero/'","path=root+'Legacy/'\nroot+='V2/'")
s=s[:s.index('def tube')]+open('V2/surface.py').read()+'''
def tube(rows,chain,mode='',s=1,N=32):
 mode=mode or {147:'body',428:'hip',116:'neck',76:'ear',171:'sleeve',433:'hand',447:'leg',786:'shoe'}.get(rows[0][0],'finger')
 if mode=='head':
  N=84
  data=np.asarray(rows)
  levels=sorted(set([q[0] for q in rows]+list(range(69,137,2))))
  rows=[[np.interp(h,data[:,0],data[:,i]) for i in range(9)] for h in levels]
 if mode in ('body','sleeve','leg','shoe'):
  data=np.asarray(rows)
  step=3 if mode=='shoe' else 9
  levels=sorted(set([q[0] for q in rows]+list(range(rows[0][0],rows[-1][0],step))))
  rows=[[np.interp(h,data[:,0],data[:,i]) for i in range(9)] for h in levels]
 bake(mode,rows)
 start=len(V)
 for h,x,y,r,a,f,w,g,l in rows:
  for j in range(N):
   angle=tau*j/N
   u=sin(angle);v=-cos(angle)
   X=x+r*u;Y=y+a*v;H=h
   if mode=='head':
    def bump(cx,cy,rx,ry):return exp(-((abs(X)-cx)/rx)**2-((h-cy)/ry)**2)
    if v<0:
     k=abs(X)-16
     # brow ridge, orbital cavity, eyelids and cheek pads
     Y+=3.5*bump(16,84,12,8)-2.4*bump(17,75,15,5)-3.6*bump(23,99,15,11)
     Y-=2.2*bump(16,85,7,3.8)+1.3*bump(16,81,9,2)+.75*bump(16,89,9,2)
     # bridge, alae, tip and nostril recesses
     Y-=5*bump(0,92,5,14)+10*bump(0,101,6.5,5.6)+4*bump(6,103,4,3.4)
     Y+=2*bump(5,105,2,1.6)
     Y-=1.3*bump(3,111,3,5)+2.5*bump(0,117,12,2.4)+2*bump(0,122,11,2.8)
     Y+=1.35*bump(0,120,13,1.3)+1.2*bump(0,128,8,3)
     Y-=3*bump(0,136,15,7)
     Y+=1.4*bump(14,120,3,5)
    X*=.921;Y*=.93
    if h>112:H-=(h-112)*.23*(1+v)*.69
   elif mode=="neck":
    X*=1.06;Y+=4
   elif mode=="body":
    # padded front panels with raised edges framing the inner sweatshirt
    seam=abs(X)-(48+min(1,max(0,(h-165)/220))*30)
    if v<0:
     Y-=exp(-(seam/6)**2)*6+3*exp(-(X/3)**2)
     Y+=max(0,min(1,-seam/6))*4
    if v>0 or seam>0:
     d=1.4*sin(.233*h+sin(angle*5))+.9*cos(26*angle)
     X+=d*u;Y+=v*d
    H+=max(0,h-410)*.17*(abs(u)-.5)
   elif mode=='sleeve':
    d=sin(.28*h+2*sin(3*angle))*(.7+2*exp(-((h-342)/53)**2))+.55*cos(10*angle)
    X+=u*d;Y+=v*d
   elif mode=='leg':
    d=sin(h*.24+2*cos(angle*2))*(2.3*exp(-((h-640)/31)**2)+2.4*exp(-((h-775)/24)**2))
    X+=u*d;Y+=v*d
   elif mode=='shoe':
    X=x+r*copysign(abs(u)**.78,u);Y=y+a*copysign(abs(v)**.84,v)
    H-=max(0,h-845)*.28*max(0,-v)**5
   elif mode=='ear':
    X+=1.35*exp(-((h-84)/6)**2)*abs(v)
   V.append(pos(X*s,Y,H));W.append(weights(h,chain))
 def face(inds):
  uv=[]
  for i,j in inds:
   a=(j/N+.5)%1
   if j==N//2 and inds[0][1]<N//2:a=1
   uv.append(uvpoint(mode,a,rows[i][0],rows))
  F.append([start+i*N+j%N for i,j in inds][::s]);U.append(uv[::s])
 for i in range(len(rows)-1):
  for j in range(N):face([(i,j),(i+1,j),(i+1,j+1),(i,j+1)])
 for i in [0,len(rows)-1]:face([(i,j) for j in (range(N) if not i else reversed(range(N)))])
'''+s[s.index('def central'):]
s=s.replace("m=b.data.meshes.new",open("V2/details.py").read()+"\nfinish()\nm=b.data.meshes.new").replace("filepath=path+'Hero.fbx'","filepath=root+'Hero.fbx'").replace("img.pack();b.ops.wm.save_as_mainfile","img.pack();rig.pose_position='REST';b.ops.wm.save_as_mainfile")
s=s.replace("cam.data.ortho_scale=2.05","cam.data.ortho_scale=1.99").replace("sh.light='FLAT'","sh.light='STUDIO';sh.show_specular_highlight=False")
s+="""
cam.data.ortho_scale=.435;sc.render.resolution_x=420;sc.render.resolution_y=450
for i,v in enumerate([0,.60,1.55]):
 cam.location=(4*sin(v),-4*cos(v),1.64);cam.rotation_euler=(pi/2,0,v)
 sc.render.filepath=root+'head'+str(i)+'.png';b.ops.render.render(write_still=True)
"""
open('build_v2.py','w').write(s)
