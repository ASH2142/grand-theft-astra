using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;

// Объекты из Street/street.py (Blender): обочина, пятачок у магазина, посёлок и дворы.
// Front of every prop is local +Z. Props are merged into 80 m chunks with one material.
public static partial class Entrance {
 const string Props=Dir+"Props/Street.fbx",Baked=Dir+"Props/Улица.asset";
 const float Cell=80;
 struct Vertex{public V p;public uint n;public ushort r,g,b,a;}
 class Chunk{public List<V> v=new(),n=new(),w=new();public List<Color> c=new();public List<int> i=new(),t=new();}
 static readonly Dictionary<Vector3Int,Chunk> chunks=new();
 static readonly List<(Vector2 a,Vector2 b,float w)> ways=new();
 static readonly List<V> taken=new();
 static readonly Dictionary<string,Chunk> library=new();
 static Transform solids;
 static float Mid(float z)=>6+HighwayTraffic.Offset(z);

 // x,y,z,w,h,d in prop space. Only what should stop a person or a car.
 static readonly Dictionary<string,float[]> hulls=new(){
  {"Lamp",new[]{0,3,0,.4f,6,.4f}},{"BusStop",new[]{0,1.4f,-1.18f,5.8f,2.8f,.2f, -2.83f,1.4f,0,.2f,2.8f,2, 2.83f,1.4f,0,.2f,2.8f,2, 0,.4f,-.78f,4.4f,.6f,.44f}},
  {"StopSign",new[]{0,1.4f,0,.1f,2.8f,.1f}},{"PrioritySign",new[]{0,1.4f,0,.1f,2.8f,.1f}},{"CrossSign",new[]{0,1.4f,0,.1f,2.8f,.1f}},
  {"Km1",new[]{0,1.2f,0,.1f,2.4f,.1f}},{"Km2",new[]{0,1.2f,0,.1f,2.4f,.1f}},
  {"RoadBoard",new[]{-1.7f,1.8f,0,.14f,3.6f,.14f,1.7f,1.8f,0,.14f,3.6f,.14f}},{"Billboard",new[]{-2.4f,1.5f,-.2f,.3f,3,.3f,2.4f,1.5f,-.2f,.3f,3,.3f}},
  {"Rail",new[]{0,.4f,0,4,.8f,.25f}},{"Bench",new[]{0,.4f,0,1.9f,.8f,.55f}},{"Bin",new[]{0,.32f,0,.42f,.64f,.42f}},{"TyreBed",new[]{0,.2f,0,1.3f,.4f,1.3f}},
  {"Kiosk",new[]{0,1.3f,0,3.1f,2.6f,2.4f}},{"Shop",new[]{0,1.9f,0,8.3f,3.8f,6.3f, 0,.1f,4.1f,2.3f,.2f,1.6f}},
  {"GarageA",new[]{0,1.3f,0,3.4f,2.6f,6}},{"GarageB",new[]{0,1.3f,0,3.4f,2.6f,6}},{"GarageC",new[]{0,1.3f,0,3.4f,2.6f,6}},
  {"Dumpsters",new[]{0,.7f,-.4f,6,1.4f,1.8f}},{"Swing",new[]{-1.5f,1.1f,0,.12f,2.2f,1.1f,1.5f,1.1f,0,.12f,2.2f,1.1f}},{"Slide",new[]{0,.8f,.1f,.8f,1.6f,3.9f}},
  {"Sandbox",new[]{0,1,0,.2f,2,.2f}},{"Rocket",new[]{0,1.5f,0,1.7f,3,1.7f}},{"CarpetRack",new[]{0,1,0,2.4f,2,.16f}},
  {"Laundry",new[]{-3,1,0,.1f,2,.1f,3,1,0,.1f,2,.1f}},{"Board",new[]{0,1,0,1.7f,2,.14f}},{"Phone",new[]{0,1.2f,0,.95f,2.4f,.95f}},{"Substation",new[]{0,1.5f,0,3,3,3}},
  {"Pump",new[]{0,.5f,0,.3f,1.1f,.3f}},{"Woodpile",new[]{0,.7f,0,2.5f,1.4f,.8f}},{"Well",new[]{0,.6f,0,1.4f,1.2f,1.4f}},
  {"GasPipe",new[]{-3,2.3f,0,.2f,4.6f,.2f,3,2.3f,0,.2f,4.6f,.2f,-6,1.1f,0,.12f,2.2f,.12f,6,1.1f,0,.12f,2.2f,.12f}},
  {"ConcreteFence",new[]{0,1.25f,0,3,2.5f,.25f}},{"HayBale",new[]{0,.75f,0,1.5f,1.5f,1.4f}},{"Wreck",new[]{0,.7f,0,1.7f,1.4f,4.1f}},
  {"CityStop",new[]{0,1.2f,-.6f,3.7f,2.4f,.12f, 0,.4f,-.35f,2.6f,.6f,.4f}},{"TownSign",new[]{-1.5f,1.3f,0,.12f,2.6f,.12f,1.5f,1.3f,0,.12f,2.6f,.12f}},{"BoardTown",new[]{-1.7f,1.8f,0,.14f,3.6f,.14f,1.7f,1.8f,0,.14f,3.6f,.14f}},
  {"Barrier",new[]{0,.6f,0,.75f,1.2f,.95f}},{"TrafficLight",new[]{0,1.6f,0,.14f,3.3f,.14f}},{"AdPillar",new[]{0,1.6f,0,1.4f,3.2f,1.4f}},{"Fence",new[]{0,.5f,0,2.9f,1,.1f}},
  {"FlowerBed",new[]{0,.2f,0,5.8f,.4f,5.8f}},{"Minaret",new[]{0,5,0,2.4f,10,2.4f}},{"Goal",new[]{-2.5f,1.1f,0,.14f,2.2f,.14f,2.5f,1.1f,0,.14f,2.2f,.14f}},
  {"LindenA",new[]{0,2,0,.3f,4,.3f}},{"LindenB",new[]{0,2,0,.3f,4,.3f}},{"LindenC",new[]{0,2,0,.3f,4,.3f}},
  {"BirchA",new[]{0,2,0,.34f,4,.34f}},{"BirchB",new[]{0,2,0,.34f,4,.34f}},{"Spruce",new[]{0,2,0,.4f,4,.4f}},
  {"BridgeRail",new[]{0,.65f,0,3,1.3f,.34f}},{"WoodRail",new[]{0,.5f,0,2,1,.12f}},{"Willow",new[]{.1f,2,0,.5f,4,.5f}},{"Chimney",new[]{0,5f,0,4,10,4}},{"Tank",new[]{0,3.5f,0,7.6f,7,7.6f}},
  {"PlantGate",new[]{-3.4f,2.3f,0,.8f,4.6f,.8f,3.4f,2.3f,0,.8f,4.6f,.8f}},{"Gazebo",new[]{-1.9f,.6f,0,.3f,1,2.4f,1.9f,.6f,0,.3f,1,2.4f,0,.6f,-1.9f,2.4f,1,.3f}}
 };
 static void Library(){
  var importer=(ModelImporter)AssetImporter.GetAtPath(Props);
  if(importer.materialImportMode!=ModelImporterMaterialImportMode.None||importer.importAnimation){
   importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importAnimation=false;importer.animationType=ModelImporterAnimationType.None;importer.SaveAndReimport();
  }
  library.Clear();
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(Props);
  foreach(var f in model.GetComponentsInChildren<MeshFilter>()){
   var m=f.sharedMesh;var k=model.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
   k.SetColumn(3,new Vector4(0,0,0,1));
   var c=new Chunk();m.GetVertices(c.v);m.GetNormals(c.n);m.GetColors(c.c);m.GetTriangles(c.i,0);
   for(int i=0;i<c.v.Count;i++){c.v[i]=k.MultiplyPoint3x4(c.v[i]);c.n[i]=k.MultiplyVector(c.n[i]).normalized;}
   library[f.name]=c;
  }
 }
 // Tier 0 is drawn up to the haze, tier 1 on the middle layer, tier 2 only close by.
 static float Size(int tier)=>tier==2?Cell/2:Cell;
 static int Tier(string name){
  if(name=="Dome"||name=="Minaret"||name=="Billboard"||name=="Chimney")return 0;
  if(name.StartsWith("Sign")||name.StartsWith("Front")||name=="Porch")return 1;
  float h=0;foreach(var p in library[name].v)h=Mathf.Max(h,p.y);
  return h>2.9f?1:2;
 }
 static readonly Dictionary<string,int> tiers=new();
 // Big one-piece meshes are cut into cells, so only the visible part is drawn.
 static void Slice(){
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
   string n=f.name;bool park=n=="Скверы и фонари";
   if(n=="Steppe"){f.gameObject.layer=HeroMotor.MiddleLayer;continue;}
   if(!park&&n!="Highway"&&n!="Кама"&&n!="Power lines"&&n!="Поля и железная дорога"&&n!="Улицы и съезды"&&n!="Берёзовая роща"&&!n.StartsWith("Лесополоса"))continue;
   Object.DestroyImmediate(f.GetComponent<MeshRenderer>());Object.DestroyImmediate(f);
  }
  var names=new List<string>{"Highway","Кама","Power lines","Поля и железная дорога","Улицы и съезды","Скверы и фонари","Берёзовая роща"};
  for(int j=-250;j<=1500;j+=250)names.Add("Лесополоса "+j);
  foreach(string name in names){
   var mesh=root.Find(name)?AssetDatabase.LoadAssetAtPath<Mesh>(Dir+name+".asset"):null;if(!mesh)continue;
   var v=mesh.vertices;var n=mesh.normals;var c=mesh.colors;var t=mesh.triangles;
   var map=new Dictionary<(Chunk,int),int>();
   for(int i=0;i<t.Length;i+=3){
    var m=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;var cell=At(m.x,m.z,name=="Скверы и фонари"?1:0);
    for(int k=0;k<3;k++){
     int s=t[i+k];
     if(!map.TryGetValue((cell,s),out int d)){d=map[(cell,s)]=cell.v.Count;cell.v.Add(v[s]);cell.n.Add(n[s]);cell.c.Add(c[s]);}
     cell.i.Add(d);
    }
   }
  }
 }
 static Chunk At(float x,float z,int tier=0){
  var key=new Vector3Int(Mathf.FloorToInt(x/Size(tier)),Mathf.FloorToInt(z/Size(tier)),tier);
  if(!chunks.TryGetValue(key,out var c))chunks[key]=c=new Chunk();
  return c;
 }
 // Moves anything drawn with Box/Strip since the last call into the chunk.
 static void Ground(float x,float z){
  var c=At(x,z);int o=c.v.Count;
  for(int i=0;i<ids.Count;i+=3){
   var n=V.Cross(verts[ids[i+1]]-verts[ids[i]],verts[ids[i+2]]-verts[ids[i]]).normalized;
   for(int j=0;j<3;j++){c.i.Add(c.v.Count);c.v.Add(verts[ids[i+j]]);c.c.Add(cols[ids[i+j]]);c.n.Add(n);}
  }
  verts.Clear();cols.Clear();ids.Clear();
 }
 static void Pave(float x,float z,float X,float Z,float w,int color,float h=.016f){Strip(x,z,X,Z,w,color,h);Ground((x+X)/2,(z+Z)/2);}
 static void Put(string name,float x,float z,float yaw,float scale=1,float y=0){
  var s=library[name];if(!tiers.TryGetValue(name,out int tier))tiers[name]=tier=Tier(name);var c=At(x,z,tier);int o=c.v.Count;
  var q=Quaternion.Euler(0,yaw,0);var p=P(x,y,z);
  for(int i=0;i<s.v.Count;i++){c.v.Add(p+q*s.v[i]*scale);c.n.Add(q*s.n[i]);c.c.Add(s.c[i]);}
  foreach(int i in s.i)c.i.Add(o+i);
  if(!hulls.TryGetValue(name,out var h))return;
  var g=new GameObject(name);g.transform.SetParent(solids,false);g.transform.SetPositionAndRotation(p,q);g.transform.localScale=V.one*scale;
  for(int i=0;i<h.Length;i+=6)Solid(g,P(h[i],h[i+1],h[i+2]),P(h[i+3],h[i+4],h[i+5]));
 }
 static bool Free(float x,float z,float r){
  if(Mathf.Abs(x-Mid(z))<7.2f+r)return false;
  var p=new Vector2(x,z);
  foreach(var w in ways){
   var d=w.b-w.a;float t=Mathf.Clamp01(Vector2.Dot(p-w.a,d)/d.sqrMagnitude);
   if((w.a+d*t-p).magnitude<w.w/2+r)return false;
  }
  foreach(var t in taken)if((new Vector2(t.x,t.y)-p).magnitude<t.z+r)return false;
  if(Wet(p,r))return false;
  foreach(var b in houses)if(p.x>b.min.x-r&&p.x<b.max.x+r&&p.y>b.min.y-r&&p.y<b.max.y+r&&(Inside(b.p,p)||Edge(b.p,p)<r))return false;
  return Physics.OverlapBox(P(x,2,z),P(r,1.5f,r)).Length==0;
 }
 static bool Try(string name,float x,float z,float yaw,float r,float scale=1){
  if(!Free(x,z,r))return false;
  taken.Add(P(x,z,r));Put(name,x,z,yaw,scale);return true;
 }
 static void Roadside(){
  // Bus stop at the entrance, with a crossing.
  foreach(var s in new[]{"BusStop"})Put(s,-5.4f,31,90);
  Pave(-2.2f,24,-2.2f,38,2.9f,0x6f6765,.008f);
  Put("StopSign",-2.6f,36.6f,0);Put("Bin",-3.6f,35.2f,90);Put("Board",-5.7f,38,90);Put("Phone",-6,25.6f,90);
  for(int i=0;i<9;i++)Pave(2.05f+i*.99f,18.2f,2.05f+i*.99f,21.2f,.5f,0xe6dac4,.021f);
  Put("CrossSign",13.4f,17.4f,180);Put("CrossSign",-3.3f,22.6f,0);
  Put("PrioritySign",13.5f,-24,180);Put("RoadBoard",15.4f,-52,186);Put("Billboard",19.5f,66,196);
  Put("Km1",13.9f,150,180);Put("Km2",Mid(1100)+8,1100,180);
  taken.Add(P(-5,31,9));taken.Add(P(24,24,11));taken.Add(P(0,2,7));taken.Add(P(19.5f,66,5));taken.Add(P(15.4f,-52,4));

  // Shop, kiosk and the garage cooperative.
  int asphalt=0x6a6262;
  Pave(.6f,94,-14,94,8,asphalt,.01f);Pave(-9.4f,79,-9.4f,142,9,asphalt,.012f);
  Put("Shop",-18.4f,95,90);Put("Kiosk",-16.4f,106.6f,90);Put("Dumpsters",-19.6f,84.6f,90);
  Put("Bench",-13.6f,89.2f,90);Put("Bin",-13.6f,90.8f,90);Put("TyreBed",-12.6f,99.2f,20);Put("TyreBed",-12.6f,101.6f,70);Put("Phone",-16.6f,102.4f,90);
  for(int i=0;i<8;i++)Put("Garage"+"ABCBACBA"[i],-17.8f,113+i*3.62f,90);
  for(int i=0;i<22;i++)Put("ConcreteFence",-25.6f,78.5f+i*3,90);
  for(int i=0;i<4;i++)Put("ConcreteFence",-24+i*3,144,0);
  Put("Wreck",-7.6f,138.4f,32);Put("Substation",-19.6f,77.6f,90);Put("Board",-13.4f,109.6f,90);
  Put("Lamp",-4.2f,88,-90);Put("Lamp",-4.2f,122,-90);
  taken.Add(P(-15,90,17));taken.Add(P(-15,112,17));taken.Add(P(-15,132,17));

  for(float z=-60;z<2680;z+=38){
   if(z>330&&z<600||z>70&&z<140)continue;
   Try("Lamp",Mid(z)-9.2f,z+3,90,.4f);
  }
  for(int i=0;i<15;i++)Put("Rail",13.9f,84+i*4,-90);
  taken.Add(P(14,113,3));
  for(float z=1196;z<1440;z+=4)Put("Rail",Mid(z)-7.9f,z,90+HighwayTraffic.Bearing(z));
  for(float z=-320;z<3780;z+=50)foreach(int s in new[]{-1,1}){
   if(s>0&&z>80&&z<146||s<0&&(z>1190&&z<1444||z>76&&z<146||z>-6&&z<42))continue;
   float x=Mid(z)+s*7.6f;bool road=false;
   foreach(var w in ways){var d=w.b-w.a;float t=Mathf.Clamp01(Vector2.Dot(new Vector2(x,z)-w.a,d)/d.sqrMagnitude);road|=(w.a+d*t-new Vector2(x,z)).magnitude<w.w/2+.6f;}
   if(!road)Put("Marker",x,z,s>0?180:0);
  }
  // Worn asphalt.
  for(float z=-330;z<3780;z+=z>-60&&z<330?R.Range(6f,13f):R.Range(18f,34f)){
   if(z>15&&z<24)continue;
   float x=Mid(z)+(R.value<.5f?-1:1)*R.Range(1.5f,3f);
   Put(R.value<.3f?"PatchA":R.value<.45f?"PatchB":"Crack",x,z,R.value<.5f?HighwayTraffic.Bearing(z)+R.Range(-9f,9f):R.Range(0,360f),R.Range(.7f,1.1f));
  }
  // Loose groups of trees instead of an empty verge.
  for(float z=-300;z<3780;z+=R.Range(34f,58f))foreach(int s in new[]{-1,1}){
   float x=Mid(z)+s*R.Range(17f,34f);int n=R.Range(1,4);bool fir=R.value<.24f;
   for(int k=0;k<n;k++)Try(fir?"Spruce":R.value<.5f?"BirchA":"BirchB",x+R.Range(-5f,5f),z+R.Range(-6f,6f),R.Range(0,360),1.5f,R.Range(.8f,1.25f));
   if(R.value<.7f)Try("Bush",x+R.Range(-7f,7f),z+R.Range(-7f,7f),R.Range(0,360),1.2f,R.Range(.8f,1.3f));
  }
  for(int i=0;i<34;i++)Try("HayBale",R.Range(-200f,-88f),R.Range(-200f,600f),R.Range(0,360),2);
 }
 static void Village(){
  float Street(float z)=>146+(z>620?(z-620)*.017f:0);
  Try("Shop",Street(700)+16,704,-90,5.5f);Try("BusStop",Street(668)+7.5f,668,-90,3.6f);Try("Kiosk",Street(682)+7,682,-90,2.2f);
  for(float z=660;z<920;z+=18){if(z<725||z>880)continue;Put("GasPipe",Street(z)+5.5f,z,90);taken.Add(P(Street(z)+5.5f,z,1));}
  int n=0;
  for(float z=352;z<1290;z+=12.5f){
   float x=Street(z);n++;
   string a=new[]{"Pump","Bench","BirchA","Woodpile","Bush","Laundry","Well","BirchB","TyreBed","Spruce","CarpetRack","Bush"}[n%12];
   float r=a=="Laundry"?3.4f:a=="Woodpile"?1.6f:1.3f;
   Try(a,x+R.Range(9f,24f),z+R.Range(-2f,2f),R.value<.5f?-90:R.Range(0,360),r,a.StartsWith("Birch")||a=="Spruce"?R.Range(.75f,1.05f):1);
   if(n%2==0)Try("Bush",x-4.3f,z+R.Range(-3f,3f),R.Range(0,360),.7f,.62f);
   if(n%5==0)Try("Bench",x-4.4f,z+6,90,.9f);
   if(n%9==4)Put("Manhole",x+.6f,z,0);
   if(n%4==1)Put(n%8==1?"Crack":"PatchA",x+R.Range(-1f,1f),z+4,R.Range(0,360),.7f);
  }
 }
 static void Bake(){
  AssetDatabase.DeleteAsset(Baked);bool first=true;int total=0;
  static ushort U(float f)=>(ushort)Mathf.RoundToInt(Mathf.Clamp01(f)*65535);
  static uint N(V n){uint B(float f)=>(uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(f,-1,1)*127);return B(n.x)|B(n.y)<<8|B(n.z)<<16;}
  // Whole 2 mm steps are invisible and compress far better in the web build.
  static V Snap(V p)=>new V(Mathf.Round(p.x*512)/512,Mathf.Round(p.y*512)/512,Mathf.Round(p.z*512)/512);
  foreach(var kv in chunks){
   var c=kv.Value;float size=Size(kv.Key.z);var mid=P((kv.Key.x+.5f)*size,0,(kv.Key.y+.5f)*size);
   var data=new Vertex[c.v.Count];
   for(int i=0;i<data.Length;i++){var k=c.c[i];data[i]=new Vertex{p=Snap(c.v[i]-mid),n=N(c.n[i]),r=U(k.r),g=U(k.g),b=U(k.b),a=U(k.a)};}
   var mesh=new Mesh{name="Улица "+kv.Key.x+" "+kv.Key.y+" "+kv.Key.z};
   mesh.SetVertexBufferParams(data.Length,new VertexAttributeDescriptor(VertexAttribute.Position),
    new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm16,4));
   mesh.SetVertexBufferData(data,0,0,data.Length);
   mesh.indexFormat=data.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16;
   mesh.SetTriangles(c.i,0);mesh.RecalculateBounds();total+=c.i.Count/3;
   if(first)AssetDatabase.CreateAsset(mesh,Baked);else AssetDatabase.AddObjectToAsset(mesh,Baked);first=false;
   var g=new GameObject(mesh.name);g.transform.SetParent(solids,false);g.transform.position=mid;if(kv.Key.z>0)g.layer=kv.Key.z==1?HeroMotor.MiddleLayer:HeroMotor.SmallLayer;
   if(c.t.Count>0){
    for(int i=0;i<c.w.Count;i++)c.w[i]=Snap(c.w[i]-mid);
    var hull=new Mesh{name="Стены "+kv.Key.x+" "+kv.Key.y};hull.SetVertices(c.w);hull.SetTriangles(c.t,0);
    AssetDatabase.AddObjectToAsset(hull,Baked);g.AddComponent<MeshCollider>().sharedMesh=hull;
   }
   g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=paint;
  }
  Debug.Log("STREET chunks "+chunks.Count+" triangles "+total+" solids "+(solids.childCount-chunks.Count));
 }
 static void Details(){
  Library();tiers.Clear();chunks.Clear();taken.Clear();ways.Clear();Roads(false);ReadTown();
  var old=root.Find("Улица");if(old)Object.DestroyImmediate(old.gameObject);
  solids=new GameObject("Улица").transform;solids.SetParent(root,false);
  // Old grass must not grow through the bus stop and the shop yard.
  foreach(var patch in new[]{"Steppe","Скверы и фонари"}){
   var steppe=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+patch+".asset");if(!steppe)continue;
   var v=steppe.vertices;var keep=new List<int>();var tri=steppe.triangles;
   for(int i=0;i<tri.Length;i+=3){var p=v[tri[i]];if(p.x>-8.4f&&p.x<-.7f&&p.z>23.6f&&p.z<39.6f||p.x>-25&&p.x<1&&p.z>74&&p.z<144)continue;keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);}
   if(keep.Count<tri.Length){steppe.SetTriangles(keep,0);EditorUtility.SetDirty(steppe);}
  }
  Slice();
  var state=R.state;R.InitState(1967);TownGround();Water();TownHouses();Physics.SyncTransforms();
  Roadside();Village();North();TownLife();Bake();TownCars();
  R.state=state;
 }
 [MenuItem("Tools/Mendeleevsk/Add Street Details")]
 public static void AddStreet(){
  var scene=SceneManager.GetActiveScene();
  if(scene.name!="SampleScene"||Application.isPlaying)return;
  root=GameObject.Find("Mendeleevsk").transform;paint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Steppe.mat");
  Details();
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}
