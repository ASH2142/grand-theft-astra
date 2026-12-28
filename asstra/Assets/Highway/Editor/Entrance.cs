using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using R=UnityEngine.Random;
using V=UnityEngine.Vector3;

public static partial class Entrance {
 const string Dir="Assets/Highway/";
 static List<V> verts=new();static List<Color> cols=new();static List<int> ids=new();
 static Transform root,player;
 static Material paint;
 static Color tint;
 static V P(float x,float y,float z)=>new V(x,y,z);
 static void Ink(int rgb,float grain=.1f){
  tint=new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;tint.a=grain;
 }
 static void Face(V a,V b,V c,V d){
  int n=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
  for(int i=0;i<4;i++)cols.Add(tint);
  ids.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
 }
 static void Cube(V p,V x,V y,V z){
  x*=.5f;y*=.5f;z*=.5f;
  void Side(V a,V b,V c){Face(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c);Face(p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c);}
  Side(x,y,z);Side(y,z,x);Side(z,x,y);
 }
 static void Box(float x,float y,float z,float w,float h,float d,int rgb,float grain=.1f){
  Ink(rgb,grain);Cube(P(x,y,z),V.right*w,V.up*h,V.forward*d);
 }
 static void Rod(V a,V b,float w,int rgb){
  var d=b-a;var x=V.Cross(d.normalized,Mathf.Abs(d.normalized.y)>.98f?V.forward:V.up).normalized;
  Ink(rgb);Cube((a+b)*.5f,x*w,V.Cross(d.normalized,x)*w,d);
 }
 static void Disc(V p,float r,float width,int rgb,bool wheel=false){
  Ink(rgb);V axis=(wheel?V.right:V.forward)*width*.5f;
  V Edge(int i)=>p+r*(V.up*Mathf.Cos(i*Mathf.PI/8)+(wheel?V.forward:V.right)*Mathf.Sin(i*Mathf.PI/8));
  for(int i=0;i<16;i++){var a=Edge(i);var b=Edge(i+1);Face(a-axis,b-axis,b+axis,a+axis);Face(p-axis,a-axis,b-axis,p-axis);Face(p+axis,b+axis,a+axis,p+axis);}
 }
 static T Asset<T>(T obj,string name) where T:Object{
  var path=Dir+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(old){EditorUtility.CopySerialized(obj,old);EditorUtility.SetDirty(old);return old;}
  AssetDatabase.CreateAsset(obj,path);return obj;
 }
 static GameObject Flush(string name){
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+name+".asset");
  if(mesh)mesh.Clear();else mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
  mesh.SetVertices(verts);mesh.SetColors(cols);mesh.SetTriangles(ids,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  var g=new GameObject(name);g.transform.SetParent(root,false);
  if(!AssetDatabase.Contains(mesh))AssetDatabase.CreateAsset(mesh,Dir+name+".asset");EditorUtility.SetDirty(mesh);
  g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=paint;
  verts.Clear();cols.Clear();ids.Clear();return g;
 }
 static void Solid(GameObject g,V p,V size){var c=g.AddComponent<BoxCollider>();c.center=p;c.size=size;}
 const int iron=0x363238,white=0xffeed2;
 static void Sign(){
  int teal=0x207b7a;
  Box(0,.23f,0,11,.46f,2,0x965242);
  for(int i=-1;i<=1;i+=2){
   float x=i*2.35f;
   Box(x,3,0,1.15f,5.5f,.87f,teal);Box(x,3,-.45f,.8f,5.45f,.1f,0x502a32);
   for(int j=0;j<7;j++){
    var p=P(x,.86f+j*.71f,-.53f);
    Ink(0xb44634);Cube(p,P(.31f,.31f,0),P(-.31f,.31f,0),V.forward*.08f);
    Rod(p-V.right*.27f,p+V.right*.27f,.085f,0xefab57);
   }
   Rod(P(0,4.95f,0),P(i*8,6.05f,0),.13f,iron);
   for(int k=0;k<10;k++){
    float a=i*k*.8f;
    Rod(P(a,5+k*.105f,0),P(a+i*.4f,6.05f,0),.062f,iron);
    Rod(P(a+i*.4f,6.05f,0),P(a+i*.8f,5+(k+1)*.105f,0),.062f,iron);
   }
  }
  Box(0,6.06f,0,16.5f,.19f,.64f,iron);
  Box(0,4.23f,0,3.1f,3.55f,.5f,0xe0caa2);
  Box(0,3.21f,-.29f,3,.98f,.1f,teal);
  Disc(P(0,4.35f,-.32f),.86f,.1f,0x3b9891);
  Box(0,4.96f,-.45f,.33f,1.05f,.16f,white);
  Rod(P(-.7f,4,-.45f),P(0,4.82f,-.45f),.32f,white);Rod(P(.7f,4,-.45f),P(0,4.82f,-.45f),.32f,white);

  string[] alphabet={"0600234046","40000646 0333","0006 4046 0343","061510304546 0646","40000646 0333","0615104046","40000646 0333","40000646 0333","06003041423303 3344453606","40000646","0006 0340 0346"};
  for(int i=0;i<alphabet.Length;i++){
   V Point(string path,int k)=>P((i-5)*1.5f+(path[k]-'0'-2)*.235f,7.49f-(path[k+1]-'0')*.204f,0);
   foreach(var path in alphabet[i].Split(' ')) for(int j=2;j<path.Length;j+=2){
    V a=Point(path,j-2),b=Point(path,j);V d=b-a;
    Ink(0x60473b);Cube((a+b)*.5f,d+d.normalized*.215f,V.Cross(V.forward,d.normalized)*.26f,V.forward*.39f);
   }
  }
  var g=Flush("Менделеевск");g.transform.position=P(24,0,24);g.transform.rotation=Quaternion.Euler(0,19,0);
  Solid(g,P(0,.23f,0),P(11,.46f,2));foreach(int i in new[]{-1,1})Solid(g,P(i*2.35f,3,0),P(1.2f,6,1));
  Box(0,.85f,0,.05f,1.7f,.05f,iron);Disc(P(0,1.48f,0),.41f,.07f,0xbe271e);Disc(P(0,1.48f,-.04f),.354f,.04f,white);
  for(int i=0;i<2;i++)for(int j=0;j<5;j++)for(int k=0;k<3;k++)
   if((i==0?"111100111001111":"111101101101111")[j*3+k]=='1')Box((i-.5f)*.215f+(k-1)*.06f,1.62f-j*.07f,-.07f,.062f,.073f,.015f,0x151521);
  var sign=Flush("50");sign.transform.position=P(-2.85f,0,8.2f);Solid(sign,P(0,.85f,0),P(.09f,1.7f,.09f));
 }
 static void Pylons(){
  for(int i=-3;i<=11;i++){
   var o=P(39,0,19+101*i);
   V Foot(int k,int j)=>o+P((k%2==0?1:-1)*(2.4f-.21f*j),j*2, (k<2?1:-1)*(2.4f-.21f*j));
   for(int j=0;j<9;j++)for(int k=0;k<4;k++){
    int l=k^2;if(k==1||k==2)l=k^1;
    Rod(Foot(k,j),Foot(k,j+1),.135f,iron);Rod(Foot(k,j),Foot(l,j),.075f,iron);
    Rod(Foot(k,j),Foot(l,j+1),.065f,iron);Rod(Foot(l,j),Foot(k,j+1),.065f,iron);
   }
   for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++){
    var a=o+P(s*(4.4f-j*.6f),12+j*2.8f,0);
    Rod(a,o+V.up*(12+j*2.8f),.14f,iron);Rod(a,o+V.up*(14+j*2.8f),.105f,iron);
    Rod(a,a-V.up*.63f,.15f,iron);
    V Wire(int k)=>a+P(0,-.63f-2*Mathf.Sin(Mathf.PI*k/14),101*k/14f);
    for(int k=0;k<14;k++)Rod(Wire(k),Wire(k+1),.052f,iron);
   }
  }
  for(int i=-9;i<36;i++){
   var p=P(-51,0,i*33);
   Rod(p,p+V.up*6,.17f,0x574435);Rod(p+P(-1,5.6f,0),p+P(1,5.6f,0),.12f,iron);
   foreach(int s in new[]{-1,1})for(int j=0;j<8;j++){
    V W(int k)=>p+P(.89f*s,5.65f-.56f*Mathf.Sin(k*Mathf.PI/8),k*4.125f);
    Rod(W(j),W(j+1),.026f,iron);
   }
  }
  Flush("Power lines");
 }
 static void Vehicle(string name,float z,float speed,int color,bool truck=false){
  int rubber=0x191920,glass=0x374957,metal=0x878583;
  float x=truck?1.08f:.83f,r=truck?.51f:.32f;
  Box(0,.023f,0,x*2.2f,.015f,truck?6:4,0x30282a);
  if(truck){
   Box(0,.85f,0,2, .44f,6.6f,rubber);Box(0,1.36f,-2.18f,2.48f,.74f,1.9f,color);
   Box(0,1.97f,-3.05f,2.48f,.56f,.17f,color);
   Box(0,2.38f,-1.31f,2.48f,1.39f,.2f,color);
   Box(-1.19f,1.97f,-2.23f,.1f,.61f,1.72f,color);
   Box(1.27f,1.14f,-1.49f,.37f,.11f,.58f,metal);
   Box(1.27f,.71f,-1.49f,.37f,.11f,.58f,metal);
   Box(0,2.52f,-3.15f,2.27f,.74f,.05f,glass);Box(0,2.52f,-3.19f,.05f,.74f,.04f,rubber);
   Box(0,1.49f,-3.16f,1.74f,.56f,.07f,rubber);
   for(int j=0;j<4;j++)Box(0,1.28f+j*.12f,-3.21f,1.72f,.036f,.04f,metal);
   Box(0,2,.99f,2.54f,1.61f,4.3f,0xc9531b);
   Box(0,2.93f,.94f,2.7f,.24f,4.6f,color);Box(0,3.17f,-2.18f,2.64f,.22f,2.25f,color);
   for(int j=0;j<7;j++)Box(0,2,-1+j*.67f,2.65f,1.58f,.105f,color);
   Box(0,.95f,-3.24f,2.58f,.31f,.25f,iron);
  }else{
   Box(0,.394f,0,1.84f,.13f,4.36f,color);
   Box(0,.68f,-1.59f,1.84f,.54f,1.18f,color);
   Box(0,.68f,1.24f,1.84f,.54f,1.88f,color);
   Box(-.86f,.69f,-.35f,.12f,.52f,1.33f,color);
   Box(0,1.16f,-.92f,1.64f,.48f,.045f,glass);
   Box(0,1.16f,1.25f,1.64f,.48f,.045f,glass);
   Box(-.82f,1.16f,.18f,.04f,.48f,2.13f,glass);
   Box(.82f,1.16f,.78f,.04f,.48f,.95f,glass);
   Box(0,1.44f,.2f,1.72f,.1f,2.25f,color);
   Box(0,.65f,-2.19f,1.12f,.28f,.05f,rubber);
   Box(0,.41f,-2.21f,1.91f,.12f,.12f,metal);
   Box(0,.43f,2.2f,1.91f,.14f,.12f,rubber);
   for(int j=0;j<3;j++)Box(0,1.16f,new[]{-.95f,.32f,1.25f}[j],1.68f,.52f,.07f,color);
  }
  foreach(int s in new[]{1,-1}){
   if(truck&&s<0){Box(s*1.25f,2.52f,-2.41f,.05f,.7f,1.15f,glass);Box(s*1.44f,2.48f,-3,.21f,.43f,.13f,rubber);}
   Box(s*(truck?.97f:.69f),truck?.96f:.68f,truck?-3.38f:-2.23f,.37f,.19f,.05f,0xfff1b3);
   Box(s*x,.69f,truck?3.32f:2.2f,.27f,.15f,.05f,0xff3020);
   foreach(float a in truck?new[]{-2.2f,1.15f,2.37f}:new[]{-1.37f,1.36f}){
    Disc(P(s*x,r,a),r,.32f,rubber,true);Disc(P(s*(x+.16f),r,a),r*.58f,.04f,metal,true);
    Disc(P(s*(x+.19f),r,a),r*.28f,.05f,iron,true);
   }
  }
  float seat=truck?1.98f:.555f,sz=truck?-1.94f:-.04f,sx=truck?.65f:.44f;
  foreach(int side in new[]{-1,1}){
   Box(side*sx,seat-.06f,sz-.09f,.62f,.14f,.57f,0x292632);
   Box(side*sx,seat+.28f,sz+.16f,.58f,.66f,.12f,0x39333a);
   Box(side*sx,seat+.65f,sz+.17f,.32f,.19f,.14f,0x292632);
  }
  Box(0,seat+.23f,sz-.73f,truck?2.33f:1.67f,.22f,.3f,iron);
  Disc(P(sx,seat+.35f,sz-.49f),.176f,.055f,rubber);
  var car=Flush(name);car.transform.position=P(speed<0?3.8f:8.2f,0,z);
  if(speed>0)car.transform.rotation=Quaternion.Euler(0,180,0);
  Solid(car,P(0,truck?1.5f:.76f,0),P(x*2,truck?3:1.48f,truck?6.7f:4.4f));
  float len=truck?1.54f:1.28f,low=truck?1.7f:.43f,belt=truck?2.27f:.95f,top=truck?3.05f:1.43f;
  Box(0,(belt+low)/2,len/2,.1f,belt-low,len,color);
  Box(-.06f,(belt+low)/2,len/2,.035f,belt-low-.07f,len-.09f,rubber);
  Box(.07f,belt-.104f,len-.18f,.06f,.054f,.21f,metal);
  foreach(float z0 in new[]{.025f,len-.025f})Box(0,(belt+top)/2,z0,.065f,top-belt,.056f,color);
  Box(0,top,len/2,.07f,.06f,len,color);
  Box(.11f,belt+.09f,.11f,.23f,.12f,.19f,rubber);
  var door=Flush(name+" Door");door.transform.SetParent(car.transform,false);
  door.transform.localPosition=P(truck?1.2f:.87f,0,truck?-2.97f:-.99f);
  door.name="DriverDoor";
  var traffic=car.AddComponent<HighwayTraffic>();traffic.speed=speed;traffic.player=player;
 }
 static void Landscape(){
  Highway();
  for(int i=0;i<4200;i++){
   float x=R.Range(-28f,33f),z=R.Range(-42f,64f);
   if(x>-.85f && x<12.9f || x>-4 && x<0 && z>-1 && z<6)continue;
   V p=P(x,-.021f,z);
   Ink(i%3==0?0x4e5a27:0x898639);
   for(int j=0;j<4;j++){
    V a=p+P(R.value*.3f,0,R.value*.3f);
    var b=a+P(.07f,R.Range(.1f,.42f),.03f);
    Face(a,a+P(.084f,0,.05f),b,b);
   }
  }
  for(int i=0;i<130;i++){
   V a=P(i%2==0?R.Range(-9,-1.6f):R.Range(13,28),0,R.Range(-12f,55));
   if(a.x>-4 && a.x<0 && a.z>-1 && a.z<6)continue;
   if(a.x>12 && Mathf.Abs(a.z-(30-a.x*.42f))<4)continue;
   for(int j=0;j<22;j++){
    V b=a+P(R.value-.5f,R.Range(.2f,.95f),R.value-.5f);
    Ink(j%2==0?0x384829:0x526031,.52f);
    Face(a-V.right*.22f,a+V.right*.22f,b+V.up*.18f,b);
   }
  }
  Flush("Steppe");
 }
 [MenuItem("Tools/Mendeleevsk/Build Entrance")]
 public static void Build(){
  var scene=SceneManager.GetActiveScene();
  if(scene.name!="SampleScene"||Application.isPlaying)return;
  player=GameObject.Find("Player").transform;
  var yard=GameObject.Find("Practice yard");if(yard)Undo.DestroyObjectImmediate(yard);
  var prev=GameObject.Find("Mendeleevsk");if(prev)Undo.DestroyObjectImmediate(prev);
  root=new GameObject("Mendeleevsk").transform;
  var state=R.state;R.InitState(369);
  paint=Asset(new Material(Shader.Find("Mendeleevsk/Steppe")),"Steppe.mat");
  RenderSettings.skybox=Asset(new Material(Shader.Find("Mendeleevsk/Dusk")),"Dusk.mat");
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.72f,.62f,.57f);
  var light=GameObject.Find("Directional Light").GetComponent<Light>();
  light.transform.rotation=Quaternion.Euler(24,147,0);light.color=new Color(1,.74f,.55f);light.intensity=1.45f;
  Landscape();Sign();Pylons();District();
  Vehicle("Самосвал",22,-7,0xf37825,true);Vehicle("Седан",41,-7,0x426479);
  Vehicle("Универсал",-22,9,0xdbc690);Vehicle("Спутник",79,-7,0xa64838);Vehicle("Волга",53,9,0x49505a);
  for(int j=1;j<14;j++){
   Vehicle("Трафик "+j,100+j*262,j%2==0?9:-7,j%3==0?0x8f4132:0x556578);
   var car=root.GetChild(root.childCount-1);
   car.position+=V.right*HighwayTraffic.Offset(car.position.z);
  }
  PlaceCar();Details();
  R.state=state;
  player.SetPositionAndRotation(P(0,.04f,0),Quaternion.Euler(0,203,0));
  var m=player.GetComponent<HeroMotor>();m.openingYawOffset=-180;m.openingPitch=2;m.openingDistance=4.65f;
  PrefabUtility.RecordPrefabInstancePropertyModifications(player);PrefabUtility.RecordPrefabInstancePropertyModifications(m);
  var q=Quaternion.Euler(2,23,0);var cam=Camera.main;cam.farClipPlane=650;cam.nearClipPlane=.15f;cam.fieldOfView=44;
  cam.transform.SetPositionAndRotation(player.position+V.up*1.46f+q*P(.36f,0,-4.65f),q);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(player.position+V.up*1.4f,q,3);
 }

 [MenuItem("Tools/Mendeleevsk/Add Starter Car")]
 public static void AddCar(){
  if(Application.isPlaying)return;
  PlaceCar();
  EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
 }
 static void PlaceCar(){
  var source=GameObject.Find("Седан");
  var g=GameObject.Find("Седан у обочины") ?? Object.Instantiate(source,source.transform.parent);
  g.name="Седан у обочины";
  g.transform.SetPositionAndRotation(P(-1.45f,0,2.72f),Quaternion.Euler(0,183,0));
  g.GetComponent<HighwayTraffic>().parked=true;


 }
}
