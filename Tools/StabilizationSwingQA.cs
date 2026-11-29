using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using Newtonsoft.Json;using UnityEngine;using UnityEngine.InputSystem.XR;using SerenityPeaks;
public static class StabilizationSwingQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var player=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;
        var cc=player.GetComponent<CharacterController>();var pos=player.transform.position;var rot=player.transform.rotation;var hp=head.localPosition;var hr=head.localRotation;
        var manager=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();var swing=UnityEngine.Object.FindObjectsByType<ParkSwing>().Single(s=>s.name.EndsWith("2"));var seat=swing.GetComponent<ParkSeat>();var results=new List<object>();
        void Check(string name,bool pass,string detail=""){results.Add(new{name,pass,detail});}
        try{
            driver.enabled=false;manager.Close();cc.enabled=false;player.transform.SetPositionAndRotation(seat.Exit.position,Quaternion.identity);head.localPosition=Vector3.zero;head.rotation=Quaternion.LookRotation(seat.Eye.position-head.position);cc.enabled=true;await Task.Delay(350);
            Check("mount through existing coordinator",manager.TryBegin(seat.GetComponent<BenchRestPoint>()));await Task.Delay(800);
            float min=0,max=0,error=0,pitch=0;int frames=Time.frameCount;
            for(int i=0;i<65;i++){min=Mathf.Min(min,swing.Angle);max=Mathf.Max(max,swing.Angle);error=Mathf.Max(error,Vector3.Distance(head.position,seat.Eye.position));pitch=Mathf.Max(pitch,Vector3.Angle(player.transform.up,Vector3.up));await Task.Delay(80);}
            Check("limited arc moves both ways",min<-3&&max>3&&min>=-12.1f&&max<=12.1f,$"min={min:F2}, max={max:F2}, frames={Time.frameCount-frames}");
            Check("head follows moving seat",error<.06f,error.ToString());Check("Origin stays upright",pitch<.01f);
            manager.Close();await Task.Delay(3400);Check("slows before safe dismount",swing.AtRest&&player.CurrentSeat==null&&cc.enabled&&!seat.IsOccupied);
            Check("exit stays on fixed ground",Vector3.Distance(new Vector3(head.position.x,0,head.position.z),new Vector3(seat.Exit.position.x,0,seat.Exit.position.z))<.1f);
        }finally{manager.Close();player.enabled=false;cc.enabled=false;player.transform.SetPositionAndRotation(pos,rot);head.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;player.enabled=true;driver.enabled=tracking;}
        File.WriteAllText("Reports/SerenityPeaks/Stabilization/swing-tests.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}

