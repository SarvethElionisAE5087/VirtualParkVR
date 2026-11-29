using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SerenityPeaks;

[InitializeOnLoad]
public static class CriticalBugPlayModeQA
{
    const string ReportPath = "Reports/SerenityPeaks/CriticalBugPlayModeQA.json";
    const string PendingKey = "SerenityPeaks.CriticalBugPlayModeQA.Pending";
    static readonly List<object> results = new List<object>();
    static bool hasFailures;

    static CriticalBugPlayModeQA()
    {
        if (SessionState.GetBool(PendingKey, false)) EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Start this check from Edit Mode.");
        var scene = SceneManager.GetSceneByPath("Assets/VirtualPark_Main.unity");
        if (!scene.IsValid() || !scene.isLoaded) EditorSceneManager.OpenScene("Assets/VirtualPark_Main.unity", OpenSceneMode.Single);
        results.Clear();
        hasFailures = false;
        SessionState.SetBool(PendingKey, true);
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.EnterPlaymode();
    }

    static async void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        SessionState.SetBool(PendingKey, false);
        bool passed = false;
        try
        {
            await RunChecks();
            passed = !hasFailures;
        }
        catch (Exception e)
        {
            results.Add(new { name = "runner exception", pass = false, detail = e.ToString() });
            hasFailures = true;
            Debug.LogException(e);
        }
        finally
        {
            try
            {
                var player = UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();
                var manager = UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
                if (manager) manager.Close();
                if (player && player.CurrentSeat) player.Stand();
                await Task.Delay(700);
                WriteReport();
            }
            catch (Exception e) { Debug.LogException(e); passed = false; }
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }

    static async Task RunChecks()
    {
        var player = UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();
        var manager = UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
        var origin = UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var driver = origin.Camera.GetComponent<TrackedPoseDriver>();
        var cc = origin.GetComponent<CharacterController>();
        var providers = origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(true);
        var providerStates = providers.Select(p => p.enabled).ToArray();
        var savedRoot = origin.transform.position;
        var savedRotation = origin.transform.rotation;
        var savedHead = origin.Camera.transform.localPosition;
        var savedHeadRotation = origin.Camera.transform.localRotation;
        bool tracking = driver && driver.enabled;
        var allSeats = UnityEngine.Object.FindObjectsByType<ParkSeat>().Where(s => !s.GetComponent<ParkSwing>()).ToArray();
        var cycleSeats = allSeats.Where(s => s && s.isActiveAndEnabled && !s.IsOccupied && s.GetComponent<BenchRestPoint>()).ToArray();
        Add("one XR Origin, one coordinator, no duplicate listener", UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length == 1 && UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>().Length == 1 && UnityEngine.Object.FindObjectsByType<AudioListener>().Count(a => a.isActiveAndEnabled) == 1);
        Add("designated bench seats configured", cycleSeats.Length >= 2, "available benches=" + cycleSeats.Length + "; total benches=" + allSeats.Length);
        driver.enabled = false;
        manager.Close();

        // Trigger the real low-height recovery without changing the tracked camera pose.
        var recoveryTarget = player.GetType().GetField("recoverySpawn", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player) as Transform;
        var localHeadBeforeRecovery = origin.Camera.transform.localPosition;
        cc.enabled = false;
        origin.transform.position = new Vector3(savedRoot.x, -8.5f, savedRoot.z);
        cc.enabled = true;
        // The production threshold check runs in LateUpdate. Calling it directly avoids any artificial time step.
        typeof(ParkSeatedPlayer).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
        Add("low-altitude fall recovers to designated spawn", recoveryTarget && Vector3.Distance(origin.transform.position, recoveryTarget.position) < .001f, origin.transform.position.ToString("F3"));
        Add("recovery preserves tracked camera local pose", Vector3.Distance(localHeadBeforeRecovery, origin.Camera.transform.localPosition) < .001f);
        cc.enabled = false;
        origin.transform.SetPositionAndRotation(savedRoot, savedRotation);
        origin.Camera.transform.SetLocalPositionAndRotation(savedHead, savedHeadRotation);
        cc.enabled = true;
        if (recoveryTarget) Physics.SyncTransforms();
        await Task.Delay(250);

        var inputAsset = manager.GetType().GetField("interactionInputs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager) as InputActionAsset;
        var parkMap = inputAsset ? inputAsset.FindActionMap("Park", false) : null;
        var simulatorMap = inputAsset ? inputAsset.FindActionMap("SimulatorOverrides", false) : null;
        var uiMap = inputAsset ? inputAsset.FindActionMap("UI", false) : null;
        bool simulatorEnabled = simulatorMap != null && simulatorMap.enabled;
        bool uiEnabled = uiMap != null && uiMap.enabled;
        manager.enabled = false;
        await Task.Delay(80);
        manager.enabled = true;
        await Task.Delay(100);
        Add("interaction teardown preserves simulator and UI maps", (simulatorMap != null && simulatorMap.enabled == simulatorEnabled) && (uiMap != null && uiMap.enabled == uiEnabled));
        Add("Park interaction map re-enabled", parkMap != null && parkMap.enabled);

        for (int cycle = 0; cycle < 2; cycle++)
        {
            foreach (var seat in cycleSeats)
            {
                manager.Close();
                await Task.Delay(300);
                cc.enabled = false;
                origin.transform.SetPositionAndRotation(seat.Exit.position, seat.Exit.rotation);
                origin.Camera.transform.localPosition = Vector3.zero;
                origin.Camera.transform.rotation = Quaternion.LookRotation(seat.Eye.position - origin.Camera.transform.position);
                cc.enabled = true;
                await Task.Delay(120);
                manager.RefreshCandidate();
                var target = seat.GetComponent<BenchRestPoint>();
                bool candidate = manager.Candidate == target;
                Add($"cycle {cycle + 1} {seat.name}: reachable prompt candidate", candidate, "candidate=" + (manager.Candidate ? manager.Candidate.name : "none"));
                if (!candidate) continue;
                bool began = manager.TryBegin(target);
                await Task.Delay(650);
                bool seated = began && manager.Active == target && player.CurrentSeat == seat && !cc.enabled && providers.All(p => !p.enabled);
                Add($"cycle {cycle + 1} {seat.name}: coordinator sits and suspends locomotion", seated);
                if (!seated) { manager.Close(); await Task.Delay(650); continue; }
                manager.Close();
                await Task.Delay(650);
                Add($"cycle {cycle + 1} {seat.name}: close stands and releases occupancy", player.CurrentSeat == null && !seat.IsOccupied && cc.enabled && providers.Select((p, i) => p.enabled == providerStates[i]).All(v => v));
            }
        }
        Add("other benches remain available after cycles", cycleSeats.Where(s => s && s.isActiveAndEnabled).All(s => !s.IsOccupied && s.GetComponent<BenchRestPoint>().Available));
        Add("coordinator remains enabled after repeat cycles", manager.enabled);
        driver.enabled = tracking;
    }

    static void Add(string name, bool pass, string detail = "")
    {
        results.Add(new { name, pass, detail });
        if (!pass) hasFailures = true;
        if (!pass) Debug.LogError("Critical bug QA failed: " + name + " " + detail);
    }

    static void WriteReport()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, JsonConvert.SerializeObject(results, Formatting.Indented));
    }
}
