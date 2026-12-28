import bpy as b, math, os
from math import *
from mathutils import Vector
b.ops.wm.read_factory_settings(use_empty=True)
root=os.getcwd()+'/'
path=root+'Legacy/'
root+='V2/'
img=b.data.images.load(path+'Hero.png')
mat=b.data.materials.new('Hero')
mat.use_nodes=True
t=mat.node_tree.nodes.new('ShaderNodeTexImage');t.image=img
p=mat.node_tree.nodes.get('Principled BSDF')
mat.node_tree.links.new(t.outputs[0],p.inputs['Base Color']);p.inputs['Roughness'].default_value=.63
import numpy as np
pixels=np.empty(1774*887*4,dtype=np.float32);img.pixels.foreach_get(pixels);pixels=pixels.reshape(887,1774,4)
V=[];F=[];U=[];W=[]
def pos(x,y,h):return (x*.00216,y*.00216,(858-h)*.00216)
def weights(h,chain):
 for i,(name,c,d) in enumerate(chain[:-1]):
  if h<c+d:
   k=max(0,(h-c+d)/(2*d))
   return {name:1-k,chain[i+1][0]:k}
 return {chain[-1][0]:1}
# Bake cylindrical UV islands by projecting the turnaround at the actual mesh coordinates.
atlas=np.ones((2048,2048,4),dtype=np.float32)
atlas[:,:,:3]=.028
tiles={
'head':(12,12,1000,422),'neck':(1040,12,480,240),'ear':(1550,12,230,210),
'body':(12,460,1240,520),'sleeve':(1275,460,750,520),
'leg':(12,1008,850,790),'shoe':(885,1008,710,260),'hip':(885,1300,1100,210),
'hand':(1620,1008,390,260),'finger':(910,1560,305,240)}
baked=set()
def uvpoint(mode,turn,h,rows):
 x,y,w,d=tiles[mode]
 return ((x+turn*w)/2048,(y+(rows[-1][0]-h)/(rows[-1][0]-rows[0][0])*d)/2048)
