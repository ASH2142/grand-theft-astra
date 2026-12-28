using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Globalization;
using V=UnityEngine.Vector3;
using V2=UnityEngine.Vector2;
using R=UnityEngine.Random;

// Менделеевск по контурам OpenStreetMap. Town.txt готовит Street/town.py.
// Streets and footprints are real. Heights are mostly estimated from the size of a footprint.
public static partial class Entrance {
 class House{public string kind,name;public int floors;public List<V2> p;public V2 min,max,mid;public float height;}
 class Road{public float width;public int kind;public List<V2> p;}
 static readonly List<House> houses=new();
 static readonly List<Road> roads=new();
 static readonly List<(string kind,List<V2> p)> lots=new();
 static readonly List<List<V2>> rails=new(),loops=new();
 static readonly List<V2> stops=new();
 static readonly List<(string kind,V2 p)> shops=new();
 static readonly List<(string name,V p)> plates=new();
 static readonly List<(V2 p,V2 dir)> porches=new();
 static V ring;

 static void ReadTown(){
  houses.Clear();roads.Clear();lots.Clear();rails.Clear();loops.Clear();stops.Clear();shops.Clear();plates.Clear();porches.Clear();waters.Clear();bridges.Clear();
  float N(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
  List<V2> L(string s){var q=s.Split(' ');var r=new List<V2>();for(int i=0;i+1<q.Length;i+=2)r.Add(new V2(N(q[i]),N(q[i+1])));return r;}
  foreach(var line in System.IO.File.ReadAllLines(Dir+"Editor/Town.txt")){
   var f=line.Split('|');
   switch(f[0]){
    case "R":var road=new Road{width=N(f[1]),kind=int.Parse(f[2]),p=L(f[3])};roads.Add(road);for(int i=1;i<road.p.Count;i++)ways.Add((road.p[i-1],road.p[i],road.width));break;
    case "T":rails.Add(L(f[1]));for(int i=1;i<rails[^1].Count;i++)ways.Add((rails[^1][i-1],rails[^1][i],5));break;
    case "L":lots.Add((f[1],L(f[2])));break;
    case "S":stops.Add(L(f[1])[0]);break;
    case "N":shops.Add((f[1],L(f[2])[0]));break;
    case "C":loops.Add(L(f[1]));break;
    case "P":var a=f[2].Split(' ');plates.Add((f[1],P(N(a[0]),N(a[2]),N(a[1]))));break;
    case "W":waters.Add((L(f[2]),N(f[1])));for(int i=1;i<waters[^1].p.Count;i++)ways.Add((waters[^1].p[i-1],waters[^1].p[i],waters[^1].w));break;
    case "G":bridges.Add((L(f[3]),N(f[1]),int.Parse(f[2])));break;
    case "E":var e=f[1].Split(' ');turn=P(N(e[0]),N(e[2]),N(e[1]));break;
    case "O":var o=f[1].Split(' ');ring=P(N(o[0]),N(o[2]),N(o[1]));break;
    case "B":
     var h=new House{kind=f[1],floors=int.Parse(f[2]),name=f[3],p=L(f[4])};h.min=h.max=h.p[0];
     foreach(var p in h.p){h.min=V2.Min(h.min,p);h.max=V2.Max(h.max,p);h.mid+=p/h.p.Count;}
     houses.Add(h);break;
   }
  }
 }
 static bool Inside(List<V2> p,V2 q){
  bool r=false;
  for(int i=0,j=p.Count-1;i<p.Count;j=i++)if((p[i].y>q.y)!=(p[j].y>q.y)&&q.x<(p[j].x-p[i].x)*(q.y-p[i].y)/(p[j].y-p[i].y)+p[i].x)r=!r;
  return r;
 }
 static V2 Near(V2 a,V2 b,V2 q){var d=b-a;return a+d*Mathf.Clamp01(V2.Dot(q-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));}
 static float Edge(List<V2> p,V2 q){float r=1e9f;for(int i=0,j=p.Count-1;i<p.Count;j=i++)r=Mathf.Min(r,(Near(p[j],p[i],q)-q).magnitude);return r;}
 // Nearest road of the wanted kinds: distance to its edge, the point and its direction.
 static float RoadAt(V2 q,int from,int to,out V2 point,out V2 dir,out Road best,Road skip=null){
  float r=1e9f;point=dir=default;best=null;
  foreach(var w in roads){
   if(w.kind<from||w.kind>to||w==skip)continue;
   for(int i=1;i<w.p.Count;i++){var n=Near(w.p[i-1],w.p[i],q);float d=(n-q).magnitude-w.width/2;if(d<r){r=d;point=n;dir=(w.p[i]-w.p[i-1]).normalized;best=w;}}
  }
  return r;
 }
 static V Up(V2 p,float y=0)=>new V(p.x,y,p.y);
 static float Yaw(V2 d)=>Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
 static void Quad(Chunk c,V a,V b,V d,V e,V n){
  if(V.Dot(V.Cross(b-a,d-a),n)<0)(b,e)=(e,b);
  int k=c.v.Count;c.v.Add(a);c.v.Add(b);c.v.Add(d);c.v.Add(e);
  for(int i=0;i<4;i++){c.n.Add(n);c.c.Add(tint);}
  c.i.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
 }
 static void Hull(Chunk c,V2 a,V2 b,float y0,float y1,V2 n){
  int k=c.w.Count;c.w.Add(Up(a,y0));c.w.Add(Up(b,y0));c.w.Add(Up(b,y1));c.w.Add(Up(a,y1));
  bool ok=V.Dot(V.Cross(c.w[k+1]-c.w[k],c.w[k+2]-c.w[k]),Up(n))>0;
  c.t.AddRange(ok?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
 }
 static void Fill(Chunk c,List<V2> poly,float y,int rgb,float grain,bool solid=false){
  Ink(rgb,grain);var left=new List<int>();for(int i=0;i<poly.Count;i++)left.Add(i);
  int k=c.v.Count,w=c.w.Count,guard=0;
  foreach(var p in poly){c.v.Add(Up(p,y));c.n.Add(V.up);c.c.Add(tint);if(solid)c.w.Add(Up(p,y));}
  float X(V2 a,V2 b,V2 d)=>(b.x-a.x)*(d.y-a.y)-(b.y-a.y)*(d.x-a.x);
  while(left.Count>2&&guard++<500){
   bool cut=false;
   for(int i=0;i<left.Count;i++){
    int a=left[(i+left.Count-1)%left.Count],b=left[i],d=left[(i+1)%left.Count];
    if(X(poly[a],poly[b],poly[d])<=0&&guard<400)continue;
    bool ear=true;
    foreach(int j in left)if(j!=a&&j!=b&&j!=d&&X(poly[a],poly[b],poly[j])>=0&&X(poly[b],poly[d],poly[j])>=0&&X(poly[d],poly[a],poly[j])>=0){ear=false;break;}
    if(!ear)continue;
    c.i.AddRange(new[]{k+a,k+d,k+b});if(solid)c.t.AddRange(new[]{w+a,w+d,w+b});
    left.RemoveAt(i);cut=true;break;
   }
   if(!cut)break;
  }
 }
 // Flat ribbon with rounded joints.
 static void Ribbon(List<V2> p,float w,int rgb,float y,float grain=.54f,bool joints=true,int tier=0){
  for(int i=1;i<p.Count;i++){
   V2 a=p[i-1],b=p[i];float len=(b-a).magnitude;if(len<.05f)continue;
   var d=(b-a)/len;var s=new V2(d.y,-d.x)*w/2;int n=Mathf.CeilToInt(len/60);
   for(int k=0;k<n;k++){
    V2 u=a+d*len*k/n,v=a+d*len*(k+1)/n;var c=At((u.x+v.x)/2,(u.y+v.y)/2,tier);
    Ink(rgb,grain);Quad(c,Up(u-s,y),Up(u+s,y),Up(v+s,y),Up(v-s,y),V.up);
   }
   if(joints&&(i==1||i==p.Count-1||V2.Angle(d,p[Mathf.Min(i+1,p.Count-1)]-b)>4)){
    foreach(var o in i==1?new[]{a,b}:new[]{b}){
     var c=At(o.x,o.y,tier);int k=c.v.Count;Ink(rgb,grain);
     for(int j=0;j<8;j++){float t=j*Mathf.PI/4;c.v.Add(Up(o+new V2(Mathf.Cos(t),Mathf.Sin(t))*w/2,y));c.n.Add(V.up);c.c.Add(tint);}
     for(int j=1;j<7;j++)c.i.AddRange(new[]{k,k+j+1,k+j});
    }
   }
  }
 }
 static IEnumerable<(V2 p,V2 d)> Walk(List<V2> p,float step,float start=0){
  float left=start;
  for(int i=1;i<p.Count;i++){
   var d=p[i]-p[i-1];float len=d.magnitude;if(len<.01f)continue;d/=len;
   while(left<len){yield return(p[i-1]+d*left,d);left+=step;}
   left-=len;
  }
 }
 static V2 Side(V2 d)=>new V2(d.y,-d.x);
 static bool OnRoad(V2 q,Road self,float pad){
  foreach(var w in roads){
   if(w==self||w.kind<0)continue;
   for(int i=1;i<w.p.Count;i++)if((Near(w.p[i-1],w.p[i],q)-q).magnitude<w.width/2+pad)return true;
  }
  return false;
 }
 static void Zebra(V2 at,V2 d,float width){
  var s=Side(d);int n=Mathf.FloorToInt((width-.4f)/.95f);
  for(int i=0;i<n;i++){var o=at+s*((i-(n-1)/2f)*.95f);Ribbon(new List<V2>{o-d*1.6f,o+d*1.6f},.48f,0xe6dac4,.044f,.3f,false,1);}
 }
 static void TownGround(){
  foreach(var l in lots){
   if(l.kind=="water")continue;
   if(l.kind=="platform"){
    var c=At(l.p[0].x,l.p[0].y);Fill(c,l.p,.28f,0x9a9186,.4f,true);
    for(int i=0;i<l.p.Count;i++){V2 a=l.p[i],b=l.p[(i+1)%l.p.Count];var n=Side((b-a).normalized);Ink(0xd8cfbd,.2f);Quad(c,Up(a),Up(b),Up(b,.28f),Up(a,.28f),Up(n));Hull(c,a,b,0,.28f,n);}
   }else Fill(At(l.p[0].x,l.p[0].y),l.p,.008f,l.kind=="park"?0x5f7a38:0x9b8358,.7f);
  }
  foreach(var r in rails){
   Ribbon(r,4.6f,0x6b625d,.01f,.6f);
   foreach(var q in Walk(r,1.1f))if(q.p.y>-360&&q.p.y<3900&&q.p.x>-1060){var s=Side(q.d);Ribbon(new List<V2>{q.p-s*1.3f,q.p+s*1.3f},.24f,0x423935,.03f,.4f,false,2);}
   foreach(int s in new[]{-1,1}){
    var line=new List<V2>();for(int i=0;i<r.Count;i++)line.Add(r[i]+Side((r[Mathf.Min(i+1,r.Count-1)]-r[Mathf.Max(i-1,0)]).normalized)*s*.76f);
    Ribbon(line,.11f,0xaaa6a0,.052f,.05f,false,1);
   }
  }
  roads.Sort((a,b)=>a.kind.CompareTo(b.kind));
  foreach(var r in roads){
   if(r.kind==-2)Ribbon(r.p,r.width,0xa08c68,.012f);
   else if(r.kind==-1)Ribbon(r.p,r.width,0x948b81,.016f,.4f);
   else Ribbon(r.p,r.width,r.kind==0?0x6f6864:r.kind==1?0x696161:0x625a5b,r.kind==0?.022f:r.kind==1?.028f:.034f);
  }
  foreach(var r in roads){
   if(r.kind<1)continue;
   foreach(int s in new[]{-1,1}){
    V2 last=default;bool has=false;
    foreach(var q in Walk(r.p,5)){
     var e=q.p+Side(q.d)*s*(r.width/2+.1f);bool ok=!OnRoad(e,r,.35f);
     if(ok&&has&&(e-last).magnitude<8)Ribbon(new List<V2>{last,e},.2f,0xb8ad9d,.05f,.3f,false,1);
     last=e;has=ok;
    }
   }
   if(r.kind==2)foreach(var q in Walk(r.p,8,4))if((q.p-new V2(ring.x,ring.z)).magnitude>ring.y+4)Ribbon(new List<V2>{q.p-q.d*1.5f,q.p+q.d*1.5f},.13f,0xe6dac4,.042f,.3f,false,1);
  }
  // Roundabout by the station.
  var centre=new List<V2>();for(int i=0;i<16;i++)centre.Add(new V2(ring.x,ring.z)+new V2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*(ring.y-6));
  Fill(At(ring.x,ring.z),centre,.04f,0x5f7a38,.7f);
  Put("FlowerBed",ring.x,ring.z,0,1.25f);for(int i=0;i<5;i++)Put("Spruce",ring.x+9*Mathf.Cos(i*1.257f),ring.z+9*Mathf.Sin(i*1.257f),i*50,.62f);
  taken.Add(P(ring.x,ring.z,ring.y+4));
 }
 static readonly int[] panel={0xc4b9a9,0xc19578,0xb3ada3,0xc6b7a2,0xb7a68c,0xa9a49e},brick={0xb67854,0xc5ab88,0xd4c7b2,0xd0a769,0xa66a4c,0xb9b38f},tiles={0x6e3034,0x455664,0x594541,0x365553,0x954637,0x426394};
 static void Raise(House h,int index){
  var c=At(h.mid.x,h.mid.y);var near=At(h.mid.x,h.mid.y,2);string k=h.kind;
  bool pitched=k=="house"||k=="old";
  float floor=k=="flat"?2.9f:3.2f,H=k=="garage"?2.6f:k=="shed"?2.5f:k=="ice"?13:k=="culture"?12:k=="works"?(h.floors>2?10.5f:7):k=="station"?5.4f:h.floors*floor+(k=="flat"?1.1f:.5f);
  h.height=H;
  int wall=k switch{"flat"=>panel[index%6],"garage"=>0x9a7b68,"shed"=>0x8a7358,"works"=>0xa59b8e,"ice"=>0xa9bcc6,"culture"=>0xd6c39c,"admin"=>0xcfae7c,"school"=>0xc9a27e,"kinder"=>0xd8b98c,"station"=>0xc98f63,"mosque"=>0xd9cdb4,"museum"=>0xa65f48,"retail"=>0xc9beaa,_=>brick[index%6]};
  for(int i=0;i<h.p.Count;i++){
   V2 a=h.p[i],b=h.p[(i+1)%h.p.Count];float len=(b-a).magnitude;if(len<.1f)continue;
   var d=(b-a)/len;var n=Side(d);var N=Up(n);
   V At2(float s,float y,float o)=>Up(a+d*s+n*o,y);
   void Sheet(float s,float y,float w,float t,float o,int rgb,float g=.05f){Ink(rgb,g);Quad(c,At2(s-w/2,y,o),At2(s+w/2,y,o),At2(s+w/2,y+t,o),At2(s-w/2,y+t,o),N);}
   Ink(wall,.33f);Quad(c,Up(a),Up(b),Up(b,H),Up(a,H),N);Hull(c,a,b,0,H,n);
   if(!pitched){Sheet(len/2,H-.45f,len+.3f,.75f,.15f,0x595359);Ink(0x6b6260);Quad(c,At2(-.15f,H+.3f,.15f),At2(len+.15f,H+.3f,.15f),At2(len,H+.3f,-.1f),At2(0,H+.3f,-.1f),V.up);}
   if(k!="garage"&&k!="shed")Sheet(len/2,0,len+.08f,k=="flat"?1.05f:.5f,.04f,0x7e6a60,.3f);
   if(k=="garage"){
    int m=Mathf.FloorToInt(len/3.5f);if(len<9)continue;
    for(int j=0;j<m;j++){float s=(j+.5f)*len/m;Sheet(s,.08f,2.5f,2.05f,.05f,new[]{0x4d6d5a,0x8a5038,0x5a6b7d,0x6d6a5a}[(j*7+index)%4],.3f);Sheet(s,.08f,.06f,2.05f,.08f,0x33302f);}
    continue;
   }
   if(k=="shed"||len<2.8f)continue;
   bool tall=k=="ice"||k=="culture"||k=="station";
   float gap=k=="flat"?3:k=="works"?5.2f:tall?4:3.3f;int cols=Mathf.FloorToInt((len-.9f)/gap);if(cols<1)continue;
   int rows=tall?1:k=="works"?1:h.floors;
   if(k=="flat"&&len>8)for(int f=1;f<h.floors;f++)Sheet(len/2,1.1f+f*floor-.06f,len,.09f,.03f,0x807874);
   for(int f=0;f<rows;f++)for(int j=0;j<cols;j++){
    float s=len/2+(j-(cols-1)/2f)*gap,y=k=="flat"?1.1f+f*floor+.75f:.5f+f*floor+.85f;
    if(k=="house"&&f==0&&i==index%h.p.Count&&Mathf.Abs(s-len/2)<1.5f)continue;
    bool balcony=k=="flat"&&f>0&&cols>6&&(j%6==1||j%6==4);
    float w=tall?2.4f:k=="works"?3.6f:1.5f,t=tall?H-3.6f:k=="works"?2:1.45f;if(k=="works")y=3.4f;
    Sheet(s,y-.12f,w+.26f,t+.24f,.07f,tall?0x8d8f8d:0xe0d9cd);
    Sheet(s,y,w,t,.14f,R.value<(tall?.5f:.17f)?0xffbd66:0x435261,.04f);
    if(!tall&&k!="works"){Ink(0xe0d9cd,.05f);Quad(near,At2(s-.035f,y,.17f),At2(s+.035f,y,.17f),At2(s+.035f,y+t,.17f),At2(s-.035f,y+t,.17f),N);}
    if(balcony){
     float y0=1.1f+f*floor+.02f;int col=f%2==0?0x9c8570:0xb5b3a9;Ink(col,.2f);
     V A=At2(s-1.35f,y0,0),B=At2(s+1.35f,y0,0),E=N*1.15f,T=V.up;
     Quad(c,A+E,B+E,B+E+T,A+E+T,N);Quad(c,A,A+E,A+E+T,A+T,-Up(d));Quad(c,B,B+E,B+E+T,B+T,Up(d));Ink(0x625952);Quad(c,A,B,B+E,A+E,V.down);Quad(c,A+T,B+T,B+E+T,A+E+T,V.up);
     if((j+index)%3==0){Ink(0x7b8b94,.03f);Quad(c,A+E+T,B+E+T,B+E+T*2.2f,A+E+T*2.2f,N);Ink(0x8d8f8d);Quad(c,A+E+T*2.2f,B+E+T*2.2f,B+T*2.2f,A+T*2.2f,V.up);}
    }
   }
   if(k=="culture"&&len>16)for(int j=0;j<=cols;j++){float s=len/2+(j-cols/2f)*gap;Ink(0xeadfc6,.2f);Quad(c,At2(s-.4f,0,.7f),At2(s+.4f,0,.7f),At2(s+.4f,H-1,.7f),At2(s-.4f,H-1,.7f),N);foreach(int q in new[]{-1,1})Quad(c,At2(s+q*.4f,0,0),At2(s+q*.4f,0,.7f),At2(s+q*.4f,H-1,.7f),At2(s+q*.4f,H-1,0),Up(d)*q);}
   if(k=="house"&&i==index%h.p.Count){Sheet(len*.5f,.1f,1.1f,2.15f,.13f,0x473b33);}
  }
  if(!pitched){Fill(c,h.p,H,k=="ice"?0x567dad:k=="garage"?0x6a4a3c:0x5b5558,.4f);
   if(k=="flat"&&h.floors>3)for(int i=0;i<h.p.Count;i++){V2 a=h.p[i],b=h.p[(i+1)%h.p.Count];float len=(b-a).magnitude;if(len<22)continue;var d=(b-a)/len;
    for(float s=11;s<len-8;s+=20){var q=a+d*s-Side(d)*5;if(!Inside(h.p,q))continue;Box(0,0,0,2.4f,1.9f,1.8f,0x89817c);for(int v=0;v<verts.Count;v++)verts[v]=Up(q,H+1)+Quaternion.Euler(0,Yaw(d),0)*verts[v];Ground(h.mid.x,h.mid.y);}}
   return;}
  // Gable roof over the bounding box of the longest wall.
  V2 u=V2.right;float best=0;for(int i=0;i<h.p.Count;i++){var e=h.p[(i+1)%h.p.Count]-h.p[i];if(e.magnitude>best){best=e.magnitude;u=e.normalized;}}
  var o=Side(u);float s0=1e9f,s1=-1e9f,t0=1e9f,t1=-1e9f;
  foreach(var p in h.p){s0=Mathf.Min(s0,V2.Dot(p,u));s1=Mathf.Max(s1,V2.Dot(p,u));t0=Mathf.Min(t0,V2.Dot(p,o));t1=Mathf.Max(t1,V2.Dot(p,o));}
  if(t1-t0>s1-s0){(u,o)=(o,-u);(s0,s1,t0,t1)=(t0,t1,-s1,-s0);}
  float mid=(t0+t1)/2,rise=Mathf.Clamp((t1-t0)*.33f,1.4f,4);
  V Q(float s,float t,float y)=>Up(u*s+o*t,y);
  int roof=tiles[(index*5+2)%6];
  foreach(int g in new[]{-1,1}){
   float edge=g<0?t0-.5f:t1+.5f;var nrm=(V.up*(t1-t0)/2+Up(o)*g*rise).normalized;Ink(roof,.25f);
   Quad(c,Q(s0-.5f,edge,H-.25f),Q(s1+.5f,edge,H-.25f),Q(s1+.5f,mid,H+rise),Q(s0-.5f,mid,H+rise),nrm);
   float x=g<0?s0:s1;Ink(shadeWall(wall),.3f);Quad(c,Q(x,t0,H),Q(x,t1,H),Q(x,mid,H+rise-.05f),Q(x,mid,H+rise-.05f),Up(u)*g);
  }
  if(h.p.Count>4)Fill(c,h.p,H-.02f,roof,.3f);
  Box(0,0,0,.6f,1.7f,.6f,0x85513e);for(int v=0;v<verts.Count;v++)verts[v]+=Q(s0*.3f+s1*.7f,mid+.6f,H+rise+.1f);Ground(h.mid.x,h.mid.y);
 }
 static int shadeWall(int c)=>(int)((c>>16&255)*.93f)<<16|(int)((c>>8&255)*.93f)<<8|(int)((c&255)*.93f);
 static void TownHouses(){
  int index=0;
  foreach(var h in houses){
   Raise(h,index++);
   string sign=h.kind switch{"station"=>"SignStation","culture"=>"SignCulture","ice"=>"SignIce","admin"=>"SignAdmin","school"=>"SignSchool","kinder"=>"SignKinder","retail"=>"SignMarket","museum"=>"SignMuseum",_=>h.name=="Хлебозавод"?"SignBread":null};
   if(sign!=null){
    float score=1e9f;V2 at=default,n=default;float need=h.kind=="ice"?22:h.kind=="culture"?15:6;
    for(int i=0;i<h.p.Count;i++){V2 a=h.p[i],b=h.p[(i+1)%h.p.Count];float len=(b-a).magnitude;if(len<need)continue;
     var m=(a+b)/2;var s=Side((b-a)/len);float q=RoadAt(m+s*4,1,2,out _,out _,out _)-len*.2f;if(q<score){score=q;at=m;n=s;}}
    if(score<1e8f)Put(sign,at.x+n.x*(h.kind=="culture"?.75f:.16f),at.y+n.y*(h.kind=="culture"?.75f:.16f),Yaw(n),1,h.kind=="ice"?h.height-1.6f:h.kind=="culture"?h.height-.6f:h.kind=="retail"?3:h.height-1);
   }
   if(h.kind=="mosque"){Put("Dome",h.mid.x,h.mid.y,0,1.1f,h.height);var p=h.max+V2.one*1.2f;Put("Minaret",p.x,p.y,0);taken.Add(P(p.x,p.y,1.6f));}
   if(h.kind!="flat")continue;
   int made=0;
   for(int pass=0;pass<2&&made==0;pass++)for(int i=0;i<h.p.Count;i++){
    V2 a=h.p[i],b=h.p[(i+1)%h.p.Count];float len=(b-a).magnitude;if(len<12)continue;
    var d=(b-a)/len;var n=Side(d);var m=(a+b)/2+n*6;if(Inside(h.p,m))continue;
    float yard=RoadAt(m,0,0,out _,out _,out _),street=RoadAt(m,1,2,out _,out _,out _);
    if(pass==0&&(yard>9||yard>street))continue;
    int count=Mathf.Max(1,Mathf.RoundToInt(len/22));
    for(int j=0;j<count;j++){
     var q=a+d*len*(j+.5f)/count;Put("Porch",q.x,q.y,Yaw(n));porches.Add((q,n));taken.Add(P(q.x+n.x,q.y+n.y,1.5f));made++;
     Ribbon(new List<V2>{q+n*2,q+n*Mathf.Clamp(yard+6,2.5f,12)},1.7f,0x978c80,.018f,.4f,false);
    }
    if(pass==1)break;
   }
  }
  // Shop fronts on the ground floor, at the real addresses.
  var used=new List<V2>();
  foreach(var s in shops){
   float best=22;V2 at=default,n=default;
   foreach(var h in houses){
    if(h.kind=="shed"||h.kind=="garage"||h.kind=="house"||h.kind=="works"||s.p.x<h.min.x-22||s.p.x>h.max.x+22||s.p.y<h.min.y-22||s.p.y>h.max.y+22)continue;
    for(int i=0;i<h.p.Count;i++){
     V2 a=h.p[i],b=h.p[(i+1)%h.p.Count];float len=(b-a).magnitude;if(len<7.4f)continue;var d=(b-a)/len;
     float t=Mathf.Clamp(V2.Dot(s.p-a,d),3.6f,len-3.6f);var q=a+d*t;float r=(q-s.p).magnitude+Mathf.Min(8,RoadAt(q+Side(d)*3,1,2,out _,out _,out _)*.25f);
     if(r<best&&!used.Exists(z=>(z-q).magnitude<7)&&!porches.Exists(z=>(z.p-q).magnitude<4.8f)){best=r;at=q;n=Side(d);}
    }
   }
   if(best>=22)continue;
   used.Add(at);string name=s.kind switch{"pharmacy"=>"FrontPharmacy","food"=>"FrontFood","bank"=>"FrontBank","cafe"=>"FrontCafe","bread"=>"FrontBread","flowers"=>"FrontFlowers","phones"=>"FrontPhones",_=>"FrontGoods"};
   Put(name,at.x,at.y,Yaw(n));taken.Add(P(at.x+n.x*1.5f,at.y+n.y*1.5f,2.6f));
  }
  Debug.Log("TOWN houses "+houses.Count+" porches "+porches.Count+" shops "+used.Count);
 }
 static void TownLife(){
  // Railway crossing at the short way into town.
  Put("Barrier",1.5f,1651.2f,-90);Put("Barrier",16.5f,1656.5f,90);
  Put("TownSign",Mid(2470)+8.6f,2470,180+HighwayTraffic.Bearing(2470));Put("BoardTown",Mid(2590)+10,2590,184+HighwayTraffic.Bearing(2590));
  Put("BoardTown",Mid(1540)+10,1540,184);Put("CrossSign",Mid(1600)+7.9f,1600,180);
  foreach(var p in plates){
   var q=new V2(p.p.x,p.p.z);
   if(library.ContainsKey("Name "+p.name)&&!OnRoad(q,null,.3f)&&!houses.Exists(h=>Inside(h.p,q)))Put("Name "+p.name,p.p.x,p.p.z,p.p.y);
  }
  foreach(var s in stops){
   float r=RoadAt(s,1,2,out var on,out var d,out var road);bool highway=s.x>60;
   if(highway){float z=s.y;float side=s.x<Mid(z)?-1:1;Put("CityStop",Mid(z)+side*8.6f,z,-90*side+HighwayTraffic.Bearing(z));Put("StopSign",Mid(z)+side*7.7f,z+4*side,side<0?0:180);taken.Add(P(Mid(z)+side*8.6f,z,3));continue;}
   if(road==null||r>14)continue;
   var n=(s-on).sqrMagnitude>.3f?(s-on).normalized:Side(d);var at=on+n*(road.width/2+2.1f);
   if(Physics.OverlapBox(Up(at,1.5f),new V(2.1f,1,1),Quaternion.Euler(0,Yaw(-n),0)).Length>0||OnRoad(at,road,.6f))continue;
   Put("CityStop",at.x,at.y,Yaw(-n));Put("Bin",at.x+d.x*2.7f,at.y+d.y*2.7f,Yaw(-n));taken.Add(P(at.x,at.y,3));
   var z0=on+d*9;if(!OnRoad(z0,road,3)&&V2.Angle(d,z0-on)<3)Zebra(z0,d,road.width);
  }
  foreach(var q in new[]{(16f,2722f,180f),(38f,2740f,0f),(-407f,2838f,180f),(-440f,2828f,0f)})Put("TrafficLight",q.Item1,q.Item2,q.Item3);
  // Station square.
  Try("AdPillar",-38,1938,0,1);Try("Phone",-34,1900,-90,.8f);Try("Kiosk",-38,1925,-90,2.3f);Try("Bench",-32.5f,1912,-90,.9f);Try("Bench",-32.5f,1900,-90,.9f);
  for(int i=0;i<9;i++){Put("Bench",8.3f,1756+i*27,90,1,.28f);if(i%2==0)Put("Lamp",9.8f,1766+i*27,-90,.75f,.28f);}
  // Street lights and limes.
  foreach(var r in roads){
   if(r.kind<1)continue;
   foreach(var q in Walk(r.p,r.kind==2?36:58,12)){var s=Side(q.d);var p=q.p+s*(r.width/2+1);if(!OnRoad(p,r,.5f))Try("Lamp",p.x,p.y,Yaw(-s),.3f,r.kind==2?1:.82f);}
   int k=0;
   foreach(var q in Walk(r.p,r.kind==2?15:21,7))foreach(int g in new[]{-1,1}){
    k++;var s=Side(q.d)*g;string tree="Linden"+"ABC"[k%3];float size=R.Range(.8f,1.12f);
    foreach(float o in new[]{3.1f,5.4f}){var p=q.p+s*(r.width/2+o);if(Try(tree,p.x,p.y,R.Range(0,360),1,size))break;}
   }
  }
  // Garden fences between the houses and the street.
  int fence=0;
  foreach(var h in houses){
   if(h.kind!="house"||RoadAt(h.mid,-1,2,out var on,out var d,out var road)>32||road==null)continue;
   fence++;var n=(h.mid-on).normalized;if(V2.Dot(Side(d),n)<0)d=-d;n=Side(d);float half=Mathf.Clamp((h.max-h.min).magnitude*.5f+4,8,14);
   var c0=on+d*V2.Dot(h.mid-on,d)+n*(road.width/2+2.6f);if(road.kind>0&&V2.Dot(h.mid-c0,n)<5)continue;
   int rgb=new[]{0x3f6f94,0x4d6d5a,0x8a7358,0xa66a4c,0x6d5a49,0xb5a98f}[fence%6];
   for(float x=-half;x<half-1.9f;x+=2){
    if(Mathf.Abs(x+1-half*.45f)<1.1f)continue;
    V2 a=c0+d*x,b=a+d*1.96f,m=(a+b)/2;if(OnRoad(m,null,.9f)||!Free(m.x,m.y,.9f))continue;
    var c=At(h.mid.x,h.mid.y);var w1=At(m.x,m.y,1);float top=1.25f+(fence%3)*.12f;
    Ink(rgb,.25f);Quad(w1,Up(a,.08f),Up(b,.08f),Up(b,top),Up(a,top),Up(-n));
    foreach(float y in new[]{.35f,top-.25f}){Ink(shadeWall(rgb),.2f);Quad(w1,Up(a+n*.05f,y),Up(b+n*.05f,y),Up(b+n*.05f,y+.1f),Up(a+n*.05f,y+.1f),Up(n));}
    Ink(0x4a4039);Quad(w1,Up(a-n*.04f),Up(a-n*.04f+d*.12f),Up(a-n*.04f+d*.12f,top+.15f),Up(a-n*.04f,top+.15f),Up(-n));
    Hull(c,a,b,0,top,-n);Hull(c,a,b,0,top,n);
   }
   for(int t=0;t<5;t++){var q=h.mid+new V2(R.Range(-13f,13f),R.Range(-13f,13f));if(V2.Dot(q-c0,n)<2)continue;Try(new[]{"Woodpile","BirchA","Bush","LindenA","Spruce","Laundry","Bush"}[(fence+t)%7],q.x,q.y,R.Range(0,360),1.6f,R.Range(.7f,1));if(t==2&&fence%2==0)break;}
  }
  foreach(var l in lots){
   if(l.kind=="pitch"){
    V2 a=l.p[0],b=l.p[1];float best=0;V2 m=default,c=default;for(int i=0;i<l.p.Count;i++){var e=l.p[(i+1)%l.p.Count]-l.p[i];if(e.magnitude>best){best=e.magnitude;a=e.normalized;}m+=l.p[i]/l.p.Count;}
    if(best<18||best>130)continue;
    foreach(int g in new[]{-1,1}){c=m+a*g*(best/2-2);Try("Goal",c.x,c.y,Yaw(-a*g),1);}
    continue;
   }
   if(l.kind!="park")continue;
   V2 lo=l.p[0],hi=l.p[0];foreach(var p in l.p){lo=V2.Min(lo,p);hi=V2.Max(hi,p);}
   int n=Mathf.Min(l.p[0].y>2955?170:70,(int)((hi.x-lo.x)*(hi.y-lo.y)/110));
   for(int i=0;i<n;i++){var p=new V2(R.Range(lo.x,hi.x),R.Range(lo.y,hi.y));if(Inside(l.p,p))Try(i%7==0?"Spruce":i%5==0?"BirchA":i%4==0?"Bush":"Linden"+"ABC"[i%3],p.x,p.y,R.Range(0,360),1.4f,R.Range(.8f,1.2f));}
   foreach(var r in roads)if(r.kind==-1)foreach(var q in Walk(r.p,24,9)){if(!Inside(l.p,q.p))continue;var s=Side(q.d);var p=q.p+s*(r.width/2+.8f);Try("Bench",p.x,p.y,Yaw(-s),.55f);p=q.p-s*(r.width/2+.8f)+q.d*8;Try("Lamp",p.x,p.y,Yaw(s),.3f,.7f);}
  }
  // Yards.
  int yards=0,index=0;
  foreach(var p in porches){
   index++;var d=Side(p.dir);
   bool Set(string name,float along,float outward,float turn,float r,float size=1){var q=p.p+d*along+p.dir*outward;return Try(name,q.x,q.y,Yaw(p.dir)+turn,r,size);}
   Set("Bench",2.6f,2.4f,index%2==0?0:90,.6f);Set("Bin",-2.1f,2.3f,0,.3f);
   if(index%2==0)Set("TyreBed",-3.9f,2.2f,index*31,.7f);if(index%3!=0)Set("Bush",R.Range(5f,8f),1.9f,index*70,.8f,.7f);
   if(index%6==0)Set("Board",4.6f,1.4f,0,.7f);
   for(int t=0;t<3;t++)if(index%2==0&&Set("Linden"+"ABC"[t],R.Range(-9f,9f),R.Range(13f,30f),index*40,1.3f,R.Range(.8f,1.15f)))break;
   if(index%4==0&&yards<26)for(int t=0;t<8;t++){
    var q=p.p+d*R.Range(-16f,16f)+p.dir*R.Range(15f,34f);if(!Free(q.x,q.y,6.2f))continue;
    float y=Yaw(p.dir);V2 W(float a,float b)=>q+d*a+p.dir*b;
    var u=W(-3.4f,2);Put(yards%2==0?"Swing":"Rocket",u.x,u.y,y);u=W(0,0);Put("Sandbox",u.x,u.y,y);u=W(3.7f,1.5f);Put("Slide",u.x,u.y,y);u=W(0,-4);Put("Bench",u.x,u.y,y);
    taken.Add(P(q.x,q.y,6.2f));yards++;break;
   }
   string extra=new[]{"CarpetRack","Laundry","Dumpsters","Substation","Wreck"}[index%5];
   if(index%3==1)for(int t=0;t<6;t++)if(Set(extra,R.Range(-14f,14f),R.Range(12f,30f),R.value<.5f?0:90,extra=="Laundry"||extra=="Dumpsters"?3.4f:2.2f))break;
  }
  Debug.Log("TOWN playgrounds "+yards+" stops "+stops.Count);
 }
 static void TownCars(){
  var group=new GameObject("Машины города").transform;group.SetParent(solids,false);
  string[] models={"Седан","Волга","Спутник","Универсал"};int made=0;
  GameObject Copy(string from,string name){var g=Object.Instantiate(GameObject.Find(from),group);g.name=name;return g;}
  for(int i=0;i<loops.Count;i++){
   var route=new GameObject("Маршрут "+(i+1)).AddComponent<TrafficRoute>();route.transform.SetParent(group,false);
   route.points=loops[i].ConvertAll(p=>Up(p)).ToArray();
   int count=i==2?8:4;
   for(int k=0;k<count;k++){
    var car=Copy(models[(k+i)%4],"Городская "+(i*4+k+1)).GetComponent<HighwayTraffic>();
    car.route=route;car.speed=8.5f;car.parked=false;car.along=(k+.5f)*route.Total/count;
    V a=route.At(car.along-1.4f),b=route.At(car.along+1.4f);car.transform.SetPositionAndRotation((a+b)/2,Quaternion.LookRotation(a-b));
   }
  }
  // Cars left in the yards can be taken.
  Physics.SyncTransforms();
  for(int i=3;i<porches.Count&&made<18;i+=9){
   var p=porches[i];var q=p.p+p.dir*8;
   if(RoadAt(q,0,0,out var on,out var d,out var road)>9)continue;
   foreach(int g in new[]{1,-1}){
    var at=on+Side(d)*g*(road.width/2+.4f);float yaw=Yaw(d);
    if(OnRoad(at,road,1.2f)||Physics.OverlapBox(Up(at,1.1f),new V(1.6f,.9f,2.9f),Quaternion.Euler(0,yaw,0)).Length>0)continue;
    var car=Copy(models[made%4],"Во дворе "+(made+1));car.GetComponent<HighwayTraffic>().parked=true;car.transform.SetPositionAndRotation(Up(at),Quaternion.Euler(0,yaw,0));made++;Physics.SyncTransforms();break;
   }
  }
  Debug.Log("TOWN parked "+made);
 }
}
