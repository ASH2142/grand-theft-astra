# Кадры сцены с заданных точек через Unity MCP: python3 ../Street/shots.py из папки asstra
import json,subprocess,sys
P=[("start",.36,1.5,-4.6,2,23),("stop",3.2,1.9,37,5,-118),("road",6,2.2,140,3,0),("village",150,2.2,640,4,8),
("crossing",50,2.6,1632,3,-65),("ring",-60,4,1928,8,8),("station",-45,2.2,1885,2,65),("himikov",-59,2.4,1400,2,-3),
("yard",-165,3,1880,5,170),("culture",-318,2.4,1935,-2,170),("yubil",-150,2.4,1984,2,-90),("bulvar",-395,2.4,2020,2,-28),
("sovet",-250,2.4,2425,2,-75),("fomina",-60,2.6,2745,2,-78),("tukaya",-222,2.4,860,2,20),("ice",-275,2.2,1175,0,-50),
("cottages",-330,2.6,2505,4,-80),("cottages2",-250,30,2480,30,-60),("parkedcars",-150,25,1700,30,-60),("entry",101,2.4,2440,2,5),("airS",-60,190,1250,32,-8),("airC",-250,260,1700,38,-10),
("gassar",-705,2.4,2960,2,-30),("bridge",-905,2.6,3172,3,-72),("river",-955,2.4,3178,4,-10),("museum",-1045,2.4,3209,0,-140),("pond",-1118,2.6,3245,5,-130),("park",-1150,2.4,3365,2,-22),
("factory",-1290,2.6,3548,2,-85),("plant",-893,2.4,3192,0,28),("chem",-740,2.6,3500,0,60),("turn",-1745,3,3224,5,-105),("gate",-885,2.6,3208,-2,24),("museum2",-1066,2.4,3222,0,196),("line",-1752,1.2,3221,8,-108),("deck",-930,1.8,3187,8,-100),("gazebo",-1210,3,3262,6,130),("airG",-1100,170,2960,30,-8),("airP",-900,150,3150,22,45)]
if len(sys.argv)>1:P=[p for p in P if p[0] in sys.argv[1:]]
code='''using UnityEngine; using System.IO;
internal class CommandScript : IRunCommand { public void Execute(ExecutionResult r){
 var g=new GameObject("shot");var c=g.AddComponent<Camera>();c.CopyFrom(Camera.main);c.fieldOfView=50;c.enabled=false;var L=new float[32];L[20]=175;L[21]=377;c.layerCullDistances=L;
 var rt=new RenderTexture(1100,620,24);c.targetTexture=rt;
 void S(string n,Vector3 p,Quaternion q){g.transform.SetPositionAndRotation(p,q);c.Render();RenderTexture.active=rt;var t=new Texture2D(1100,620,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1100,620),0,0);File.WriteAllBytes("Library/Shots/"+n+".png",t.EncodeToPNG());Object.DestroyImmediate(t);}
 Directory.CreateDirectory("Library/Shots");
%s
 RenderTexture.active=null;Object.DestroyImmediate(g);rt.Release();r.Log("ok");
}}'''%'\n'.join(' S("%s",new Vector3(%sf,%sf,%sf),Quaternion.Euler(%sf,%sf,0));'%p for p in P)
o=subprocess.run(['python3','Library/road.py','Unity_RunCommand',json.dumps({"Code":code})],capture_output=True,text=True).stdout
print('ok' if "[Log] ok" in o else o[:2500])
