using UnityEngine;
public class HighwayTraffic : MonoBehaviour
{
    public float speed;
    public Transform player;
    public bool parked;
    public TrafficRoute route;
    public float along;
    [System.NonSerialized] public bool driven;
    public BoxCollider bounds {get; private set;}
    public static readonly System.Collections.Generic.List<HighwayTraffic> Active=new();
    void OnEnable(){bounds=GetComponent<BoxCollider>();Active.Add(this);}
    void OnDisable(){Active.Remove(this);}
    float delay=4,pace;
    // The road keeps to local +Z, then follows the real line of the highway past the town (OpenStreetMap).
    const float First=-315,Last=3990;
    static readonly float[] Z={1140,1172,1199,1229,1319,1390,1427,1463,1633,1874,2050,2155,2263,2411,2513,2611,2694,2777,3002,3160,3721};
    static readonly float[] X={0,3.7f,7.9f,14.4f,34,49.3f,55.6f,57.5f,58.1f,63.7f,71.3f,76.3f,81.2f,88.2f,94.4f,102.5f,111.4f,118.9f,141.4f,155.1f,246.5f};
    static float Slope(int i)=>i<=0?0:i>=Z.Length-1?(X[^1]-X[^2])/(Z[^1]-Z[^2]):(X[i+1]-X[i-1])/(Z[i+1]-Z[i-1]);
    public static float Offset(float z){
        if(z<=Z[0])return 0;
        if(z>=Z[^1])return X[^1]+Slope(Z.Length-1)*(z-Z[^1]);
        int i=0;while(z>Z[i+1])i++;
        float h=Z[i+1]-Z[i],t=(z-Z[i])/h,t2=t*t,t3=t2*t;
        return (2*t3-3*t2+1)*X[i]+(t3-2*t2+t)*h*Slope(i)+(3*t2-2*t3)*X[i+1]+(t3-t2)*h*Slope(i+1);
    }
    public static float Bearing(float z) => Mathf.Atan2(Offset(z+2)-Offset(z-2),4)*Mathf.Rad2Deg;
    void Update(){
        if(parked || driven)return;
        delay-=Time.deltaTime;
        if(delay>0)return;
        if(route){Town();return;}
        Vector3 p=transform.position;
        float ahead=(player.position.z-p.z)*Mathf.Sign(speed);
        if(Mathf.Abs(player.position.x-p.x)<1.8f && ahead>=0 && ahead<5)return;
        foreach(var other in Active){
            if(other==this)continue;
            var delta=other.transform.position-p;
            if(Mathf.Abs(delta.x)<2.6f && delta.z*Mathf.Sign(speed)>0 &&
               Mathf.Abs(delta.z)<(bounds.size.z+other.bounds.size.z)*.5f+1.2f)return;
        }
        p.z+=speed*Time.deltaTime;
        if(p.z>Last)p.z=First;
        if(p.z<First)p.z=Last;
        p.x=Offset(p.z)+(speed<0?3.8f:8.2f);
        transform.SetPositionAndRotation(p,Quaternion.Euler(0,Bearing(p.z)+(speed>0?180:0),0));
    }
    bool Sees(Vector3 point,float reach){
        var d=transform.InverseTransformPoint(point);
        return d.z<0 && -d.z<reach && Mathf.Abs(d.x)<1.75f;
    }
    void Town(){
        bool wait=Sees(player.position,7.5f);
        for(int i=0;i<Active.Count && !wait;i++){
            var other=Active[i];
            if(other==this || (other.transform.position-transform.position).sqrMagnitude>144)continue;
            // Two cars that face each other at a junction must not wait forever.
            if(other.route && !other.parked && !other.driven && other.Sees(transform.position,9) && GetEntityId().GetHashCode()<other.GetEntityId().GetHashCode())continue;
            wait=Sees(other.transform.position,9);
        }
        Vector3 a=route.At(along-1.4f),b=route.At(along+1.4f),c=route.At(along+13);
        float bend=Vector3.Angle(b-a,c-b);
        pace=Mathf.MoveTowards(pace,wait?0:speed*Mathf.Lerp(1,.45f,bend/55),Time.deltaTime*(wait?14:3.5f));
        along=Mathf.Repeat(along+pace*Time.deltaTime,route.Total);
        a=route.At(along-1.4f);b=route.At(along+1.4f);
        transform.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(a-b));
    }
}
