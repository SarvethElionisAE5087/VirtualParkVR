using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem.XR;using Newtonsoft.Json;using SerenityPeaks;
public static class Phase5RecoveryQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();var original=ball.Body.position;int before=ball.ResetCount;
        ball.Body.position=new Vector3(25.3f,.4f,-29);ball.Body.linearVelocity=Vector3.zero;ball.Body.angularVelocity=Vector3.zero;
        await Task.Delay(11000);var result=new{name="inaccessible ball inside outer bounds recovers",passed=ball.ResetCount==before+1&&Vector3.Distance(ball.Body.position,new Vector3(18,.31f,-25.2f))<7,resets=ball.ResetCount-before,position=ball.Body.position.ToString()};
        ball.Body.position=original;ball.Body.linearVelocity=Vector3.zero;File.WriteAllText("Reports/SerenityPeaks/Phase5/recovery-test.json",JsonConvert.SerializeObject(result,Formatting.Indented));return JsonConvert.SerializeObject(result);
    }
    public static async Task<string> SeatedView(){
        var player=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var cam=Camera.main;var driver=cam.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;var cc=player.GetComponent<CharacterController>();
        var pos=player.transform.position;var rot=player.transform.rotation;var hp=cam.transform.localPosition;var hr=cam.transform.localRotation;var manager=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();var seat=UnityEngine.Object.FindObjectsByType<ParkSeat>().Single(s=>s.name=="Garden west bench");
        var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;float aspect=cam.aspect;
        try{driver.enabled=false;cc.enabled=false;player.transform.SetPositionAndRotation(seat.Exit.position,Quaternion.identity);cam.transform.localPosition=Vector3.zero;cam.transform.rotation=Quaternion.LookRotation(seat.Eye.position-cam.transform.position);cc.enabled=true;await Task.Delay(350);if(!manager.TryBegin(seat.GetComponent<BenchRestPoint>()))throw new Exception("Seat not reachable");await Task.Delay(800);
            cam.transform.rotation=seat.Eye.rotation*Quaternion.Euler(60,0,0);await Task.Delay(200);cam.targetTexture=rt;cam.aspect=1.6f;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes("Reports/SerenityPeaks/Phase5/player-seated.png",tex.EncodeToPNG());
        }finally{cam.targetTexture=old;cam.aspect=aspect;RenderTexture.active=active;manager.Close();player.enabled=false;cc.enabled=false;player.transform.SetPositionAndRotation(pos,rot);cam.transform.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;player.enabled=true;driver.enabled=tracking;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}return "Actual seated player camera rendered.";
    }
}
