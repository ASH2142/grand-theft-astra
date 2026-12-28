using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class HeroMotor
{
    HighwayTraffic driving, candidate;
    BoxCollider hull;
    float roadSpeed, steering, carYaw, lookAround, elevation, followRadius, followDistance, recenter;
    bool truck, leaving;
    string notice;
    float noticeUntil;
    readonly Collider[] hits=new Collider[32];
    readonly RaycastHit[] cameraHits=new RaycastHit[24];
    public bool InVehicle => driving!=null;
    public float SpeedKmh => roadSpeed*3.6f;

    void Notify(string text){
        notice=text;noticeUntil=Time.time+2;
    }
    HighwayTraffic Nearby(){
        Vector3 eye=transform.position+Vector3.up;
        float best=2.65f;
        HighwayTraffic result=null;
        foreach(var car in HighwayTraffic.Active){
            if(car.driven || (car.transform.position-transform.position).sqrMagnitude>49) continue;
            Vector3 point=car.bounds.ClosestPoint(eye);
            float d=Vector3.Distance(eye,point);
            if(d>=best)continue;
            if(Physics.Linecast(eye,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
               && hit.collider!=car.bounds && hit.collider!=body)continue;
            best=d;result=car;
        }
        return result;
    }
    void Enter(HighwayTraffic car){
        driving=car;candidate=null;hull=car.bounds;
        truck=hull.size.z>5;
        car.driven=true;car.parked=true;
        roadSpeed=steering=lookAround=recenter=0;
        carYaw=car.transform.eulerAngles.y+180;
        elevation=truck?15:13;
        followDistance=followRadius=truck?10.4f:7.6f;
        leaving=false;noticeUntil=0;
        velocity=Vector3.zero;vertical=grace=queued=gait=sprint=impact=air=0;
        body.enabled=false;
        transform.position=car.transform.position;
        Capture(true);
    }
    bool Clear(Vector3 p,Quaternion q){
        int count=Physics.OverlapBoxNonAlloc(p+q*hull.center,hull.size*.5f-new Vector3(.015f,.14f,.015f),
            hits,q,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)if(hits[i]!=hull && hits[i]!=body)return false;
        return count<hits.Length;
    }
    bool VehicleInput(Keyboard k,Mouse mouse,Vector2 input){
        bool interact=touchInteract||k!=null && k.fKey.wasPressedThisFrame;
        if(!driving){
            candidate=body.isGrounded?Nearby():null;
            if(!interact || !candidate)return false;
            BeginEntry(candidate);return true;
        }
        float dt=Time.deltaTime;
        if(boarding){Board();return true;}
        if(exiting){ExitStep();return true;}
        if(interact)leaving=true;
        if(leaving && Mathf.Abs(roadSpeed)<.45f){roadSpeed=0;BeginExit();return true;}
        bool brake=touchBrake||leaving || (k!=null && k.spaceKey.isPressed);
        float throttle=input.y;
        float target=brake?0:throttle*(throttle>0?(truck?24:38):9);
        float accel=brake?23:throttle*roadSpeed<0?16:throttle==0?3.6f:truck?5:9.5f;
        roadSpeed=Mathf.MoveTowards(roadSpeed,target,dt*accel);
        steering=Mathf.MoveTowards(steering,leaving?0:input.x,dt*(input.x==0?5:3.8f));
        var t=driving.transform;
        float meters=roadSpeed*dt;
        int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(meters)/.23f));
        float step=meters/steps;
        float curvature=(truck?.145f:.215f)/(1+Mathf.Abs(roadSpeed)*.065f);
        for(int i=0;i<steps;i++){
            Quaternion q=Quaternion.Euler(0,steering*step*curvature*Mathf.Rad2Deg,0)*t.rotation;
            Vector3 p=t.position-q*Vector3.forward*step;
            if(!Clear(p,q)){
                q=t.rotation;p=t.position-t.forward*step;
                if(!Clear(p,q)){roadSpeed=0;break;}
            }
            t.SetPositionAndRotation(p,q);
        }
        transform.position=t.position;
        Vector2 delta=mouse!=null&&captured?mouse.delta.ReadValue():touchLook;
        if(delta.sqrMagnitude>.1f){
            lookAround+=delta.x*sensitivity;
            elevation=Mathf.Clamp(elevation-delta.y*sensitivity,4,60);recenter=1.15f;
        }else if((recenter-=dt)<0 && Mathf.Abs(roadSpeed)>1)
            lookAround=Mathf.LerpAngle(lookAround,0,1-Mathf.Exp(-4*dt));
        if(mouse!=null&&captured)followDistance=Mathf.Clamp(followDistance-Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1)*.6f,truck?8:5,14);
        return true;
    }
    void FollowCar(){
        hero.Place(driving.transform.TransformPoint(seat),Turn(180),1,4);
        var t=driving.transform;
        carYaw=Mathf.LerpAngle(carYaw,t.eulerAngles.y+180,1-Mathf.Exp(-8*Time.deltaTime));
        var rot=Quaternion.Euler(elevation,carYaw+lookAround,0);
        var pivot=t.position+Vector3.up*(truck?2.46f:1.34f);
        var dir=rot*Vector3.back;
        float wanted=followDistance+.035f*Mathf.Abs(roadSpeed);
        int n=Physics.SphereCastNonAlloc(pivot,.2f,dir,cameraHits,wanted,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(cameraHits[i].collider!=hull)wanted=Mathf.Min(wanted,Mathf.Max(.3f,cameraHits[i].distance-.1f));
        followRadius=Mathf.Min(wanted,Mathf.Lerp(followRadius,wanted,1-Mathf.Exp(-7*Time.deltaTime)));
        view.transform.SetPositionAndRotation(pivot+dir*followRadius,rot);
    }
    GUIStyle carLabel;
    void OnGUI(){
        RadioLabel();
        if(touchMode && Time.time>=noticeUntil)return;
        if(boarding || exiting || (!driving && !candidate && Time.time>=noticeUntil))return;
        carLabel??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=Resources.Load<Font>("Street")};
        float scale=Mathf.Clamp(Screen.height/780f,.8f,1.7f);
        carLabel.fontSize=Mathf.RoundToInt(17*scale);
        string label=Time.time<noticeUntil?notice:driving?
            (leaving?"Торможение для выхода":$"{(roadSpeed<-.1f?"R  ":"")}{Mathf.RoundToInt(Mathf.Abs(SpeedKmh))} км/ч     F  Выйти     Пробел  Тормоз     Q  Радио"):
            $"F   {(candidate.parked?"Сесть в машину":"Угнать")}  ·  {candidate.name}";
        float w=carLabel.CalcSize(new GUIContent(label)).x+42*scale;
        var rect=new Rect((Screen.width-w)/2,Screen.height-87*scale,w,42*scale);
        GUI.color=new Color(.045f,.039f,.06f,.87f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=new Color(1,.73f,.35f);GUI.DrawTexture(new Rect(rect.x,rect.y,4*scale,rect.height),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.Label(rect,label,carLabel);
    }
}