def bake(mode,rows):
 if mode in baked:return
 baked.add(mode)
 x,y,w,d=tiles[mode]
 v,u=np.mgrid[0:d,0:w]
 angle=(u+.5)/w*2*pi-pi
 h=rows[-1][0]-(v+.5)/d*(rows[-1][0]-rows[0][0])
 def interp(i):return np.interp(h,[q[0] for q in rows],[q[i] for q in rows])
 sn=np.sin(angle);cs=np.cos(angle)
 X=sn*interp(3);Y=interp(2)-cs*interp(4)
 def sat(z):return np.clip(z,0,1)
 def smooth(z):
  t=sat(z);return t*t*(3-2*t)
 def blend(a,b,k):return a+(b-a)*k[:,:,None]
 def sample(tx,ty):
  tx=tx+np.zeros_like(h)-.5;ty=886.5-ty+np.zeros_like(h)
  ix=tx.astype(int);iy=ty.astype(int)
  def get(k):return blend(pixels[iy+k,ix,:3],pixels[iy+k,ix+1,:3],tx-ix)
  return get(0)+(get(1)-get(0))*(ty-iy)[:,:,None]
 if mode=='head':
  top=np.maximum(h,31)
  fr=sample(225+sn*interp(6)*.885,top)
  side=sample(918+Y*.74+np.maximum(0,72-h)*.15-4*smooth((h-104)/24),np.minimum(top,119))
  rear=sample(1262-X*.77,np.minimum(top,124))
  c=blend(blend(rear,side,smooth((cs+.84)/.64)),fr,smooth((cs-.33)/.39))
  # wrap hairline down the temples, retain the painted forehead
  c=blend(c,sample(923+Y*.44,45+sn*4),smooth((45-h)/19)*.55)
 elif mode=='neck':
  c=blend(sample(909-12*cs,117+sn*4),sample(225+sn*27,145+sat((h-140)/26)*16),smooth((cs-.34)/.48))
 elif mode=='ear':c=sample(925-cs*interp(4)*.8,89+(h-91)*.83)
 elif mode=='body':
  front=sample(222+sn*interp(6)*.99,h)
  back=sample(1261-X*.92,np.minimum(h,450))
  c=blend(back,front,smooth((cs+.36)/.72))
 elif mode=='sleeve':
  fx=np.interp(h,[171,200,240,285,322,390,414,439],[314,339,354,366,378,392,396,394])
  fr=sample(fx+sn*interp(3)*.47,np.maximum(h,184))
  rear=sample(1261+interp(1)+sn*interp(3)*.39,np.maximum(h,188))
  side=sample(np.interp(h,[171,210,320,406,439],[966,960,963,947,940])-cs*15,np.maximum(h,192))
  c=blend(blend(rear,side,smooth((cs+.63)/.54)),fr,smooth((cs-.03)/.6))
 elif mode=='leg':
  fy=np.maximum(h,471)
  fr=sample(221+interp(1)+X*.77,fy)
  rear=sample(1261+interp(1)+X*.71,fy)
  side=sample(932+Y*.61,fy)
  c=blend(blend(rear,side,smooth((cs+.69)/.65)),fr,smooth((cs+.04)/.7))
 elif mode=='hip':c=blend(sample(1261-X*.75,np.clip(h,458,498)),sample(224+X*.8,np.clip(h,471,500)),smooth(cs+.5))
 elif mode=='shoe':
  foot=sample(915+Y*.74,np.clip(h,824,853))
  c=blend(foot,sample(301+X*.73,np.clip(h,807,850)),smooth((cs-.4)/.5))
  c=blend(c,sample(1261+75+X*.6,np.clip(h,805,849)),smooth((-cs-.4)/.5))
 elif mode=='hand':c=sample(399+sn*10,np.clip(h,444,473))
 else:c=sample(402+sn*3,463+6*cs)
 # shade the underside of the jaw, folds and hand creases
 if mode=='head':c*=1-.23*smooth((h-135)/18)[:,:,None]
 if mode=='finger':c*=.8+.2*np.cos(angle[:,:,None])
 atlas[y-8:y+d+8,x-8:x+w+8,:3]=np.pad(c,((8,8),(8,8),(0,0)),mode='edge')
def finish():
 global img
 img=b.data.images.new('Hero',width=2048,height=2048,alpha=False)
 img.pixels.foreach_set(atlas.ravel());img.update();img.filepath_raw=root+'Hero.png';img.file_format='PNG';img.save()
 t.image=img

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
def central(rows,chain,mode=''):
 tube([(h,0,y,r,a,216,w,1261,min(w,r*.93)) for h,y,r,a,w in rows],chain,mode,N=64)
