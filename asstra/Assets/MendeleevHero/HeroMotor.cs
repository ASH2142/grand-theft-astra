using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed partial class HeroMotor : MonoBehaviour
{
    public Camera view;
    public Transform model;
    public float walk = 1.7f, run = 5.2f, jumpHeight = 1.2f;
    public float sensitivity = .14f;
    CharacterController body;
    Vector3 velocity;
    public float openingYawOffset, openingPitch=14, openingDistance=4;
    float vertical, yaw, pitch, distance, radius;
    float grace, queued, orbitDelay, phase, gait, air, sprint;
    bool captured;
    readonly string[] names = {"Hips","Chest","LeftUpperLeg","RightUpperLeg","LeftLowerLeg","RightLowerLeg",
        "LeftUpperArm","RightUpperArm","LeftLowerArm","RightLowerArm","LeftFoot","RightFoot","Head"};
    Transform[] joints;
    Quaternion[] bind;
    Vector3[] axes;
    Vector3 origin;
    void Awake()
    {
        body = GetComponent<CharacterController>();
        if(!view) view=Camera.main;
        origin = model.localPosition;
        joints = new Transform[names.Length];
        bind = new Quaternion[names.Length];
        axes = new Vector3[names.Length];
        foreach (var t in model.GetComponentsInChildren<Transform>()) {
            int i = System.Array.IndexOf(names,t.name);
            if(i<0) continue;
            joints[i]=t;
            bind[i]=t.localRotation;
            axes[i]=t.parent.InverseTransformDirection(transform.right);
        }
        Measure();
        yaw=transform.eulerAngles.y+openingYawOffset;
        pitch=openingPitch; distance=radius=openingDistance;
#if UNITY_WEBGL && !UNITY_EDITOR
        touchMode=StreetInput(8)>0;
        Application.targetFrameRate=touchMode?30:60;
        Capture(false);
#else
        Capture(true);
#endif
        ViewDistance();
    }
    // Small props appear close by, trees and lamps further, houses and roads up to the haze.
    public const int SmallLayer=20,MiddleLayer=21;
    bool sharpView;
    void ViewDistance()
    {
        float far=touchMode?520:650;
        sharpView=!touchMode;
        var layers=new float[32];layers[SmallLayer]=far*.27f;layers[MiddleLayer]=far*.58f;
        view.farClipPlane=far;view.nearClipPlane=.15f;view.layerCullDistances=layers;
        Shader.SetGlobalFloat("_HazeEnd",far);
    }
    void Capture(bool value)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // The page owns the pointer: street.js locks it on a click, the browser frees it on Esc.
        return;
#else
        if(touchMode)value=false;
        captured=value;
        Cursor.lockState=value ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible=!value;
#endif
    }
    void OnDisable()=>Capture(false);
    void OnApplicationFocus(bool focus){if(!focus) Capture(false);}
    void Update()
    {
        var k=Keyboard.current;
        var m=Mouse.current;
        if(k!=null && k.escapeKey.wasPressedThisFrame) Capture(false);
        if(m!=null && m.leftButton.wasPressedThisFrame) Capture(true);
        Vector2 move=Vector2.zero;
        if(k!=null) move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(), k.wKey.ReadValue()-k.sKey.ReadValue());
        ReadWeb(ref move);
        bool busy=VehicleInput(k,m,move);
        Radio(touchRadio||k!=null && k.qKey.wasPressedThisFrame);
        if(!busy)Step(move,touchRun||k!=null && (k.leftShiftKey.isPressed||k.rightShiftKey.isPressed),
            touchJump||k!=null && k.spaceKey.wasPressedThisFrame,
            captured && m!=null ? m.delta.ReadValue():touchLook,
            captured && m!=null ? m.scroll.ReadValue().y:0);
        Sounds();
    }
    public void Step(Vector2 move,bool fast,bool jump,Vector2 look,float zoom)
    {
        float dt=Time.deltaTime;
        if(dt<=0)return;
        yaw+=look.x*sensitivity;
        pitch=Mathf.Clamp(pitch-look.y*sensitivity,-28,68);
        distance=Mathf.Clamp(distance-Mathf.Clamp(zoom,-1,1)*.36f,2,6);
        orbitDelay=look.sqrMagnitude>1 ? 1.25f : orbitDelay-dt;
        if(Mathf.Abs(Mathf.DeltaAngle(yaw,transform.eulerAngles.y))<12 && orbitDelay<0 && move.y>.6f && Mathf.Abs(move.x)<.1f)
            yaw=Mathf.LerpAngle(yaw,transform.eulerAngles.y,1-Mathf.Exp(-2*dt));
        Vector3 dir=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(move.x,0,move.y),1);
        float alignment=dir.sqrMagnitude>.01f?Mathf.Clamp01(Vector3.Dot(transform.forward,dir.normalized)):1;
        velocity=Vector3.MoveTowards(velocity,dir*alignment*(fast?run:walk),(body.isGrounded?22:7)*dt);
        if(dir.sqrMagnitude>.01f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),660*dt);
        if(body.isGrounded && vertical<=0){grace=.11f;vertical=-2;}
        else grace-=dt;
        queued=jump?.14f:queued-dt;
        if(queued>0 && grace>0){vertical=Mathf.Sqrt(46*jumpHeight);queued=grace=0;}
        vertical-=23*dt;
        var flags=body.Move((velocity+Vector3.up*vertical)*dt);
        if((flags&CollisionFlags.Above)!=0) vertical=Mathf.Min(0,vertical);
        float speed=new Vector2(body.velocity.x,body.velocity.z).magnitude;
        float travel = speed*dt;
        float intensity = Mathf.Clamp01(speed/walk);
        float runWeight = Mathf.InverseLerp(walk,run,speed);
        sprint=Mathf.MoveTowards(sprint,runWeight,dt*4.7f);
        gait=Mathf.MoveTowards(gait,intensity,dt*(speed>.1f?6:7));
        bool grounded=(flags&CollisionFlags.Below)!=0;
        if(!wasGrounded && grounded && vertical < -3) impact=Mathf.Clamp01(-vertical/7f);
        wasGrounded=grounded;
        air=Mathf.MoveTowards(air,grounded?0:1,dt*(grounded?8:6));
        impact=Mathf.MoveTowards(impact,0,dt*3.8f);
        // One cycle spans two steps. Scale contact time to keep the planted shoe still.
        float cycleLength=Mathf.Lerp(1.49f,3.38f,sprint);
        if(grounded)phase=Mathf.Repeat(phase+travel/cycleLength,1);
        if(gait<.01f && grounded)phase=.25f;
        Pose(cycleLength);
    }
    bool wasGrounded;
    float glance,impact;
    float upper,lower,thighRest,kneeRest;
    readonly Vector3[] upAxis=new Vector3[13],forwardAxis=new Vector3[13];
    void Measure()
    {
        for(int i=0;i<joints.Length;i++){
            if(!joints[i])continue;
            var p=joints[i].parent;
            upAxis[i]=p.InverseTransformDirection(transform.up);
            forwardAxis[i]=p.InverseTransformDirection(transform.forward);
        }
        Vector3 a=transform.InverseTransformDirection(joints[4].position-joints[2].position);
        Vector3 b=transform.InverseTransformDirection(joints[10].position-joints[4].position);
        a.x=b.x=0;
        upper=a.magnitude;lower=b.magnitude;
        thighRest=Mathf.Atan2(-a.z,-a.y)*Mathf.Rad2Deg;
        kneeRest=Mathf.Atan2(-b.z,-b.y)*Mathf.Rad2Deg-thighRest;
    }
    void Rotate(int i,float pitchAngle,float turn=0,float roll=0)
    {
        if(joints[i])joints[i].localRotation=Quaternion.AngleAxis(turn,upAxis[i])*
            Quaternion.AngleAxis(roll,forwardAxis[i])*Quaternion.AngleAxis(pitchAngle,axes[i])*bind[i];
    }
    static float Smooth(float f)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(f));
    struct FootPose { public float reach, lift, pitch; }
    FootPose StepArc(float t,float length)
    {
        float step=Mathf.Lerp(.634f,.704f,sprint);
        float contact=step/length;
        float stance=Mathf.Clamp01(t/contact);
        float swing=Mathf.Clamp01((t-contact)/(1-contact));
        float toe=Mathf.Lerp(26,44,sprint);
        float heel=Mathf.Lerp(13,4,sprint);
        float pitchAngle=toe*Smooth((stance-.57f)/.43f)-heel*(1-Smooth(stance/.26f));
        float reach=step*(.5f-stance);
        float lift=0;
        if(t>contact){
            float wave=Mathf.Sin(swing*Mathf.PI);
            // Heel folds towards the seat, then the knee drives the foot forward.
            float drive=Smooth((swing-.12f)/.76f);
            reach=step*(drive-.5f)-Mathf.Lerp(.06f,.154f,sprint)*Mathf.Sin(2*Mathf.PI*swing);
            pitchAngle=Mathf.Lerp(toe,-heel,Smooth((swing-.19f)/.67f))+sprint*23*wave;
            lift=wave*wave*Mathf.Lerp(.071f,.23f,sprint);
        }
        float rad=pitchAngle*Mathf.Deg2Rad;
        lift+=Mathf.Abs(Mathf.Sin(rad))*(pitchAngle>0?.207f:.103f)-.122f*(1-Mathf.Cos(rad));
        return new FootPose{reach=reach*gait,lift=lift*gait,pitch=pitchAngle*gait};
    }
    float RequiredDrop(FootPose foot)
    {
        float span=upper+lower-.002f;
        return span-Mathf.Sqrt(Mathf.Max(0,span*span-foot.reach*foot.reach))-foot.lift;
    }
    void Pose(float length)
    {
        float dt=Time.deltaTime;
        float stride=gait*(1-air);
        float breath=Mathf.Sin(Time.time*2.75f)*(1-gait)*(1-air);
        float land=Mathf.Sin(impact*Mathf.PI);
        float turn=Mathf.Cos((phase-.015f)*Mathf.PI*2)*stride;
        float sway=Mathf.Sin((phase+.025f)*Mathf.PI*2)*stride;
        FootPose left=StepArc(phase,length),right=StepArc(Mathf.Repeat(phase+.5f,1),length);
        float cycle=Mathf.Cos(4*Mathf.PI*(phase-.1f));
        float drop=Mathf.Max(RequiredDrop(left),RequiredDrop(right));
        drop=Mathf.Max(drop,.005f+gait*Mathf.Lerp(.012f,.036f+.046f*cycle,sprint));
        drop+=land*.094f;
        float hipY=Mathf.Lerp(-drop,.013f,air);
        model.localPosition=origin+new Vector3(-sway*.021f,hipY-.033f+.01f*stride,0);
        float lean=1.5f+stride*(2.5f+8*sprint)+air*7+land*11;
        Rotate(0,0,0,-sway*1.35f);
        Rotate(1,lean+breath*.65f,turn*(6+9*sprint),-sway*2);
        float facing=Mathf.Abs(Mathf.DeltaAngle(yaw,transform.eulerAngles.y));
        glance=Mathf.MoveTowards(glance,-22*Smooth((facing-110)/55)*(1-gait)*(1-air),105*dt);
        Rotate(12,-lean*.68f,glance-turn*(4+7*sprint),sway*1.5f);
        for(int i=0;i<2;i++){
            float side=i==0?1:-1;
            FootPose f=i==0?left:right;
            float down=upper+lower-drop-f.lift;
            float dist=Mathf.Clamp(Mathf.Sqrt(down*down+f.reach*f.reach),.08f,upper+lower-.0001f);
            float alpha=Mathf.Acos(Mathf.Clamp((upper*upper+dist*dist-lower*lower)/(2*upper*dist),-1,1));
            float theta=Mathf.Acos(Mathf.Clamp((dist*dist-upper*upper-lower*lower)/(2*upper*lower),-1,1));
            float thigh=(-Mathf.Atan2(f.reach,down)-alpha)*Mathf.Rad2Deg-thighRest;
            float knee=theta*Mathf.Rad2Deg-kneeRest;
            float tuck=air*Smooth((vertical+7.5f)/5.8f);
            float lead=phase<.5f?side:-side;
            thigh=Mathf.Lerp(thigh,-29-lead*23,tuck);
            knee=Mathf.Lerp(knee,69-lead*10,tuck);
            float narrow=side*(1.7f+stride*5.6f+air*2.5f)+sway*1.35f;
            Rotate(2+i,thigh,0,narrow);
            Rotate(4+i,knee);
            Rotate(10+i,Mathf.Lerp(f.pitch,16,tuck)-thigh-knee,0,-narrow);
            float swing=side*Mathf.Cos((phase+.028f)*Mathf.PI*2)*stride;
            float arm=Mathf.Lerp(21,37,sprint)*swing+stride*(4+8*sprint);
            Rotate(6+i,arm+lead*tuck*32-lean*.54f+breath*.65f,0,side*(2+stride-air*12));
            Rotate(8+i,-5-stride*(11+47*sprint)+swing*5-29*air);
        }
    }
    void LateUpdate()
    {
        if(boarding){EntryCamera();return;}
        if(exiting){ExitCamera();return;}
        if(driving){FollowCar();return;}
        var rot=Quaternion.Euler(pitch,yaw,0);
        var pivot=transform.position+Vector3.up*1.46f;
        Vector3 offset=rot*new Vector3(.36f,0,-distance);
        float wanted=offset.magnitude;
        if(Physics.SphereCast(pivot,.21f,offset.normalized,out var hit,wanted,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            wanted=Mathf.Max(.1f,hit.distance-.05f);
        radius=Mathf.Min(wanted,Mathf.Lerp(radius,wanted,1-Mathf.Exp(-9*Time.deltaTime)));
        view.transform.SetPositionAndRotation(pivot+offset.normalized*radius,rot);
    }
}
