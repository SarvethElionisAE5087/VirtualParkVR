using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.InputSystem.XR;using Newtonsoft.Json;using SerenityPeaks;
public static class Phase6LivingQA {
 public static async Task<string> Run(){
  if(!Application.isPlaying)throw new Exception("Play Mode required");
  var journal=UnityEngine.Object.FindAnyObjectByType<ParkActivityJournal>();var fountain=UnityEngine.Object.FindAnyObjectByType<ParkFountain>();var manager=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();var view=UnityEngine.Object.FindAnyObjectByType<ParkDialogueView>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();var root=head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();var cc=root.GetComponent<CharacterController>();
  bool tracking=driver.enabled,collision=cc.enabled;var pos=head.localPosition;var rot=head.localRotation;var rp=root.transform.position;var rr=root.transform.rotation;var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();var muted=sources.Select(s=>s.mute).ToArray();var results=new List<object>();int frame=Time.frameCount;
  void Check(string name,bool pass,string detail=""){results.Add(new{name,pass,detail});File.WriteAllText("Reports/SerenityPeaks/Phase6/living-progress.json",JsonConvert.SerializeObject(results,Formatting.Indented));}
  void Place(Vector3 p,Vector3 focus){head.SetPositionAndRotation(p,Quaternion.LookRotation(focus-p));Physics.SyncTransforms();manager.RefreshCandidate();}
  async Task KeyPress(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(110);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(160);}
  async Task<float> Rms(){float peak=0;var data=new float[1024];for(int i=0;i<15;i++){AudioListener.GetOutputData(data,0);peak=Mathf.Max(peak,Mathf.Sqrt(data.Sum(v=>v*v)/data.Length));await Task.Delay(40);}return peak;}
  try{
   driver.enabled=false;cc.enabled=false;manager.Close();await Task.Delay(350);
   Check("journal begins with no completed actions",!journal.IsComplete("fountain-control")&&!journal.IsComplete("butterflies")&&!journal.IsComplete("playground"));int count=journal.CompletedCount;journal.Complete("unknown-missing-animal");Check("unknown objectives are ignored",journal.CompletedCount==count);
   Place(fountain.Focus+Vector3.left*2+Vector3.up*.25f,fountain.Focus);await Task.Delay(500);
   Check("proximity does not activate display",fountain.Activations==0&&!journal.IsComplete("fountain-control"));Check("fountain visit discovered",journal.IsComplete("fountain"));
   Check("fountain has reachable prompt",manager.Candidate==fountain&&manager.CanReach(fountain));await KeyPress(Key.E);Check("queued E starts display and completes action",manager.Active==fountain&&fountain.DisplayActive&&fountain.Activations==1&&journal.IsComplete("fountain-control"));
   var jet=fountain.transform.parent.GetComponentsInChildren<LineRenderer>().First();var before=jet.GetPosition(12);await Task.Delay(400);Check("water jet geometry animates",Vector3.Distance(before,jet.GetPosition(12))>.001f);
   int done=journal.CompletedCount;await Task.Delay(350);Check("holding proximity does not repeat trigger",fountain.Activations==1&&journal.CompletedCount==done);
   await KeyPress(Key.Escape);Check("Escape releases fountain interaction",manager.Active==null);
   var board=UnityEngine.Object.FindObjectsByType<ParkJournalBoard>().First(b=>b.name.Contains("Fountain"));Place(board.Focus+Vector3.left*2+Vector3.up*.2f,board.Focus);await Task.Delay(350);
   bool opened=manager.TryBegin(board);Check("journal opens seven live status pages",opened&&view.PanelVisible&&board.Dialogue.pages.Length==7&&board.Dialogue.pages.Any(p=>p.heading.Contains("COMPLETED")));
   if(opened){await KeyPress(Key.Enter);Check("journal page navigation works",manager.PageIndex==1);foreach(var t in view.GetComponentsInChildren<TMPro.TMP_Text>().Where(t=>t.gameObject.activeInHierarchy)){t.ForceMeshUpdate();Check("journal text fits: "+t.name,!t.isTextOverflowing);}await KeyPress(Key.Escape);}
   Check("journal closes",manager.Active==null&&!view.PanelVisible);
   foreach(var source in sources)source.mute=true;var audio=fountain.transform.parent.GetComponentsInChildren<AudioSource>().Single();audio.mute=false;Place(audio.transform.position+Vector3.left*2,audio.transform.position);await Task.Delay(1000);bool playingNear=audio.isPlaying;float near=await Rms();Place(audio.transform.position+Vector3.left*35,audio.transform.position);await Task.Delay(1400);float far=await Rms();Check("one assigned 3D fountain loop attenuates",audio.clip&&playingNear&&audio.spatialBlend==1&&near>.000001f&&far<near*.03f,"near="+near+" far="+far+" clip="+audio.clip);
   await Task.Delay(6000);Check("display returns to quiet flow",!fountain.DisplayActive&&jet.enabled);
   Check("simulation advanced",Time.frameCount>frame+100,"frames="+(Time.frameCount-frame));
  }finally{manager.Close();InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());root.transform.SetPositionAndRotation(rp,rr);head.SetLocalPositionAndRotation(pos,rot);cc.enabled=collision;driver.enabled=tracking;for(int i=0;i<sources.Length;i++)if(sources[i])sources[i].mute=muted[i];}
  var json=JsonConvert.SerializeObject(results,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Phase6/living-tests.json",json);return json;
 }
 static bool InHabitat(ParkButterfly b){var flowers=(Transform[])typeof(ParkButterfly).GetField("flowers",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(b);var center=flowers.Aggregate(Vector3.zero,(sum,t)=>sum+t.position)/flowers.Length;return Vector3.ProjectOnPlane(b.transform.position-center,Vector3.up).magnitude<1.6f&&b.transform.position.y>=flowers.Min(t=>t.position.y)-.02f;}
 public static async Task<string> Wildlife(){
  if(!Application.isPlaying)throw new Exception("Play Mode required");var butterflies=UnityEngine.Object.FindObjectsByType<ParkButterfly>();var journal=UnityEngine.Object.FindAnyObjectByType<ParkActivityJournal>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;var pos=head.position;var rot=head.rotation;var results=new List<object>();var initial=butterflies.Select(b=>b.Travelled).ToArray();var states=butterflies.ToDictionary(b=>b,b=>new HashSet<bool>());var animator=butterflies[0].GetComponentInChildren<Animator>();var bones=animator.GetComponentsInChildren<Transform>();var rotations=bones.Select(b=>b.localRotation).ToArray();float boneChange=0;int frame=Time.frameCount;
  try{driver.enabled=false;head.position=new Vector3(0,2,-22);
   for(int i=0;i<70;i++){foreach(var b in butterflies)states[b].Add(b.Resting);for(int j=0;j<bones.Length;j++)boneChange=Mathf.Max(boneChange,Quaternion.Angle(rotations[j],bones[j].localRotation));await Task.Delay(150);}
   results.Add(new{name="four butterflies move and use native wing animation",pass=butterflies.Length==4&&butterflies.Select((b,i)=>b.Travelled-initial[i]).All(d=>d>.2f)&&boneChange>2,detail="bone degrees="+boneChange,animals=butterflies.Select(b=>new{b.name,b.Flights,b.Travelled,restsAndFlies=states[b].Count==2}).ToArray()});
   var chosen=butterflies[0];for(int i=0;i<26;i++){head.position=chosen.transform.position+Vector3.back*2+Vector3.up*.3f;head.LookAt(chosen.transform);await Task.Delay(120);}results.Add(new{name="watching visible butterfly completes observation",pass=journal.IsComplete("butterflies")});
   int retreats=chosen.Retreats;for(int i=0;i<20;i++){head.position=chosen.transform.position+Vector3.back*.3f;head.LookAt(chosen.transform);await Task.Delay(120);}results.Add(new{name="close approach triggers retreat",pass=chosen.Retreats>retreats,detail="retreats="+chosen.Retreats});
   results.Add(new{name="visible butterfly model scale",pass=butterflies.All(b=>{var size=b.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size;return Mathf.Max(size.x,size.y,size.z)>.06f&&Mathf.Max(size.x,size.y,size.z)<.25f;})});
   results.Add(new{name="wildlife remains within flower habitats",pass=butterflies.All(b=>InHabitat(b))});
   results.Add(new{name="runtime frame advancement",pass=Time.frameCount>frame+100,detail="frames="+(Time.frameCount-frame)});
  }finally{head.SetPositionAndRotation(pos,rot);driver.enabled=tracking;}
  var json=JsonConvert.SerializeObject(results,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Phase6/wildlife-tests.json",json);return json;
 }
}
