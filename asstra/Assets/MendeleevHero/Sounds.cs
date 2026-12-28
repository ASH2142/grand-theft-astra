using UnityEngine;

// All effects are synthesized at start: no downloads, and loops have no gap in a browser.
public sealed partial class HeroMotor
{
    const int Rate=22050;
    AudioSource shots,engine,tyres,skid,wind;
    readonly AudioClip[] steps=new AudioClip[4];
    AudioClip thump,whoosh,doorOpen,doorClose,crash,starter;
    readonly AudioSource[] passing=new AudioSource[4];
    readonly HighwayTraffic[] passers=new HighwayTraffic[4];
    readonly Vector3[] passerAt=new Vector3[4];
    readonly float[] passerSpeed=new float[4];
    float lastSpeed,rev,doorAngle,scan;
    int lastFoot;
    bool wasOnGround=true,wasRunning;
    System.Random grit;
    float Noise()=>(float)grit.NextDouble()*2-1;

    AudioClip Clip(string title,float[] d,float peak=.9f){
        float top=.001f;foreach(float v in d)top=Mathf.Max(top,Mathf.Abs(v));
        for(int i=0;i<d.Length;i++)d[i]*=peak/top;
        var c=AudioClip.Create(title,d.Length,1,Rate,false);c.SetData(d,0);return c;
    }
    // Noise through a resonant band. A loop blends its tail into its head.
    float[] Band(float seconds,float hz,float width,bool loop=false){
        int n=(int)(seconds*Rate),fade=loop?n/4:0;var d=new float[n+fade];
        float r=Mathf.Exp(-Mathf.PI*width/Rate),a=2*r*Mathf.Cos(2*Mathf.PI*hz/Rate),y1=0,y2=0;
        for(int i=-2000;i<d.Length;i++){float y=Noise()*(1-r)+a*y1-r*r*y2;y2=y1;y1=y;if(i>=0)d[i]=y;}
        if(!loop)return d;
        var o=new float[n];System.Array.Copy(d,o,n);
        for(int i=0;i<fade;i++){float t=(float)i/fade;o[i]=d[i]*Mathf.Sqrt(t)+d[n+i]*Mathf.Sqrt(1-t);}
        return o;
    }
    static float[] Shape(float[] d,float attack,float decay,float delay=0){
        for(int i=0;i<d.Length;i++){float t=(float)i/Rate-delay;d[i]*=t<0?0:Mathf.Clamp01(t/attack)*Mathf.Exp(-t/decay);}
        return d;
    }
    static float[] Mix(float[] a,float[] b,float gain){for(int i=0;i<a.Length&&i<b.Length;i++)a[i]+=b[i]*gain;return a;}
    static float[] Even(float[] d){float top=.001f;foreach(float v in d)top=Mathf.Max(top,Mathf.Abs(v));for(int i=0;i<d.Length;i++)d[i]/=top;return d;}
    static float[] Tone(float seconds,float from,float to,float decay){
        var d=new float[(int)(seconds*Rate)];float p=0;
        for(int i=0;i<d.Length;i++){float t=(float)i/d.Length;p+=2*Mathf.PI*Mathf.Lerp(from,to,Mathf.Sqrt(t))/Rate;d[i]=Mathf.Sin(p)*Mathf.Exp(-(float)i/Rate/decay);}
        return d;
    }
    AudioSource Loop(AudioClip clip,Transform at,float space){
        var s=at.gameObject.AddComponent<AudioSource>();s.clip=clip;s.loop=true;s.playOnAwake=false;s.volume=0;s.dopplerLevel=0;
        s.spatialBlend=space;s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=4;s.maxDistance=60;
        return s;
    }
    void MakeSounds(){
        LoadRadio();
        grit=new System.Random(1967);
        for(int i=0;i<4;i++){
            var heel=Shape(Even(Band(.2f,170+i*18,150)),.002f,.028f);
            var sole=Shape(Even(Band(.2f,1500+i*260,1500)),.004f,.022f);
            var sand=Shape(Even(Band(.2f,3300-i*190,2200)),.008f,.035f,.035f);
            steps[i]=Clip("Шаг",Mix(Mix(heel,sole,.42f),sand,.24f));
        }
        thump=Clip("Приземление",Mix(Tone(.35f,120,48,.07f),Shape(Even(Band(.35f,900,900)),.003f,.05f),.5f));
        whoosh=Clip("Прыжок",Shape(Even(Band(.3f,700,600)),.05f,.07f));
        doorOpen=Clip("Дверь открыта",Mix(Mix(Shape(Even(Band(.4f,2300,500)),.001f,.012f),Shape(Even(Band(.4f,1500,300)),.001f,.018f,.07f),.8f),Tone(.4f,310,260,.03f),.3f));
        doorClose=Clip("Дверь закрыта",Mix(Mix(Tone(.45f,140,62,.075f),Shape(Even(Band(.45f,620,500)),.001f,.045f),.7f),Shape(Even(Band(.45f,2500,700)),.001f,.012f,.022f),.4f));
        var smash=Mix(Tone(.9f,105,38,.13f),Shape(Even(Band(.9f,1300,1500)),.001f,.1f),.9f);
        foreach(float hz in new[]{830f,1270f,2150f})Mix(smash,Shape(Even(Band(.9f,hz,14)),.002f,.2f,.02f),.35f);
        crash=Clip("Удар",smash);
        var crank=new float[(int)(.75f*Rate)];var grind=Even(Band(.75f,480,260));
        for(int i=0;i<crank.Length;i++){float t=(float)i/Rate;crank[i]=(grind[i]*.8f+Mathf.Sin(2*Mathf.PI*92*t)*.5f)*(.45f+.55f*Mathf.Abs(Mathf.Sin(2*Mathf.PI*5.4f*t)))*Mathf.Clamp01(t*40)*Mathf.Clamp01((.75f-t)*9);}
        starter=Clip("Стартер",crank);
        // One second with whole-hertz partials joins without a seam.
        var motor=new float[Rate];float[] part={25,.32f,50,1,75,.34f,100,.72f,150,.5f,200,.34f,250,.23f,300,.2f,400,.13f,550,.08f,700,.05f};
        for(int k=0;k<part.Length;k+=2){float shift=Noise()*3;for(int i=0;i<Rate;i++)motor[i]+=part[k+1]*Mathf.Sin(2*Mathf.PI*part[k]*i/Rate+shift);}
        var air=Even(Band(1,420,500,true));
        for(int i=0;i<Rate;i++){float pulse=.5f+.5f*Mathf.Sin(2*Mathf.PI*50*i/Rate);motor[i]=(float)System.Math.Tanh(motor[i]*.8f+air[i]*pulse*.45f);}
        var engineClip=Clip("Двигатель",motor,.8f);var rollClip=Clip("Шины",Band(2,330,420,true),.8f);
        shots=gameObject.AddComponent<AudioSource>();shots.playOnAwake=false;
        engine=Loop(engineClip,transform,0);tyres=Loop(rollClip,transform,0);
        var squeal=Even(Band(1.2f,980,40,true));Mix(squeal,Even(Band(1.2f,1490,60,true)),.5f);
        skid=Loop(Clip("Тормоза",squeal,.7f),transform,0);
        wind=Loop(Clip("Ветер",Band(4,260,240,true),.7f),transform,0);wind.Play();
        for(int i=0;i<passing.Length;i++){
            var g=new GameObject("Звук машины "+(i+1));passing[i]=Loop(engineClip,g.transform,1);
        }
    }
    static void Run(AudioSource s,float target,float rate){
        s.volume=Mathf.MoveTowards(s.volume,target,Time.deltaTime*rate);
        if(s.volume>.001f){if(!s.isPlaying)s.Play();}
        else if(s.isPlaying&&target<=0)s.Stop();
    }
    void Shot(AudioClip clip,float level){shots.pitch=Random.Range(.94f,1.06f);shots.PlayOneShot(clip,level);}
    static float Revs(float speed,bool heavy){
        float low=0,wide=heavy?5:8;int gear=0;
        while(gear<3&&speed>low+wide){low+=wide;wide*=heavy?1.25f:1.3f;gear++;}
        return Mathf.Lerp(gear==0?0:.38f,1,Mathf.Clamp01((speed-low)/wide));
    }
    void Sounds(){
        if(!engine)MakeSounds();
        float dt=Time.deltaTime;if(dt<=0)return;
        // Feet
        bool walking=!driving||boarding;
        int foot=phase<.5f?0:1;
        if(walking&&foot!=lastFoot&&gait>.3f&&(boarding?entryTime<walkDuration:wasGrounded))
            Shot(steps[Random.Range(0,steps.Length)],Mathf.Lerp(.32f,.62f,sprint));
        lastFoot=foot;
        if(!driving){
            if(wasOnGround&&!wasGrounded&&vertical>3)Shot(whoosh,.28f);
            if(!wasOnGround&&wasGrounded&&impact>.1f)Shot(thump,Mathf.Clamp01(impact)*.6f);
        }
        wasOnGround=wasGrounded||driving;
        // Doors
        float angle=driving&&door?Mathf.Abs(Mathf.DeltaAngle(0,door.localEulerAngles.y)):0;
        if(doorAngle<=2&&angle>2)Shot(doorOpen,.55f);
        if(doorAngle>2&&angle<=2)Shot(doorClose,.75f);
        doorAngle=angle;
        // Own car
        bool running=driving&&!boarding&&!exiting;
        float pace=running?Mathf.Abs(roadSpeed):0;
        if(running&&!wasRunning){Shot(starter,.45f);rev=0;}
        if(running&&wasRunning&&lastSpeed-pace>3)Shot(crash,Mathf.Clamp01(lastSpeed/18)*.9f+.1f);
        rev=Mathf.MoveTowards(rev,Revs(pace,truck),dt*2.6f);
        engine.pitch=(.62f+rev*1.15f)*(truck?.62f:1);
        Run(engine,running?.2f+.16f*rev+(lastSpeed<pace-.01f?.07f:0):0,running?.45f:.8f);
        tyres.pitch=.7f+pace*.018f;Run(tyres,Mathf.Clamp01(pace/38)*.3f,1);
        bool sliding=running&&(lastSpeed-pace)/dt>18&&pace>5||running&&pace>17&&Mathf.Abs(steering)>.92f;
        skid.pitch=.85f+pace*.008f;Run(skid,sliding?.22f:0,sliding?2.5f:1.6f);
        lastSpeed=pace;wasRunning=running;
        wind.pitch=.85f+.2f*Mathf.PerlinNoise(Time.time*.13f,.5f);
        Run(wind,running?.03f:.05f+.07f*Mathf.PerlinNoise(Time.time*.21f,2.5f),.2f);
        Traffic(dt);
    }
    void Traffic(float dt){
        Vector3 ear=view.transform.position;
        if((scan-=dt)<=0){
            scan=.3f;
            // Drop cars that left, then give the free voices to the nearest moving ones.
            for(int i=0;i<passing.Length;i++)
                if(passers[i]&&(passers[i].parked||passers[i].driven||(passers[i].transform.position-ear).sqrMagnitude>4200))passers[i]=null;
            for(int i=0;i<passing.Length;i++){
                if(passers[i]||passing[i].volume>.01f)continue;
                float best=3600;
                foreach(var car in HighwayTraffic.Active){
                    if(car.parked||car.driven||System.Array.IndexOf(passers,car)>=0)continue;
                    float d=(car.transform.position-ear).sqrMagnitude;
                    if(d<best){best=d;passers[i]=car;}
                }
                if(passers[i]){passerAt[i]=passers[i].transform.position;passerSpeed[i]=0;}
            }
        }
        for(int i=0;i<passing.Length;i++){
            var s=passing[i];var car=passers[i];
            if(car){
                Vector3 p=car.transform.position;float v=(p-passerAt[i]).magnitude/dt;passerAt[i]=p;
                passerSpeed[i]=Mathf.Lerp(passerSpeed[i],Mathf.Min(v,40),1-Mathf.Exp(-5*dt));
                s.transform.position=p+Vector3.up*.7f;
                s.pitch=(.68f+passerSpeed[i]*.034f)*(car.bounds.size.z>5?.62f:1);
            }
            Run(s,car?.34f+Mathf.Min(passerSpeed[i],20)*.018f:0,1.5f);
        }
    }
}
