using UnityEngine;
using System.Collections.Generic;

// Car radio with one station: the button switches it on and off. A new name in the list adds a station, Resources/Radio/<number> gives it its own music.
// The song is not in the public sources. Without Resources/Radio.mp3 the radio always stays off.
public sealed partial class HeroMotor
{
    static readonly string[] stations={"Астра FM"};
    readonly Dictionary<HighwayTraffic,int> tuned=new();
    AudioSource music,noise;
    AudioClip[] clips;
    int station=-1;
    float stationShown=-9,volume,hiss;
    bool touchRadio;
    GUIStyle stationLabel;
    public string Station => driving&&station>=0&&station<stations.Length?stations[station]:"";

    void Radio(bool next)
    {
        bool seated=driving&&!boarding&&!exiting;
        if(seated&&station==-1)TuneIn(tuned.TryGetValue(driving,out int saved)?saved:Random.Range(0,stations.Length));
        else if(seated&&next)TuneIn((station+1)%(stations.Length+1));
        else if(!driving||exiting)station=-1;
        if(!music)return;
        bool on=seated&&station>=0&&station<stations.Length;
        hiss=Mathf.MoveTowards(hiss,0,Time.unscaledDeltaTime*2.6f);
        noise.volume=on?Mathf.Clamp01(hiss)*.16f:0;
        volume=Mathf.MoveTowards(volume,on?(hiss>.35f?0:.6f):0,Time.unscaledDeltaTime*(on?2.2f:1.6f));
        music.volume=volume;
        if(!on&&volume<=0&&music.isPlaying)music.Stop();
        if(hiss<=0&&noise.isPlaying)noise.Stop();
    }
    void TuneIn(int index)
    {
        LoadRadio();
        if(index<stations.Length&&!clips[index])index=stations.Length;
        station=index;tuned[driving]=index;stationShown=Time.time;
        if(index>=stations.Length)return;
        hiss=1;volume=0;noise.Play();
        music.Stop();music.clip=clips[index];
        if(!music.clip)return;
        // Play at once: a browser may report the clip as not loaded for good, yet it starts it when decoded.
        music.Play();
        float length=music.clip.loadState==AudioDataLoadState.Loaded?music.clip.length:0;
        // Stations keep broadcasting while nobody listens, each from its own place.
        if(length>1)music.time=Mathf.Repeat(Time.time+index*length/stations.Length,length-.2f);
    }
    void LoadRadio()
    {
        if(!music){
            music=gameObject.AddComponent<AudioSource>();noise=gameObject.AddComponent<AudioSource>();
            foreach(var s in new[]{music,noise}){s.playOnAwake=false;s.loop=true;s.spatialBlend=0;s.volume=0;}
            clips=new AudioClip[stations.Length];
            for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("Radio/"+(i+1))??Resources.Load<AudioClip>("Radio");
            var data=new float[11025];var random=new System.Random(7);
            for(int i=0;i<data.Length;i++)data[i]=(float)(random.NextDouble()*2-1)*(i/700%3==0?.35f:1);
            noise.clip=AudioClip.Create("Помехи",data.Length,1,22050,false);noise.clip.SetData(data,0);
        }
    }
    void RadioLabel()
    {
        float age=Time.time-stationShown;
        if(!driving||station<0||age>3)return;
        stationLabel??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=Resources.Load<Font>("Street")};
        float scale=Mathf.Clamp(Screen.height/780f,.8f,2.4f);
        stationLabel.fontSize=Mathf.RoundToInt(25*scale);
        string text=station<stations.Length?stations[station]:"Радио выключено";
        var rect=new Rect(0,Screen.height*.1f,Screen.width,44*scale);
        float alpha=Mathf.Clamp01((3-age)*2);
        GUI.color=new Color(.05f,.03f,.06f,alpha*.9f);
        GUI.Label(new Rect(rect.x+2*scale,rect.y+2*scale,rect.width,rect.height),text,stationLabel);
        GUI.color=new Color(1,.78f,.42f,alpha);GUI.Label(rect,text,stationLabel);
        GUI.color=Color.white;
    }
}
