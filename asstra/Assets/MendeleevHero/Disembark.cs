using UnityEngine;

public sealed partial class HeroMotor
{
    bool exiting;
    float exitTime, settle, exitYaw;
    Vector3 exitPosition;

    void BeginExit()
    {
        leaving=false;
        var car=driving.transform;
        var landing=World(sideX+.81f,.04f,seatZ+.18f);
        // Allow for the entire arc of the door and the driver's shoulders.
        int count=Physics.OverlapBoxNonAlloc(World(sideX+.87f,truck?1.59f:1.03f,seatZ-.29f),
            new Vector3(.82f,truck?1.49f:.93f,1.01f),hits,car.rotation,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){
            if(hits[i]==hull||hits[i]==body)continue;
            Notify("Дверь заблокирована. Переставь машину");return;
        }
        if(!Physics.Raycast(landing+Vector3.up*.26f,Vector3.down,out var ground,.57f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            Notify("Нет опоры под дверью");return;
        }
        exitPosition=ground.point+Vector3.up*.035f;
        exitYaw=car.eulerAngles.y+180;
        camStart=view.transform.position;camStartRotation=view.transform.rotation;
        settle=truck?1.97f:1.46f;
        exitTime=noticeUntil=0;
        exiting=true;
    }

    void ExitStep()
    {
        exitTime+=Time.deltaTime;
        float t=exitTime;
        float unlatch=Blend(t,.16f,.71f);
        float close=Blend(t,settle+.12f,settle+.67f);
        door.localRotation=Quaternion.Euler(0,74*unlatch*(1-close),0);
        float turn=Blend(t,.36f,.91f);
        float outside=Blend(t,.49f,truck?1.23f:1.12f);
        float down=Blend(t,truck?1.18f:.94f,settle);
        float recoil=Mathf.Sin(Mathf.PI*Blend(t,settle-.17f,settle+.15f));
        float straighten=Blend(t,settle+.54f,settle+.94f);
        float twist=Blend(t,settle-.31f,settle+.22f);
        float lean=Blend(t,.26f,.91f)*(1-down);
        float slide=Blend(t,settle-.18f,settle+.72f);
        var hips=Vector3.Lerp(seat,new Vector3(sideX+.56f,truck?1.53f:.64f,seatZ+.04f),outside);
        hips.y=Mathf.Lerp(hips.y,.828f,down)-recoil*(truck?.089f:.035f);
        hips.x+=.25f*slide;
        hips.z+=.14f*slide;
        float facing=truck?180+79*turn-32*twist:180-84*turn+124*twist;
        facing=Mathf.Lerp(facing,180,straighten);
        model.localScale=baseScale*Mathf.Lerp(.91f,1,down);
        hero.Place(driving.transform.TransformPoint(hips),Turn(facing),1-outside,
            4+lean*(truck?16:29)+recoil*15+close*8*(1-straighten));
        // Lower one leg first, keeping the other on the sill or running board.
        float bend=(1-down)*(truck?21:42)+recoil*(truck?28:17)+3;
        hero.StepOut(0,Blend(t,.42f,.98f),bend);
        hero.StepOut(1,Blend(t,.77f,truck?1.27f:1.36f),bend);
        if(truck && t>1.14f && t<settle){
            float step=Blend(t,1.14f,1.48f)*(1-Blend(t,1.57f,settle));
            hero.StepOut(0,1,bend+step*52);
            hero.Reach(1,World(sideX,2.31f,seatZ+.51f),step);
        }
        float push=Blend(t,0,.19f)*(1-Blend(t,.62f,1.03f));
        hero.Reach(0,door.TransformPoint(-.07f,truck?2.18f:.88f,.72f),push);
        float pull=Blend(t,settle-.18f,settle+.11f)*(1-Blend(t,settle+.60f,settle+.84f));
        hero.Reach(1,door.TransformPoint(.07f,truck?1.98f:.92f,truck?1.38f:1.14f),pull);
        if(down>.68f)hero.SeatedShadow(false);
        if(t<settle+.96f)return;

        door.localRotation=Quaternion.identity;
        transform.SetPositionAndRotation(exitPosition,Quaternion.Euler(0,exitYaw,0));
        model.localScale=baseScale;
        driving.driven=false;
        driving=null;exiting=false;
        yaw=exitYaw;pitch=12;radius=distance=4;
        phase=.25f;glance=0;wasGrounded=true;
        velocity=Vector3.zero;vertical=queued=grace=0;
        body.enabled=true;Pose(1.49f);
    }

    void ExitCamera()
    {
        float intro=Blend(exitTime,0,.58f);
        float outro=Blend(exitTime,settle+.42f,settle+.96f);
        var focus=World(sideX+.45f,truck?1.63f:1,seatZ);
        var side=focus+driving.transform.TransformDirection(new Vector3(truck?6:4.5f,1.07f,2.28f));
        var rot=Quaternion.Euler(12,exitYaw,0);
        var target=exitPosition+Vector3.up*1.46f+rot*new Vector3(.36f,0,-4);
        var pos=Vector3.Lerp(Vector3.Lerp(camStart,side,intro),target,outro);
        var aim=Quaternion.Slerp(Quaternion.Slerp(camStartRotation,Quaternion.LookRotation(focus-side),intro),rot,outro);
        view.transform.SetPositionAndRotation(pos,aim);
    }
}