body=[('Chest',334,55),('Spine',413,35),('Hips',0,0)]
central([(147,3,51,48,46),(159,3,79,65,66),(178,4,110,77,95),(202,3,121,84,105),(240,1,122,91,108),(283,-2,120,96,111),(330,-6,122,100,114),(373,-8,126,104,117),(408,-8,124,102,115),(440,-5,121,94,115),(455,-3,120,90,114),(467,-2,117,87,110),(470,0,107,82,102)],body)
central([(428,0,102,79,94),(470,0,107,81,96),(491,2,101,75,91),(510,2,78,60,72),(519,2,39,37,32)],[('Hips',0,0)])
central([(116,0,37,39,32),(151,1,39,42,35),(186,0,48,46,43)],[('Head',139,12),('Neck',166,12),('Chest',0,0)])
head=[('Head',0,0)]
central([(25,0,8,10,6),(29,1,23,28,21),(37,2,35,42,32),(48,2,43,51,40),(62,1,48,56,45),(74,0,49,57,46),(81,0,49,57,46),(86,0,49,57,46),(90,0,50,57,47),(96,0,51,57,48),(103,0,51,57,48),(108,0,51,56,48),(114,-2,50,55,47),(121,-4,48,54,45),(129,-7,46,51,43),(139,-12,40,45,38),(147,-19,32,36,30),(153,-22,23,26,21),(156,-23,12,14,10)],head,'head')
bones={}
def bone(n,A,B,parent=None):bones[n]=(pos(*A),pos(*B),parent)
bone('Hips',(0,0,475),(0,0,413));bone('Spine',(0,0,413),(0,0,334),'Hips');bone('Chest',(0,0,334),(0,0,166),'Spine');bone('Neck',(0,0,166),(0,0,139),'Chest');bone('Head',(0,0,139),(0,0,30),'Neck')
for s,L in [(1,'Left'),(-1,'Right')]:
 def limb(n,A,B,parent):bone(L+n,(s*A[0],*A[1:]),(s*B[0],*B[1:]),parent if parent in ['Hips','Chest'] else L+parent)
 limb('Shoulder',(32,0,183),(116,0,199),'Chest');limb('UpperArm',(116,0,199),(152,4,322),'Shoulder');limb('LowerArm',(152,4,322),(180,-12,439),'UpperArm');limb('Hand',(180,-12,439),(181,-18,505),'LowerArm')
 limb('UpperLeg',(52,0,475),(64,-5,636),'Hips');limb('LowerLeg',(64,-5,636),(75,0,799),'UpperLeg');limb('Foot',(75,0,799),(75,-77,837),'LowerLeg')
 arm=[(L+"Shoulder",185,23),(L+'UpperArm',322,34),(L+'LowerArm',439,14),(L+'Hand',0,0)]
 leg=[('Hips',480,31),(L+'UpperLeg',636,38),(L+'LowerLeg',799,21),(L+'Foot',0,0)]
 def part(rows,ch,N=28):
  tube([(h,x,y,r,a,216+s*fx,w,1261-s*bx,bw) for h,x,y,r,a,fx,w,bx,bw in rows],ch,s=s,N=N)
 part([(76,44,9,3,5,45,2,45,2),(82,46,9,5,10,48,4,48,3),(96,46,8,4,9,48,4,48,3),(105,44,6,3,5,46,2,46,2)],head,16)
 part([(171,108,0,12,19,106,9,105,9),(180,113,0,28,37,112,21,113,21),(201,119,0,39,49,119,32,119,32),(242,132,2,38,45,134,30,132,30),(285,144,4,34,39,144,27,144,27),(321,152,4,34,37,152,28,152,28),(335,156,2,31,36,156,26,156,26),(351,161,-1,33,36,161,27,161,27),(394,173,-8,29,31,173,25,173,25),(413,178,-10,27,29,178,22,178,22),(418,178,-10,22,24,178,19,178,19),(439,180,-12,21,23,180,18,180,18)],arm)
 part([(433,180,-12,16,18,180,14,180,14),(450,181,-14,19,23,181,16,181,16),(470,182,-16,19,24,182,16,182,16),(479,181,-17,16,21,183,13,183,12)],arm)
 for k in range(5):
  x=165 if k==4 else 179+4*sin(k);y=-38 if k==4 else -32+k*11;end=[502,508,505,497,482][k]
  part([(h,x+dx,y,r,r,184,4,184,4) for h,dx,r in [(452 if k==4 else 469,0,6),(end-10,-3,6),(end-3,-7,5),(end,-8,2)]],arm,12)
 part([(447,52,0,49,68,53,43,53,43),(476,53,0,57,81,54,48,54,48),(505,54,0,56,78,55,49,55,49),(546,57,-2,52,68,57,46,57,46),(590,61,-4,46,55,61,40,61,40),(621,63,-5,43,49,63,38,63,38),(638,64,-5,44,48,64,38,64,38),(654,65,-3,41,46,65,36,65,36),(691,68,2,43,48,68,38,68,38),(747,72,2,37,41,72,31,72,31),(773,74,0,36,38,74,31,74,31),(790,75,0,39,40,75,32,75,32),(805,75,0,36,38,75,31,75,31)],leg)
 part([(786,75,0,30,34,75,25,75,25),(806,75,-5,36,47,77,30,77,30),(819,78,-21,39,65,80,33,80,33),(829,80,-30,42,76,83,35,83,35),(844,80,-31,44,78,83,38,83,38),(849,80,-31,45,79,83,38,83,38),(858,80,-31,44,78,83,34,83,34)],leg)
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

