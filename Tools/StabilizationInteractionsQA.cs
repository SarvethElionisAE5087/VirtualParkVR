using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.InputSystem.XR;using UnityEngine.XR.Interaction.Toolkit;using UnityEngine.XR.Interaction.Toolkit.Interactors;using UnityEngine.XR.Interaction.Toolkit.Interactables;using Newtonsoft.Json;using SerenityPeaks;
public static class StabilizationInteractionsQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");var player=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var manager=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;
        var pos=player.transform.position;var rot=player.transform.rotation;var hp=head.localPosition;var hr=head.localRotation;var cc=player.GetComponent<CharacterController>();var results=new List<object>();
        var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();var game=UnityEngine.Object.FindAnyObjectByType<ParkBallGame>();var grab=ball.GetComponent<XRGrabInteractable>();var xrManager=UnityEngine.Object.FindAnyObjectByType<XRInteractionManager>();var interactor=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First();
        void Check(string name,bool pass,string detail=""){results.Add(new{name,pass,detail});}
        void Place(Vector3 floor,Vector3 focus){cc.enabled=false;player.transform.SetPositionAndRotation(floor,Quaternion.identity);head.localPosition=Vector3.zero;head.rotation=Quaternion.LookRotation(focus-head.position);cc.enabled=true;}
        try{
            driver.enabled=false;
            foreach(var seat in UnityEngine.Object.FindObjectsByType<ParkSeat>().Where(s=>!s.IsOccupied&&!s.GetComponent<ParkSwing>())){
                manager.Close();await Task.Delay(650);Place(seat.Exit.position,seat.Eye.position);await Task.Delay(300);bool begin=manager.TryBegin(seat.GetComponent<BenchRestPoint>());await Task.Delay(650);
                Check("seating and clear head: "+seat.name,begin&&Vector3.Distance(head.position,seat.Eye.position)<.05f);
                Check("ball grab blocked while seated: "+seat.name,!ball.Process(interactor,grab));
                manager.Close();await Task.Delay(650);Check("stand restores collision: "+seat.name,cc.enabled&&player.CanMount);
            }
            ball.RecoverLost();Place(new Vector3(19.3f,.2f,-25.2f),ball.transform.position);await Task.Delay(350);
            // Test the existing XRI selection event path, not physical controller tracking.
            Check("XR filter permits free player",ball.Process(interactor,grab));Check("XR target reachable before selection",manager.CanReach(ball),string.Join(",",Physics.RaycastAll(head.position,(ball.transform.position-head.position).normalized,Vector3.Distance(head.position,ball.transform.position)).Select(h=>h.collider.name)));
            xrManager.SelectEnter((IXRSelectInteractor)interactor,(IXRSelectInteractable)grab);
            Check("XRI grab shares coordinator and pauses child game",grab.isSelected&&manager.Active==ball&&game.Paused,"selected="+grab.isSelected+" active="+manager.Active+" ball="+ball.transform.position+" head="+head.position);
            if(grab.isSelected)xrManager.SelectExit((IXRSelectInteractor)interactor,(IXRSelectInteractable)grab);await Task.Delay(100);
            Check("XRI release clears activity",manager.Active==null&&!ball.IsHeld);
            await Task.Delay(350);ball.RecoverLost();Place(new Vector3(18,.2f,-24),ball.transform.position);await Task.Delay(150);Check("desktop pickup pauses children",manager.TryBegin(ball)&&game.Paused);
            ball.enabled=false;await Task.Delay(150);Check("disabled held ball restores physics and coordinator",!ball.IsHeld&&!ball.Body.isKinematic&&manager.Active==null);ball.enabled=true;Check("XR grab re-enabled after recovery",grab.enabled);
            Check("no duplicate rigs or managers",UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length==1&&UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>().Length==1&&UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1);
        }finally{manager.Close();player.enabled=false;cc.enabled=false;player.transform.SetPositionAndRotation(pos,rot);head.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;player.enabled=true;driver.enabled=tracking;ball.enabled=true;Check("XR grab re-enabled after recovery",grab.enabled);}
        File.WriteAllText("Reports/SerenityPeaks/Stabilization/integration-tests.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}




