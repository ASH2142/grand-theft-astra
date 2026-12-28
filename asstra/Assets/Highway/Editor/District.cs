using UnityEngine;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;

public static partial class Entrance {
 // Measurements estimated from the Google Maps pin 55.871052,52.297829.
 // Unity units are metres. The nearby road runs about 30 degrees east of north.
 static void Strip(float x,float z,float X,float Z,float width,int col,float h=.014f){
  var a=P(x,h,z);var b=P(X,h,Z);var d=b-a;
  Ink(col,.54f);Cube((a+b)/2,V.Cross(V.up,d.normalized)*width,V.up*.008f,d.normalized*(d.magnitude+.08f));
 }
 static void Highway(){
  Box(-1100,-1.5f,2200,3200,1,7000,0x687340,.4f);
  Box(-375,-.24f,1950,1450,.45f,4700,0x707742,.74f);Box(-1800,-.24f,3350,1400,.45f,1900,0x707742,.74f);
  for(int z=-360;z<4240;z+=10){
   float a=6+HighwayTraffic.Offset(z),b=6+HighwayTraffic.Offset(z+10);
   Strip(a,z,b,z+10,9,0x625a5b,0);
   foreach(int s in new[]{-1,1}){
    Strip(a+s*.115f,z,b+s*.115f,z+10,.10f,0xd9b56c,.012f);
    Strip(a+s*4.22f,z,b+s*4.22f,z+10,.13f,0xe6dac4,.012f);
    Strip(a+s*5.7f,z,b+s*5.7f,z+10,2.46f,0x887c6d,-.007f);
   }
  }
  var g=Flush("Highway");Solid(g,P(-375,-.5f,1950),P(1450,1,4700));Solid(g,P(-1500,-.5f,3370),P(800,1,900));
  // Soft limits keep the player on the playable patch.
  Solid(g,P(346,1,1720),P(1,5,4240));Solid(g,P(-1060,1,1290),P(1,5,3310));Solid(g,P(-1835,1,3367),P(1,5,850));
  Solid(g,P(-375,1,-350),P(1450,5,1));Solid(g,P(-1447,1,2945),P(776,5,1));Solid(g,P(-745,1,3790),P(2190,5,1));
  for(int j=0;j<460;j++){
   float z=-360+j*10;
   float Shore(float t)=>228+.033f*t+7*Mathf.Sin(t*.016f)+4*Mathf.Sin(t*.037f);
   float a=Shore(z),b=Shore(z+10);
   Ink(0xb99a61,.6f);Face(P(a-7,.008f,z),P(b-7,.008f,z+10),P(b,.008f,z+10),P(a,.008f,z));
   Ink(0x366a89,.19f);
   Face(P(a,.016f,z),P(b,.016f,z+10),P(1700,.016f,z+10),P(1700,.016f,z));
   for(int k=0;k<6;k++){
    float x=a+R.Range(2,175);Strip(x,z+k,x+R.Range(1,6),z+k+.2f,.13f,0xb6927a,.031f);
   }
  }
  var river=Flush("Кама");
  for(int j=0;j<460;j+=2){
   float z=-350+j*10;Solid(river,P(230+.033f*z+7*Mathf.Sin(z*.016f)+4*Mathf.Sin(z*.037f),1,z),P(2,5,20.1f));
  }
  for(int k=0;k<26;k++)Strip(-210+k*5,-343,-210+k*5,664,4.92f,k%3==0?0x918e50:0x88864b,-.003f);
  Flush("Поля и железная дорога");
 }
 static void Roads(bool draw=true){
  void Way(float width,int color,params float[] p){
   for(int i=2;i<p.Length;i+=2){
    ways.Add((new Vector2(p[i-2],p[i-1]),new Vector2(p[i],p[i+1]),width));
    if(draw)Strip(p[i-2],p[i-1],p[i],p[i+1],width,color,.021f);
   }
  }
  int dirt=0xa89370,street=0x736d68;
  Way(4,dirt,11,-178,49,-186,122,-202,136,315,144,610);
  Way(3,dirt,11,23,24,22,57,7,76,10,103,40,128,55);
  Way(5,street,11,649,107,631,153,622,202,631);
  Way(5,street,11,1183,152,1154,221,1155);
  Way(6,street,39,1345,168,1337,220,1293);
  Way(5,street,149,620,158,1148,168,1340,218,1598);
  Way(4,street,205,446,202,630,220,1155,220,1293,261,1598);
  Way(4,dirt,139,315,205,446);
  Way(4,street,155,925,212,920);
  // Пешеходный переход через пути на карте; в игре — автомобильный переезд, чтобы в город был ближний въезд.
  Way(6,street,-62,1668,-36.6f,1660.7f,8,1655,32,1643,60,1634);
   if(draw)Flush("Улицы и съезды");
 }
 static void Cottage(float x,float z,int side,int index){
  float w=R.Range(8,12),d=R.Range(10,15),h=index%4==0?5.75f:3.35f;
  int c=new[]{0xc5ab88,0xb67854,0xd4c7b2,0xd0a769,0x96aea8}[index%5];
  int roof=new[]{0x6e3034,0x455664,0x594541,0x365553,0x954637,0x426394}[index%6];
  Box(x-1,.004f,z-1.6f,w+3,.009f,d+4,0x514b33,.47f);
  Box(x,h/2,z,w,h,d,c,.31f);Box(x,.27f,z,w+.16f,.54f,d+.16f,0x706764);
  foreach(int s in new[]{-1,1}){
   var edge=P(x+s*(w*.5f+.6f),h,z);var top=P(x,h+2.8f,z);
   Ink(roof);var a=V.forward*(d*.5f+.55f);
   Face(edge-a,edge+a,top+a,top-a);
   Ink(c);var dz=s*d/2;Face(P(x-w/2,h,z+dz),P(x+w/2,h,z+dz),P(x,h+2.8f,z+dz),P(x,h+2.8f,z+dz));
   for(float y=1.88f;y<h;y+=2.72f)for(int k=-1;k<=1;k++){
    Box(x+s*(w/2+.065f),y,z+k*3, .14f,1.53f,1.64f,0xf3e6d3);
    Box(x+s*(w/2+.16f),y,z+k*3,.08f,1.28f,1.37f,k==0&&index%4==0?0xffc064:0x435463);
    Box(x+s*(w/2+.21f),y,z+k*3,.04f,1.31f,.065f,white);
   }
  }
  Box(x+2,h+1.8f,z+2,.66f,2.9f,.7f,0x85513e);
  Box(x,1.82f,z-d/2-.05f,1.5f,2.79f,.12f,0x473b33);
  float fx=x+side*11;
  Box(fx,.76f,z+2,.14f,1.52f,16,roof);
  for(int j=-6;j<=10;j+=4)Box(fx,.88f,z+j,.26f,1.76f,.26f,0x99928b);
  Strip(x,z-7,fx+side*3,z-8,3.2f,0xb19977,.028f);
  if(index%3!=0)Tree(x-side*7,z+7,R.Range(4f,8f));
  if(index%4==0)Tree(x+side*8,z+6,5);
  if(index%3==1){
   Box(x-side*9,1.37f,z-5,5,2.74f,7,0x897565);
   Box(x-side*9,2.82f,z-5,5.5f,.24f,7.4f,roof);
  }
  var house=Flush("Дом "+index);
  Solid(house,P(x,h/2,z),P(w,h,d));Solid(house,P(fx,.8f,z+2),P(.22f,1.6f,16));
 }
 static void Tree(float x,float z,float h){
  Box(x,h*.24f,z,.34f,h*.48f,.34f,0x524539);
  int c=R.value>.5f?0x465629:0x354d30;
  for(int k=0;k<6;k++){
   V A(int j,float r,float y)=>P(x+Mathf.Sin(j*Mathf.PI/3)*r*h,y*h,z+Mathf.Cos(j*Mathf.PI/3)*r*h);
   Ink(c,.7f);Face(A(k,.12f,.28f),A(k+1,.12f,.28f),A(k+1,.22f,.57f),A(k,.22f,.57f));
   Face(A(k,.22f,.57f),A(k+1,.22f,.57f),A(k+1,.11f,.91f),A(k,.11f,.91f));
   Face(A(k,.11f,.91f),A(k+1,.11f,.91f),A(0,0,1),A(0,0,1));
  }
 }
 static void District(){
  Roads();
  for(int j=0;j<36;j++){
   float z=346+26*j;
   if(Mathf.Abs(z-625)<22 || Mathf.Abs(z-920)<16 || Mathf.Abs(z-1150)<18)continue;
   float x=z<620?146:146+(z-620)*.017f;
   Box(x,3.2f,z,.18f,6.4f,.18f,0x645953);
   Rod(P(x,6.3f,z),P(x+1.5f,6.85f,z),.095f,iron);
   Box(x+1.57f,6.81f,z,.64f,.17f,.32f,0xffeca2);
   if(j%2==0)Tree(x+20,z+7,R.Range(5,10));
  }
  for(int j=0;j<120;j++){
   float z=R.Range(-215f,1540f);
   if(Mathf.Abs(z-640)<14||Mathf.Abs(z-1170)<15||Mathf.Abs(z-1345)<10||Mathf.Abs(z-1600)<15)continue;
   float x=(j%2==0?-1:1)*R.Range(10,25)+6+HighwayTraffic.Offset(z);
   for(int k=0;k<16;k++){
    V p=P(x+R.Range(-1f,1f),0,z+R.Range(-1f,1f));
    Ink(0x52642e,.45f);Face(p,p+V.right*.42f,p+V.up*R.Range(.4f,1.12f),p);
   }
  }
  Flush("Скверы и фонари");
  int n=0;
  for(int j=0;j<37;j++){
   float z=350+25*j;
   if(Mathf.Abs(z-630)<25||Mathf.Abs(z-925)<16||Mathf.Abs(z-1154)<23)continue;
   float x=z<620?143:149+(z-620)*.017f;
   Cottage(x-14,z,1,n++);
   if(z>480)Cottage(187+(z-630)*.021f,z,-1,n++);
   if(z>640 && j%3!=0)Cottage(216+(z-640)*.026f,z,1,n++);
  }
  for(int j=-335;j<1650;j+=5){
   float x=R.Range(-4f,4f);
   if(j<640)Tree(-69+x,j,R.Range(6,14));
   if(Mathf.Abs(j-7)>8 && Mathf.Abs(j+181)>9 && Mathf.Abs(j-640)>10 && Mathf.Abs(j-1164)>14 && j<1300)Tree(66+x,j,R.Range(4,10));
   if(j<650)for(int t=0;t<4;t++)Tree(R.Range(-354,-257),j+R.Range(0,5),R.Range(7,18));
   if(j<400)Tree(209+x,j,R.Range(5,13));
   if(j%250==0)Flush("Лесополоса "+j);
  }
  Flush("Берёзовая роща");
 }
}