finish()
m=b.data.meshes.new('HeroMesh');m.from_pydata(V,[],F);m.update()
o=b.data.objects.new('HeroMesh',m);sc=b.context.scene;sc.collection.objects.link(o);m.materials.append(mat)
uv=m.uv_layers.new()
for poly,coords in zip(m.polygons,U):
 poly.use_smooth=len(coords)==4
 for i,c in zip(poly.loop_indices,coords):uv.data[i].uv=c
rig=b.data.armatures.new('HeroRig');a=b.data.objects.new('HeroRig',rig);sc.collection.objects.link(a);b.context.view_layer.objects.active=a;a.select_set(True)
b.ops.object.mode_set(mode='EDIT')
for n,(A,B,parent) in bones.items():
 q=rig.edit_bones.new(n);q.head=A;q.tail=B
 if parent:q.parent=rig.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
for n in bones:
 g=o.vertex_groups.new(name=n)
 for i,w in enumerate(W):
  if w.get(n,0)>0:g.add([i],w[n],'REPLACE')
o.parent=a;o.modifiers.new('Skin','ARMATURE').object=a
sc.render.fps=30;sc.frame_start=1;sc.frame_end=31
for frame in range(1,32,2):
 t=tau*(frame-1)/30
 for n,q in a.pose.bones.items():
  v=t+(pi if n.startswith('Left') else 0)
  angle=0
  if 'UpperLeg' in n:angle=-23*cos(v)-4
  if 'LowerLeg' in n:angle=8+46*max(0,-sin(v))**2
  if 'Foot' in n:angle=13*cos(v)-7
  if 'UpperArm' in n:angle=19*cos(v)
  if 'LowerArm' in n:angle=-15+6*cos(v)
  q.rotation_mode='QUATERNION';axis=q.bone.matrix_local.to_3x3().inverted()@Vector((1,0,0))
  from mathutils import Quaternion
  q.rotation_quaternion=Quaternion(axis,radians(angle));q.keyframe_insert('rotation_quaternion',frame=frame)
  if n=='Hips':
   q.location=(.018*sin(t),-.017*cos(2*t),0);q.keyframe_insert('location',frame=frame)
a.animation_data.action.name='Walk';sc.frame_set(1)
o.select_set(True)
b.ops.export_scene.fbx(filepath=root+'Hero.fbx',use_selection=True,add_leaf_bones=False,bake_anim_simplify_factor=0,path_mode='STRIP',apply_scale_options='FBX_SCALE_UNITS')
b.ops.export_scene.gltf(filepath=root+'Hero.glb',export_format='GLB',export_image_format='AUTO')
img.pack();rig.pose_position='REST';b.ops.wm.save_as_mainfile(filepath=root+'Hero.blend')
rig.pose_position="REST";sc.frame_set(1)
sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading;sh.color_type='TEXTURE';sh.light='STUDIO';sh.show_specular_highlight=False;sc.view_settings.view_transform='Standard'
cam=b.data.objects.new('Camera',b.data.cameras.new('Camera'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=1.99;sc.render.resolution_x=370;sc.render.resolution_y=680
for i,v in enumerate([0,1.2,pi]):
 cam.location=(4*sin(v),-4*cos(v),.9);cam.rotation_euler=(pi/2,0,v)
 sc.render.filepath=root+str(i)+'.png';b.ops.render.render(write_still=True)

cam.data.ortho_scale=.435;sc.render.resolution_x=420;sc.render.resolution_y=450
for i,v in enumerate([0,.60,1.55]):
 cam.location=(4*sin(v),-4*cos(v),1.64);cam.rotation_euler=(pi/2,0,v)
 sc.render.filepath=root+'head'+str(i)+'.png';b.ops.render.render(write_still=True)
