using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using SerenityPeaks;

public static class Phase5SeatQA
{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var p=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;
        var manager=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();var cc=p.GetComponent<CharacterController>();
        var providers=p.GetComponentsInChildren<LocomotionProvider>(true);var enabled=providers.Select(x=>x.enabled).ToArray();
        var pos=p.transform.position;var rot=p.transform.rotation;var hp=head.localPosition;var hr=head.localRotation;
        var seat=UnityEngine.Object.FindObjectsByType<ParkSeat>().Single(s=>s.name=="Garden west bench");var target=seat.GetComponent<BenchRestPoint>();var results=new List<object>();
        void Check(string name,bool pass,string detail=""){results.Add(new{name,pass,detail});}
        async Task PressKey(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(90);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(90);}
        try{
            driver.enabled=false;manager.Close();cc.enabled=false;p.transform.SetPositionAndRotation(seat.Exit.position,seat.Exit.rotation);head.localPosition=Vector3.zero;head.rotation=Quaternion.LookRotation(seat.Eye.position-head.position);cc.enabled=true;await Task.Delay(350);
            manager.RefreshCandidate();Check("bench selected by range and gaze",manager.Candidate==target);
            await PressKey(Key.E);await Task.Delay(650);
            Check("E mounts bench",manager.Active==target && p.CurrentSeat==seat);
            Check("seated eye aligned",Vector3.Distance(head.position,seat.Eye.position)<.04f,head.position.ToString());
            Check("walking suspended",providers.All(x=>!x.enabled)&&!cc.enabled);
            Check("occupied seat unavailable",!target.Available&&!seat.TryOccupy(head));
            var baseline=head.position;head.localPosition+=Vector3.right*.08f;await Task.Delay(100);Check("tracked head offset remains free",Mathf.Abs(Vector3.Distance(baseline,head.position)-.08f)<.01f);head.localPosition-=Vector3.right*.08f;
            await PressKey(Key.Escape);await Task.Delay(650);
            Check("Escape safely stands",p.CurrentSeat==null&&!seat.IsOccupied&&manager.Active==null&&cc.enabled);
            Check("provider states restored",providers.Select((x,i)=>x.enabled==enabled[i]).All(x=>x));
            Check("standing floor at exit",Mathf.Abs(p.transform.position.y-seat.Exit.position.y)<.12f);
            cc.enabled=false;p.transform.position=seat.Exit.position;head.rotation=Quaternion.LookRotation(seat.Eye.position-head.position);cc.enabled=true;await Task.Delay(400);
            Check("can mount again",manager.TryBegin(target));await Task.Delay(650);p.enabled=false;await Task.Delay(150);
            Check("disabled component recovers controls",cc.enabled&&!seat.IsOccupied&&providers.Select((x,i)=>x.enabled==enabled[i]).All(x=>x));p.enabled=true;manager.Close();
            Check("NPC seats blocked",UnityEngine.Object.FindObjectsByType<ParkSeat>().Where(s=>s.name=="Lake east bank bench"||s.name=="Garden north bench").All(s=>s.IsOccupied&&!s.GetComponent<BenchRestPoint>().Available));
        }finally{manager.Close();p.Stand();await Task.Delay(650);driver.enabled=false;cc.enabled=false;p.transform.SetPositionAndRotation(pos,rot);head.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;driver.enabled=tracking;InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());}
        File.WriteAllText("Reports/SerenityPeaks/Phase5/seat-tests.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}

