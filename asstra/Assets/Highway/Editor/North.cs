using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using V2=UnityEngine.Vector2;
using R=UnityEngine.Random;

// Улица Гассара: Тойма, пруд, мосты, парки и заводы. Линии из OpenStreetMap (Town.txt).
// The world is flat, so water lies at ground level and low invisible walls keep people and cars out of it.
public static partial class Entrance {
 static readonly List<(List<V2> p,float w)> waters=new();
 static readonly List<(List<V2> p,float w,int kind)> bridges=new();
 static V turn;
 const int water=0x366a89,shoreColor=0x8c7c4c;

 static float Line(List<V2> p,V2 q){float r=1e9f;for(int i=1;i<p.Count;i++)r=Mathf.Min(r,(Near(p[i-1],p[i],q)-q).magnitude);return r;}
 static bool Wet(V2 q,float r){
  foreach(var l in lots)if(l.kind=="water"&&(Inside(l.p,q)||Edge(l.p,q)<r))return true;
  foreach(var w in waters)if(Line(w.p,q)<w.w/2+r)return true;
  return false;
 }
 static bool OnBridge(V2 q){foreach(var b in bridges)if(Line(b.p,q)<(b.kind>0?7.5f:b.w/2+.5f))return true;return false;}
 static void Bank(V2 a,V2 b,V2 toLand){
  var m=(a+b)/2;if(OnBridge(m)||OnRoad(m,null,1))return;
  Hull(At(m.x,m.y),a,b,0,1.1f,toLand);
 }
 static void Water(){
  foreach(var w in waters)Ribbon(w.p,w.w+(w.w>5?3:1.4f),shoreColor,.012f,.6f);
  foreach(var l in lots)if(l.kind=="water"){var ring=new List<V2>(l.p){l.p[0]};Ribbon(ring,3,shoreColor,.012f,.6f);}
  foreach(var w in waters){
   Ribbon(w.p,w.w,water,.018f,.19f);if(w.w<5)continue;
   foreach(int s in new[]{-1,1}){
    V2 last=default;bool has=false;
    foreach(var q in Walk(w.p,2)){
     var n=Side(q.d)*s;var e=q.p+n*w.w/2;bool ok=true;
     foreach(var l in lots)if(l.kind=="water"&&Inside(l.p,e))ok=false;
     foreach(var o in waters)if(o.p!=w.p&&o.w>5&&Line(o.p,e)<o.w/2-.2f)ok=false;
     if(ok&&has&&(e-last).magnitude<6)Bank(last,e,n);
     last=e;has=ok;
    }
   }
  }
  foreach(var l in lots)if(l.kind=="water"){
   Fill(At(l.p[0].x,l.p[0].y),l.p,.018f,water,.19f);
   for(int i=0;i<l.p.Count;i++){
    V2 a=l.p[i],b=l.p[(i+1)%l.p.Count];float len=(b-a).magnitude;int n=Mathf.CeilToInt(len/2);var o=Side((b-a)/Mathf.Max(.01f,len));
    for(int k=0;k<n;k++){
     V2 u=V2.Lerp(a,b,(float)k/n),v=V2.Lerp(a,b,(k+1f)/n);bool open=false;
     foreach(var w in waters)if(w.w>5&&Line(w.p,(u+v)/2)<w.w/2-.2f)open=true;
     if(!open)Bank(u,v,o);
    }
   }
  }
  foreach(var b in bridges){
   V2 mid=b.p[b.p.Count/2];bool beside=false;
   if(b.kind<0)foreach(var r in bridges)if(r.kind>0&&Line(r.p,(b.p[0]+b.p[^1])/2)<9)beside=true;
   if(b.kind<0)Ribbon(b.p,b.w+.5f,beside?0x948b81:0xa07a50,.045f,.4f,false);
   if(beside)continue;
   bool walk=false;foreach(var r in bridges)if(b.kind>0&&r.kind<0&&Line(b.p,(r.p[0]+r.p[^1])/2)<9)walk=true;
   float off=b.kind>0?(walk?7.4f:5.3f):b.w/2+.3f,step=b.kind>0?3:2;
   if(walk){Ribbon(b.p,14.4f,0x857e74,.024f,.4f,false);}
   foreach(var q in Walk(b.p,step,step/2))foreach(int s in new[]{-1,1}){var p=q.p+Side(q.d)*s*off;Put(b.kind>0?"BridgeRail":"WoodRail",p.x,p.y,Yaw(Side(q.d)*s));}
  }
  // End of the map: a turning circle with a concrete fence behind it.
  var disc=new List<V2>();var c=new V2(turn.x,turn.z);for(int i=0;i<20;i++)disc.Add(c+new V2(Mathf.Cos(i*Mathf.PI/10),Mathf.Sin(i*Mathf.PI/10))*turn.y);
  Fill(At(c.x,c.y),disc,.034f,0x625a5b,.54f);
  for(int i=-4;i<=4;i++){float a=Mathf.PI+i*.235f;var p=c+new V2(Mathf.Cos(a),Mathf.Sin(a))*13;Put("ConcreteFence",p.x,p.y,Yaw(c-p));}
  taken.Add(P(c.x,c.y,14));
 }
 static void Around(string name,float x,float z,float reach,float r,int count,float scale=1){
  int made=0;for(int t=0;t<count*25&&made<count;t++){var q=R.insideUnitCircle*reach;if(Try(name,x+q.x,z+q.y,R.Range(0,4)*90,r,scale))made++;}
 }
 static bool Clear(V2 q,float r){if(OnRoad(q,null,r)||Wet(q,r))return false;foreach(var h in houses)if(Inside(h.p,q)||Edge(h.p,q)<r+1)return false;return true;}
 static void North(){
  // Plant gate and fences.
  foreach(var r in roads){
   if(r.kind!=1||(r.p[0]-new V2(-907,3169)).magnitude>6)continue;
   foreach(var q in Walk(r.p,1000,62)){
    Put("PlantGate",q.p.x,q.p.y,Yaw(-q.d));taken.Add(P(q.p.x,q.p.y,5));var s=Side(q.d);
    foreach(int g in new[]{-1,1})for(int i=0;i<16;i++){var p=q.p+s*g*(5.3f+i*3);if(Clear(p,1.2f))Put("ConcreteFence",p.x,p.y,Yaw(-q.d));}
   }
  }
  // Plant pipeline beside the inner road.
  foreach(var r in roads){
   if(r.kind!=1||(r.p[0]-new V2(-907,3169)).magnitude>6)continue;
   foreach(var q in Walk(r.p,12,76)){var p=q.p+Side(q.d)*6;var d=q.d*6;if(Clear(p,1)&&Clear(p+d,1)&&Clear(p-d,1)){Put("GasPipe",p.x,p.y,Yaw(Side(q.d)));for(int i=-1;i<2;i++)taken.Add(P(p.x+d.x*i,p.y+d.y*i,2));}}
  }
  foreach(var r in roads){
   if(r.kind!=2)continue;
   foreach(var q in Walk(r.p,3)){
    if(q.p.x>-1290||q.p.x<-1515||q.p.y<3505)continue;
    var s=Side(q.d);if(s.y<0)s=-s;var p=q.p+s*15;if(Clear(p,1.4f)){Put("ConcreteFence",p.x,p.y,Yaw(-s));taken.Add(P(p.x,p.y,1.5f));}
   }
  }
  Around("Chimney",-1450,3660,70,4,2);Around("Chimney",-560,3420,110,4,3);Around("Chimney",-1235,3365,40,3,1,.6f);
  Around("Tank",-640,3400,120,6,7);Around("Tank",-1430,3700,90,6,3);Around("Tank",-330,3500,120,6,5);
  // Pond, park and river banks.
  foreach(var l in lots){
   if(l.kind!="water")continue;
   V2 m=default;foreach(var p in l.p)m+=p/l.p.Count;
   if((m-new V2(-1173,3217)).magnitude<30){
    Put("Boat",m.x+6,m.y+12,35,1,.02f);Put("Boat",m.x-8,m.y-9,-70,1,.02f);Put("Boat",m.x+2,m.y+24,120,1,.02f);
    Around("Gazebo",m.x,m.y,75,3.4f,3);Around("Bench",m.x,m.y,52,1.2f,9);
   }
   var ring=new List<V2>(l.p){l.p[0]};
   foreach(var q in Walk(ring,6))Shore(q.p+Side(q.d)*R.Range(.3f,1.4f),Side(q.d));
  }
  foreach(var w in waters){int k=0;foreach(var q in Walk(w.p,w.w>5?7:11))Shore(q.p+Side(q.d)*(k++%2==0?1:-1)*(w.w/2+R.Range(.3f,1.4f)),Side(q.d)*(k%2==1?1:-1));}
  Around("Gazebo",-1290,3440,60,3.4f,2);Around("Gazebo",-1080,3330,50,3.4f,1);
  // Meadows between the streets.
  for(int i=0;i<900;i++){
   var p=new V2(R.Range(-1820f,230f),R.Range(2960f,3775f));if(p.x>-760&&p.x<-20&&p.y>3180&&R.value<.6f)continue;
   Try(i%9==0?"Spruce":i%4==0?"BirchA":i%4==1?"BirchB":"Bush",p.x,p.y,R.Range(0,360),2,R.Range(.8f,1.3f));
  }
 }
 static void Shore(V2 p,V2 n){
  if(OnBridge(p)||OnRoad(p,null,1))return;foreach(var b in roads)if(b.kind<0&&Line(b.p,p)<b.width/2+.6f)return;
  foreach(var l in lots)if(l.kind=="water"&&Inside(l.p,p))return;
  if(R.value<.5f)Put("Reeds",p.x,p.y,R.Range(0,360),R.Range(.7f,1.1f));
  else if(R.value<.3f){var q=p+n*3;foreach(var h in houses)if(Inside(h.p,q)||Edge(h.p,q)<3)return;Try("Willow",q.x,q.y,R.Range(0,360),.9f,R.Range(.8f,1.15f));}
 }
}
