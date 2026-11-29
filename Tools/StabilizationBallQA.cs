using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using Newtonsoft.Json;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.InputSystem.XR;using SerenityPeaks;
public static class StabilizationBallQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();var manager=ball.Coordinator;var player=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;
        var cc=player.GetComponent<CharacterController>();var pos=player.transform.position;var rot=player.transform.rotation;var hp=head.localPosition;var hr=head.localRotation;var results=new List<object>();
        void Check(string name,bool pass,string detail=""){results.Add(new{name,pass,detail});}
        async Task Press(Key k){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));await Task.Delay(90);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(100);}
        void Place(){cc.enabled=false;player.transform.SetPositionAndRotation(new Vector3(ball.transform.position.x,.2f,ball.transform.position.z-1),Quaternion.identity);head.localPosition=Vector3.zero;head.rotation=Quaternion.LookRotation(ball.transform.position-head.position);cc.enabled=true;}
        try{
            driver.enabled=false;manager.Close();await Task.Delay(400);Place();await Task.Delay(150);manager.RefreshCandidate();Check("ball gets single prompt",manager.Candidate==ball);
            await Press(Key.E);await Task.Delay(600);Check("E pickup",ball.IsHeld&&ball.Body.isKinematic&&manager.Active==ball);
            var before=ball.Body.position;player.transform.position+=Vector3.right*.5f;await Task.Delay(300);Check("held ball follows player",Vector3.Distance(before,ball.Body.position)>.35f);
            head.rotation=Quaternion.identity;InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(MouseButton.Left));await Task.Delay(80);InputSystem.QueueStateEvent(Mouse.current,new MouseState());
            Check("mouse throws dynamic ball",!ball.IsHeld&&!ball.Body.isKinematic&&manager.Active==null&&ball.Body.linearVelocity.magnitude>1);
            before=ball.Body.position;int impacts=ball.ImpactCount;await Task.Delay(1300);Check("gravity and ground collisions",ball.ImpactCount>impacts&&Physics.Raycast(ball.Body.position,Vector3.down,.18f),ball.Body.position+" impacts="+(ball.ImpactCount-impacts));
            Check("physical displacement after throw",Vector3.Distance(before,ball.Body.position)>1);
            ball.Body.linearVelocity=Vector3.right*30;await Task.Delay(100);Check("speed bounded",ball.Body.linearVelocity.magnitude<=7.1f);
            int resets=ball.ResetCount;ball.Body.position=new Vector3(18,-5,-29);ball.Body.linearVelocity=Vector3.zero;await Task.Delay(2600);Check("lost ball resets once",ball.ResetCount==resets+1&&ball.Body.position.y>.2f);
            resets=ball.ResetCount;await Task.Delay(500);Check("normal resting ball does not reset",ball.ResetCount==resets);
            Place();await Task.Delay(350);Check("pickup after recovery",manager.TryBegin(ball));await Task.Delay(250);await Press(Key.Escape);Check("Escape drops and releases state",!ball.IsHeld&&!ball.Body.isKinematic&&manager.Active==null);
        }finally{manager.Close();cc.enabled=false;player.transform.SetPositionAndRotation(pos,rot);head.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;driver.enabled=tracking;InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());}
        File.WriteAllText("Reports/SerenityPeaks/Stabilization/ball-tests.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}

