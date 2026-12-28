using UnityEngine;
using System.Runtime.InteropServices;

public sealed partial class HeroMotor
{
    bool touchMode,touchInteract,touchJump,touchBrake,touchRun;
    Vector2 touchLook;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern float StreetInput(int index);
    [DllImport("__Internal")] static extern void StreetHUD(int mode,int speed);
#endif
    void ReadWeb(ref Vector2 move)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        touchMode=StreetInput(8)>0;
        captured=!touchMode&&StreetInput(10)>0;
        if(touchMode==sharpView){Application.targetFrameRate=touchMode?30:60;ViewDistance();}
        if(!touchMode){
            touchInteract=touchJump=touchBrake=touchRun=touchRadio=false;
            // Without pointer lock the page sends drags with the left button.
            touchLook=new Vector2(StreetInput(2),StreetInput(3));
            return;
        }
        move=new Vector2(StreetInput(0),StreetInput(1));
        touchLook=new Vector2(StreetInput(2),StreetInput(3));
        touchInteract=StreetInput(4)>0;
        touchJump=StreetInput(5)>0;
        touchBrake=StreetInput(6)>0;
        touchRun=StreetInput(7)>0;
        touchRadio=StreetInput(9)>0;
        int mode=boarding||exiting?3:driving?2:candidate?(candidate.parked?1:4):0;
        StreetHUD(mode,Mathf.RoundToInt(SpeedKmh));
#endif
    }
}
