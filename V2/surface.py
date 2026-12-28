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
