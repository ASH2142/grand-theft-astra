using UnityEngine;
// Closed loop for town traffic. Points already lie in the right-hand lane.
public sealed class TrafficRoute : MonoBehaviour
{
    public Vector3[] points;
    float[] length;
    public float Total {get{if(length==null)Measure();return length[points.Length];}}
    void Measure(){
        length=new float[points.Length+1];
        for(int i=0;i<points.Length;i++)length[i+1]=length[i]+Vector3.Distance(points[i],points[(i+1)%points.Length]);
    }
    public Vector3 At(float s){
        s=Mathf.Repeat(s,Total);
        int a=0,b=points.Length;
        while(b-a>1){int m=(a+b)/2;if(length[m]<=s)a=m;else b=m;}
        return Vector3.Lerp(points[a],points[(a+1)%points.Length],(s-length[a])/Mathf.Max(.001f,length[a+1]-length[a]));
    }
}
