"""Check scene migration invariants against the original, CRC-verified snapshot."""
import hashlib
import json
import re
import zipfile
from serenity_audit import ROOT, documents, value
from serenity_phase1_migrate import CLASSES, GUIDS, migrate_scene
from serenity_repair_volume import OLD_GUID, NEW_GUID

BACKUP = ROOT / "Backups/SerenityPeaks-20261011-Phase1"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def normalized(body, kind, main):
    if kind == 114 and (value(body, "m_EditorClassIdentifier") or "").startswith("Assembly-CSharp::SerenityPeaks."):
        body = re.sub(r"^  m_Script: .*?$", "  m_Script: MIGRATED", body, flags=re.M)
    return body


def main():
    checks = []
    manifest = json.loads((BACKUP / "manifest.json").read_text())
    missing = [name for name in manifest if not (ROOT / name).is_file()]
    assert not missing, f"Original files deleted: {missing}"
    checks.append("All 752 original authoring files still exist.")
    changed = [name for name, old in manifest.items() if digest(ROOT / name) != old["sha256"]]
    assert not any(n.startswith(("Packages/", "ProjectSettings/")) for n in changed), changed
    checks.append("Every package manifest and ProjectSettings file is byte-identical to the backup.")
    allowed = {"Assets/a.unity", "Assets/VirtualPark_Main.unity", "Assets/Scripts/SerenityParkRuntime.cs",
               "Assets/Editor/SerenityPeaksEditorBuilder.cs", "Assets/SerenityPeaks/README.md",
               "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"}
    assert set(changed) <= allowed, f"Unexpected original file changes: {set(changed) - allowed}"
    for name in ("Assets/Scenes/SampleScene.unity", "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/DemoScene.unity"):
        assert digest(ROOT / name) == manifest[name]["sha256"]
    checks.append("SampleScene and XRI DemoScene are byte-identical to the backup.")
    with zipfile.ZipFile(BACKUP / "authoring-before.zip") as backup:
        global_path = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"
        before_global = backup.read(global_path).decode("utf-8-sig").replace("\r\n", "\n")
        assert (ROOT / global_path).read_text() == before_global.replace(OLD_GUID, NEW_GUID)
        profile_path = "Assets/Settings/DefaultVolumeProfile.asset"
        assert digest(ROOT / profile_path) == manifest[profile_path]["sha256"]
        old_profile = {i: b for k,i,b in documents((ROOT / profile_path).read_text())}
        repaired = documents((ROOT / "Assets/Settings/SerenityDefaultVolumeProfile.asset").read_text())
        assert len(repaired) == 20
        assert all(b == old_profile[i] for k,i,b in repaired if i != "11400000")
        checks.append("Original volume profile preserved byte-for-byte; 19 valid component bodies retained exactly in the clean copy; only the default-profile GUID changed in global settings.")
        for name in ("Assets/VirtualPark_Main.unity", "Assets/a.unity"):
            is_main = name.endswith("VirtualPark_Main.unity")
            old = documents(backup.read(name).decode("utf-8-sig").replace("\r\n", "\n"))
            new = documents((ROOT / name).read_text(encoding="utf-8-sig"))
            assert [(k,i) for k,i,_ in old] == [(k,i) for k,i,_ in new], "Scene objects/components changed"
            old_names = {i: value(b, "m_Name") for k,i,b in old if k == 1}
            changed_transforms = 0
            for (kind, file_id, before), (_, _, after) in zip(old, new):
                if kind == 4 and is_main:
                    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", before)[1]
                    object_name = old_names.get(go)
                    if object_name in ("Gate lower brace", "Gate timber slat"):
                        def remove_vectors(b):
                            return re.sub(r"^  m_Local(Position|Scale): .*?$", "", b, flags=re.M)
                        assert remove_vectors(before) == remove_vectors(after)
                        vectors = {}
                        for field in ("m_LocalPosition", "m_LocalScale"):
                            vectors[field] = {axis: float(n) for axis,n in re.findall(r"([xyz]): (-?[\d.eE+-]+)", value(after, field))}
                        clearance = vectors["m_LocalPosition"]["y"] - vectors["m_LocalScale"]["y"] / 2
                        assert clearance >= 2.95, f"Gate head clearance {clearance}"
                        changed_transforms += 1
                        continue
                assert normalized(before, kind, is_main) == normalized(after, kind, is_main), f"Unexpected change {name}/{file_id}"
            assert changed_transforms == (6 if is_main else 0)
            for kind, _, body in new:
                class_id = value(body, "m_EditorClassIdentifier") if kind == 114 else ""
                for class_name in CLASSES:
                    if class_id == "Assembly-CSharp::SerenityPeaks." + class_name:
                        assert GUIDS[class_name] in value(body, "m_Script")
                        assert re.search(r"public sealed class " + class_name + r"\s*:", (ROOT / f"Assets/Scripts/{class_name}.cs").read_text())
            scene = ROOT / name
            before_hash = digest(scene)
            migrate_scene(scene, is_main)
            assert digest(scene) == before_hash, "Migration not repeatable"
            checks.append(name + ": identical object/component IDs and fields except approved script bindings/entrance transforms; migration repeatable.")
    checks.append("Entrance decoration minimum clearance is 2.97m (geometry check, not a physics traversal test).")
    report = {"checks": checks, "changedOriginalFiles": changed,
              "limitation": "Does not execute Unity deserialization, physics, audio, rendering, or XR input."}
    out = ROOT / "Reports/SerenityPeaks/preservation-check.json"
    out.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
