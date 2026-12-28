using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// All staging is relative to the driver's door. Vehicle forward is local -Z.
public sealed partial class HeroMotor
{
    sealed class Actor
    {
        public Transform root;
        public Transform[] bone;
        readonly Quaternion[] rest;
        readonly Vector3[] right;
        public Actor(Transform t){
            root=t;
            string[] keys={"Hips","Chest","LeftUpperLeg","RightUpperLeg","LeftLowerLeg","RightLowerLeg",
                "LeftUpperArm","RightUpperArm","LeftLowerArm","RightLowerArm","LeftFoot","RightFoot","Head","LeftHand","RightHand"};
            bone=new Transform[keys.Length];rest=new Quaternion[keys.Length];right=new Vector3[keys.Length];
            foreach(var joint in t.GetComponentsInChildren<Transform>(true)){
                int n=System.Array.IndexOf(keys,joint.name);
                if(n<0)continue;
                bone[n]=joint;rest[n]=joint.localRotation;
                right[n]=joint.parent.InverseTransformDirection(t.right);
            }
        }
        void Joint(int i,float degrees){
            bone[i].localRotation=Quaternion.AngleAxis(degrees,right[i])*rest[i];
        }
        public void Place(Vector3 hips,Quaternion direction,float sit,float lean,float swing=0,float crouch=0){
            root.rotation=direction;
            Joint(0,0);Joint(1,lean);Joint(12,-lean*.55f);
            for(int i=0;i<2;i++){
                float stride=i==0?swing:-swing;
                Joint(2+i,-92*sit-42*crouch-stride*27);
                Joint(4+i,20*sit+78*crouch+Mathf.Max(0,stride)*27);
                Joint(10+i,65*sit-32*crouch);
                Joint(6+i,-38*sit+stride*23-lean*.45f);
                Joint(8+i,-12-35*sit-15*crouch);
            }
            root.position+=hips-bone[0].position;
        }
        Renderer[] renderers;
        UnityEngine.Rendering.ShadowCastingMode[] saved;
        bool hiddenShadow;
        public void SeatedShadow(bool seated){
            if(hiddenShadow==seated)return;
            if(renderers==null){
                renderers=root.GetComponentsInChildren<Renderer>(true);
                saved=new UnityEngine.Rendering.ShadowCastingMode[renderers.Length];
            }
            for(int i=0;i<renderers.Length;i++){
                if(seated)saved[i]=renderers[i].shadowCastingMode;
                renderers[i].shadowCastingMode=seated?UnityEngine.Rendering.ShadowCastingMode.Off:saved[i];
            }
            hiddenShadow=seated;
        }
        public void StepOut(int leg,float amount,float bend){
            Joint(2+leg,Mathf.Lerp(-92,-bend,amount));
            Joint(4+leg,Mathf.Lerp(20,bend*1.9f,amount));
            Joint(10+leg,Mathf.Lerp(65,-bend*.9f,amount));
        }
        public void StepUp(float amount){
            Joint(2,Mathf.LerpAngle(-4,-79,amount));
            Joint(4,Mathf.LerpAngle(6,92,amount));
            Joint(10,-10*amount);
        }
        public void Brace(float amount){
            for(int i=0;i<2;i++){
                Joint(2+i,-amount*(i==0?67:58));
                Joint(4+i,amount*(i==0?112:123));
                Joint(10+i,-amount*52);
                Joint(6+i,amount*(i==0?-39:16));
            }
        }
        public void Reach(int side,Vector3 point,float weight){
            var upper=bone[6+side];var elbow=bone[8+side];var wrist=bone[13+side];
            var a=upper.localRotation;var b=elbow.localRotation;
            var target=point+(upper.position-point).normalized*.072f;
            for(int i=0;i<5;i++){
                elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,target-elbow.position)*elbow.rotation;
                upper.rotation=Quaternion.FromToRotation(wrist.position-upper.position,target-upper.position)*upper.rotation;
            }
            var end=elbow.localRotation;
            upper.localRotation=Quaternion.Slerp(a,upper.localRotation,weight);
            elbow.localRotation=Quaternion.Slerp(b,end,weight);
        }
    }
    readonly Dictionary<HighwayTraffic,Actor> people=new();
    Actor hero,occupant;
    Vector3 baseScale;
    Transform door;
    Vector3 seat,camStart;
    Quaternion camStartRotation;
    readonly List<Vector3> route=new();
    float entryTime,walkDuration,sideX,seatZ,entryEnd;
    bool boarding;
    Material driverMaterial,capMaterial;
    void Start(){
        baseScale=model.localScale;
        hero=new Actor(transform);
        foreach(var car in HighwayTraffic.Active){
            if(car.parked)continue;
            var person=new GameObject("Водитель").transform;
            person.SetParent(car.transform,false);
            var skin=Instantiate(model,person,false);
            var renderer=skin.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!driverMaterial){
                driverMaterial=new Material(renderer.sharedMaterial);
                driverMaterial.color=new Color(.97f,.91f,.8f);
                capMaterial=new Material(renderer.sharedMaterial);
                capMaterial.mainTexture=null;
                capMaterial.color=new Color(.58f,.145f,.075f);
            }
            renderer.sharedMaterial=driverMaterial;
            var driver=new Actor(person);
            void Cap(Vector3 offset,Vector3 size){
                var hat=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hat.name="Кепка";hat.GetComponent<Collider>().enabled=false;Destroy(hat.GetComponent<Collider>());
                hat.transform.SetParent(driver.bone[12],false);
                hat.transform.rotation=person.rotation;
                hat.transform.position=driver.bone[12].position+person.TransformDirection(offset);
                hat.transform.localScale=Vector3.one;
                var scale=hat.transform.lossyScale;
                hat.transform.localScale=new Vector3(size.x/scale.x,size.y/scale.y,size.z/scale.z);
                hat.GetComponent<MeshRenderer>().sharedMaterial=capMaterial;
            }
            Cap(new Vector3(0,.185f,0),new Vector3(.212f,.14f,.246f));
            Cap(new Vector3(0,.17f,.117f),new Vector3(.195f,.018f,.145f));
            driver.SeatedShadow(true);
            foreach(var part in person.GetComponentsInChildren<Transform>())part.gameObject.layer=SmallLayer;
            people.Add(car,driver);
            person.localScale=Vector3.one*.91f;
            bool high=car.bounds.size.z>5;
            driver.Place(car.transform.TransformPoint(Seat(high)),car.transform.rotation*Quaternion.Euler(0,180,0),1,4);
        }
    }
    void OnDestroy(){if(driverMaterial)Destroy(driverMaterial);if(capMaterial)Destroy(capMaterial);}
    static Vector3 Seat(bool high)=>high?new Vector3(.65f,1.98f,-1.94f):new Vector3(.44f,.555f,-.04f);
    Vector3 World(float x,float y,float z)=>driving.transform.TransformPoint(x,y,z);
    Quaternion Turn(float degrees)=>driving.transform.rotation*Quaternion.Euler(0,degrees,0);
    static float Blend(float t,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));
    void BeginEntry(HighwayTraffic car){
        door=car.transform.Find("DriverDoor");
        if(!door)return;
        truck=car.bounds.size.z>5;seat=Seat(truck);seatZ=seat.z;
        sideX=door.localPosition.x;
        var t=car.transform;
        var start=t.InverseTransformPoint(transform.position);start.y=.035f;
        route.Clear();route.Add(start);
        float end=car.bounds.size.z/2+.64f;
        if(start.x<sideX+.36f){
            float z=start.z<0?-end:end;
            if(start.x<0 && Mathf.Abs(start.z)<end)route.Add(new Vector3(-sideX-.63f,.035f,z));
            route.Add(new Vector3(sideX+.65f,.035f,z));
        }
        route.Add(new Vector3(sideX+.57f,.035f,seatZ+.46f));
        float length=0;
        for(int i=1;i<route.Count;i++){
            var a=t.TransformPoint(route[i-1]);var b=t.TransformPoint(route[i]);
            length+=Vector3.Distance(a,b);
            foreach(var hit in Physics.CapsuleCastAll(a+Vector3.up*.37f,a+Vector3.up*1.45f,.29f,(b-a).normalized,(b-a).magnitude))
                if(hit.collider!=body && hit.collider!=car.bounds){Notify("Подойди со стороны двери");return;}
        }
        foreach(var blocker in Physics.OverlapBox(t.TransformPoint(sideX+.89f,1,seatZ+.22f),new Vector3(.63f,.79f,1.05f),t.rotation)){
            if(blocker==body || blocker==car.bounds)continue;
            Notify("Дверь заблокирована");return;
        }
        camStart=view.transform.position;camStartRotation=view.transform.rotation;
        driving=car;candidate=null;hull=car.bounds;
        people.TryGetValue(car,out occupant);
        car.driven=car.parked=true;
        walkDuration=length/3.3f;entryTime=0;
        entryEnd=walkDuration+2.36f+(occupant!=null?1.62f:0);
        boarding=true;body.enabled=false;
        roadSpeed=steering=vertical=grace=queued=impact=air=0;
        velocity=Vector3.zero;leaving=false;noticeUntil=0;
        Capture(true);
    }
    void Board(){
        entryTime+=Time.deltaTime;
        float t=entryTime-walkDuration;
        if(t<0){
            float remaining=entryTime*3.3f;
            for(int i=1;i<route.Count;i++){
                var d=route[i]-route[i-1];
                if(remaining>d.magnitude && i<route.Count-1){remaining-=d.magnitude;continue;}
                transform.position=driving.transform.TransformPoint(route[i-1]+Vector3.ClampMagnitude(d.normalized*remaining,d.magnitude));
                if(d.sqrMagnitude>.0001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(driving.transform.TransformDirection(d)),Time.deltaTime*850);
                break;
            }
            gait=1;sprint=.37f;phase=Mathf.Repeat(phase+Time.deltaTime*1.53f,1);Pose(2.14f);
            return;
        }
        model.localPosition=origin;
        float open=Blend(t,.28f,.94f),take=Blend(t,1.19f,2.07f);
        float climb=t-(occupant!=null?2.56f:.94f);
        float sit=Blend(climb,.15f,1.03f),close=Blend(climb,.94f,1.42f);
        door.localRotation=Quaternion.Euler(0,74f*open*(1-close),0);
        Vector3 hip=new Vector3(sideX+.57f+.31f*open,.827f,seatZ+.46f+.18f*open);
        float angle=-105,lean=Blend(t,0,.22f)*(truck?0:17);
        if(occupant!=null){
            float grip=Blend(t,.93f,1.21f),release=Blend(t,2.04f,2.53f);
            hip+=new Vector3(-.51f*grip+1.02f*take-.94f*release,truck?.65f*(grip-take):-.13f*(grip-take),-.29f*grip+.74f*take-.67f*release);
            angle=-105-30*grip+52*take-29*release;
            lean+=(truck?6:26)*grip-43*take+13*release;
            float spin=Blend(t,1.12f,1.74f),drop=Blend(t,1.89f,2.39f);
            var outPos=Vector3.Lerp(seat,new Vector3(sideX+1.16f,truck?1.59f:.83f,seatZ+.05f),take);
            outPos+=new Vector3(.7f*drop,(truck?-1.12f:-.36f)*drop,.1f*drop);
            if(take>.48f)occupant.SeatedShadow(false);
            occupant.root.localScale=Vector3.one*Mathf.Lerp(.91f,1,spin);
            occupant.Place(driving.transform.TransformPoint(outPos),Turn(180-113*spin),1-Blend(t,1.42f,1.99f),5+29*spin+21*drop,0,drop);
            if(drop>0)occupant.Brace(drop);
        }
        float tuck=Blend(climb,.02f,.46f)*(1-Blend(climb,.7f,1.07f));
        float hoist=truck?Blend(climb,-.06f,.39f)*(1-sit):0;
        hip=Vector3.Lerp(hip,seat,sit);
        hip+=new Vector3(-.2f,.53f,0)*hoist;
        hip+=new Vector3(0,(truck?.27f:-.12f)*tuck,-.19f*tuck);
        float facing=Mathf.LerpAngle(angle,-180,Blend(climb,.15f,.95f));
        var targetRotation=Turn(facing);
        if(t<.24f)targetRotation=Quaternion.RotateTowards(transform.rotation,targetRotation,Time.deltaTime*900);
        if(sit>.37f)hero.SeatedShadow(true);
        model.localScale=baseScale*Mathf.Lerp(1,.91f,sit);
        hero.Place(driving.transform.TransformPoint(hip),targetRotation,sit,Mathf.Lerp(lean,3,sit)+26*tuck,0,.5f*tuck+(!truck && occupant!=null?.86f*(Blend(t,.93f,1.21f)-take):0));
        if(truck){
            float step=Blend(t,.89f,1.15f)*(1-Blend(t,1.36f,1.93f));
            if(occupant==null)step=0;
            step=Mathf.Max(step,Blend(climb,-.1f,.17f)*(1-Blend(climb,.41f,.69f)));
            if(step>.05f && sit<.45f)hero.StepUp(step);
        }
        var handle=door.TransformPoint(.07f,truck?2.15f:.85f,truck?1.36f:1.10f);
        hero.Reach(0,handle,Blend(t,.02f,.27f)*(1-Blend(t,.66f,.94f)));
        if(occupant!=null){
            float grab=Blend(t,.91f,1.22f)*(1-Blend(t,1.93f,2.18f));
            for(int i=0;i<2;i++)hero.Reach(i,Vector3.Lerp(occupant.bone[6+i].position,occupant.bone[1].position,truck?.66f:.3f),grab);
        }
        hero.Reach(0,door.TransformPoint(-.06f,truck?2.19f:.88f,.72f),Blend(climb,.63f,.97f)*(1-Blend(climb,1.22f,1.42f)));
        if(entryTime<entryEnd)return;
        door.localRotation=Quaternion.identity;
        if(occupant!=null){
            people.Remove(driving);
            occupant.root.SetParent(null,true);
            StartCoroutine(Recover(occupant,driving.transform.right));occupant=null;
        }
        boarding=false;
        Enter(driving);
    }
    IEnumerator Recover(Actor driver,Vector3 direction){
        Vector3 start=driver.bone[0].position;
        for(float t=0;t<7;t+=Time.deltaTime){
            float rise=Blend(t,.25f,1.03f),run=Mathf.Max(0,t-1);
            var p=start+direction*run*2.5f;p.y=Mathf.Lerp(start.y,.805f,rise);
            driver.Place(p,Quaternion.LookRotation(direction),0,Mathf.Lerp(55,11,rise),Mathf.Sin(run*10),1-rise);
            if(t<1)driver.Brace(1-rise);
            yield return null;
        }
        Destroy(driver.root.gameObject);
    }
    void EntryCamera(){
        float u=Blend(entryTime,0,.66f);
        var focus=World(sideX+.46f,truck?1.68f:1,seatZ);
        if(entryTime<walkDuration)focus=Vector3.Lerp(transform.position+Vector3.up,focus,Blend(entryTime,0,walkDuration));
        var pos=focus+driving.transform.TransformDirection(new Vector3(truck?5.75f:4.6f,truck?1.33f:.96f,2.72f));
        var rot=Quaternion.LookRotation(focus-pos);
        float end=Blend(entryTime,entryEnd-.55f,entryEnd);
        var follow=Turn(180)*Quaternion.Euler(truck?15:13,0,0);
        var back=driving.transform.position+Vector3.up*(truck?2.46f:1.34f)-follow*Vector3.forward*(truck?10.4f:7.6f);
        view.transform.SetPositionAndRotation(Vector3.Lerp(camStart,Vector3.Lerp(pos,back,end),u),Quaternion.Slerp(camStartRotation,Quaternion.Slerp(rot,follow,end),u));
    }
}
