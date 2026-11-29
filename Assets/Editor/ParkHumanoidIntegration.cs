using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SerenityPeaks;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ParkHumanoidIntegration
{
    [MenuItem("VirtualParkVR/Characters/Build controller for selected humanoid profile")]
    public static void BuildSelected()
    {
        var profile = Selection.activeObject as ParkHumanoidProfile;
        if (profile == null) { Debug.LogWarning("Select a ParkHumanoidProfile asset first."); return; }
        try { BuildController(profile); }
        catch (Exception e) { Debug.LogWarning(e.Message, profile); }
    }

    public static AnimatorController BuildController(ParkHumanoidProfile profile)
    {
        if (profile == null || profile.characterPrefab == null || profile.idle == null)
            throw new InvalidOperationException("Assign the character prefab and a real Humanoid Idle clip first. No empty controller was created.");
        var rig = profile.characterPrefab.GetComponentInChildren<Animator>(true);
        if (rig == null || rig.avatar == null || (!rig.avatar.isHuman && !profile.matchingGenericRig) || !rig.avatar.isValid)
            throw new InvalidOperationException("The prefab requires a valid Humanoid Avatar. Configure the FBX Rig before continuing.");
        var clips = new[] { profile.idle, profile.walking, profile.sitting, profile.talking,
            profile.waving, profile.lookingAround, profile.takingPhotographs };
        foreach (var clip in clips.Where(c => c != null))
        {
            if (clip.legacy || (!clip.isHumanMotion && !profile.matchingGenericRig))
                throw new InvalidOperationException(clip.name + " is not an imported Humanoid clip.");
            if (profile.matchingGenericRig && AnimationUtility.GetCurveBindings(clip).Any(b =>
                b.type == typeof(Transform) && !string.IsNullOrEmpty(b.path) && rig.transform.Find(b.path) == null))
                throw new InvalidOperationException(clip.name + " contains bone paths absent from the selected Generic rig.");
        }
        var path = AssetDatabase.GetAssetPath(profile);
        var controllerPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, null) + "_Animator.controller");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Greet", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Activity", AnimatorControllerParameterType.Int);
        var machine = controller.layers[0].stateMachine;
        var locomotion = machine.AddState("Idle and walking");
        machine.defaultState = locomotion;
        if (profile.walking == null) locomotion.motion = profile.idle;
        else
        {
            var blend = new BlendTree { name = "Grounded speed", blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(profile.idle, 0);
            blend.AddChild(profile.walking, profile.walkSpeed);
            locomotion.motion = blend;
        }
        var activities = new Dictionary<int, AnimatorState>();
        AddActivity(1, "Sitting", profile.sitting);
        AddActivity(2, "Looking around", profile.lookingAround);
        AddActivity(3, "Taking photographs", profile.takingPhotographs);
        AddActivity(4, "Social conversation", profile.talking);
        var talk = profile.talking != null ? machine.AddState("Talking") : machine.AddState("Conversational idle");
        talk.motion = profile.talking != null ? profile.talking : profile.idle;
        AnimatorState wave = null;
        if (profile.waving != null) { wave = machine.AddState("Greeting"); wave.motion = profile.waving; }
        foreach (var state in new[] { locomotion }.Concat(activities.Where(a => a.Key != 1).Select(a => a.Value)))
        {
            if (wave != null)
            {
                var greeting = Transition(state, wave);
                greeting.AddCondition(AnimatorConditionMode.If, 0, "Greet");
                greeting.AddCondition(AnimatorConditionMode.If, 0, "Talking");
            }
            Transition(state, talk).AddCondition(AnimatorConditionMode.If, 0, "Talking");
        }
        Transition(talk, locomotion).AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
        if (wave != null)
        {
            Transition(wave, locomotion).AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
            var finish = Transition(wave, talk);
            finish.hasExitTime = true; finish.exitTime = .9f;
            finish.AddCondition(AnimatorConditionMode.If, 0, "Talking");
        }
        foreach (var pair in activities)
        {
            var enter = Transition(locomotion, pair.Value);
            enter.AddCondition(AnimatorConditionMode.Equals, pair.Key, "Activity");
            enter.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
            Transition(pair.Value, locomotion).AddCondition(AnimatorConditionMode.NotEqual, pair.Key, "Activity");
        }
        profile.controller = controller;
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + controllerPath + ". Assigned rig and clips were validated; older controllers were preserved.");
        return controller;

        void AddActivity(int id, string name, AnimationClip clip)
        {
            if (clip == null) return;
            var state = machine.AddState(name); state.motion = clip; activities.Add(id, state);
        }
    }

    static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to)
    {
        var transition = from.AddTransition(to);
        transition.duration = .22f;
        transition.hasFixedDuration = true;
        transition.hasExitTime = false;
        transition.canTransitionToSelf = false;
        return transition;
    }

    [MenuItem("CONTEXT/ParkVisitorController/Apply assigned humanoid profile")]
    static void ApplyAssigned(MenuCommand command)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Apply a character outside Play Mode."); return; }
        var visitor = command.context as ParkVisitorController;
        if (visitor == null) return;
        var so = new SerializedObject(visitor);
        var profile = so.FindProperty("profile").objectReferenceValue as ParkHumanoidProfile;
        if (profile == null || profile.characterPrefab == null || profile.controller == null || profile.idle == null)
        { Debug.LogWarning("Fill the profile and build its controller first.", visitor); return; }
        if (so.FindProperty("animator").objectReferenceValue != null)
        { Debug.LogWarning("This visitor already has an Animator. Inspect it before replacing it; no duplicate was made.", visitor); return; }
        var sourceAnimator = profile.characterPrefab.GetComponentInChildren<Animator>(true);
        if (sourceAnimator == null || sourceAnimator.avatar == null || !sourceAnimator.avatar.isValid || (!sourceAnimator.avatar.isHuman && !profile.matchingGenericRig))
        { Debug.LogWarning("A valid Humanoid Avatar is required.", visitor); return; }
        var visual = PrefabUtility.InstantiatePrefab(profile.characterPrefab, visitor.transform) as GameObject;
        Undo.RegisterCreatedObjectUndo(visual, "Add humanoid visitor visual");
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        var animator = visual.GetComponentInChildren<Animator>(true);
        animator.runtimeAnimatorController = profile.controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        so.FindProperty("animator").objectReferenceValue = animator;
        so.ApplyModifiedProperties();
        var placeholder = so.FindProperty("placeholderVisuals").objectReferenceValue as Transform;
        if (placeholder != null) { Undo.RecordObject(placeholder.gameObject, "Hide visitor stand-in"); placeholder.gameObject.SetActive(false); }
        var idle = so.FindProperty("placeholderIdle").objectReferenceValue as Behaviour;
        if (idle != null) { Undo.RecordObject(idle, "Disable stand-in motion"); idle.enabled = false; }
        EditorSceneManager.MarkSceneDirty(visitor.gameObject.scene);
        Debug.Log("Humanoid assigned. Check metres/scale, feet, materials and clip looping; enable patrol only after that visual check. Save the scene when satisfied.", visitor);
    }
}
