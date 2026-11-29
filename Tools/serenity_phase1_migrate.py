"""Targeted, repeatable repair of the inspected scenes. Requires the verified snapshot."""
from pathlib import Path
import re
import uuid
from serenity_audit import ROOT, DOCUMENT, documents, value

CLASSES = ("WaterfallAudioProximity", "WaterSurfaceMotion", "ParkInfoChime", "ParkVisitorIdle")
GUIDS = {name: uuid.uuid5(uuid.NAMESPACE_URL, "serenity-peaks/runtime/" + name).hex for name in CLASSES}


def write_text(path, text):
    path.write_bytes(text.replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-8"))


def split_runtime():
    legacy = ROOT / "Assets/Scripts/SerenityParkRuntime.cs"
    source = legacy.read_text(encoding="utf-8-sig")
    if "public sealed class" not in source:
        assert all((legacy.parent / (name + ".cs")).is_file() for name in CLASSES)
        return
    for name in CLASSES:
        location = source.index("    public sealed class " + name)
        start = source.rfind("    /// <summary>", 0, location)
        opening = source.index("{", location)
        depth, end = 1, opening + 1
        while depth:
            depth += (source[end] == "{") - (source[end] == "}")
            end += 1
        target = legacy.parent / (name + ".cs")
        assert not target.exists(), f"Refusing to overwrite {target}"
        write_text(target, "using UnityEngine;\nusing UnityEngine.XR.Interaction.Toolkit;\n"
                   "using UnityEngine.XR.Interaction.Toolkit.Interactables;\n\n"
                   "namespace SerenityPeaks\n{\n" + source[start:end] + "\n}\n")
        write_text(Path(str(target) + ".meta"), f"fileFormatVersion: 2\nguid: {GUIDS[name]}\n")
    write_text(legacy, "// Components were moved to matching filenames in Phase 1.\n"
               "// Both saved park scenes now reference the explicit MonoScript GUIDs.\n"
               "// This file and its original meta are retained for preservation.\n")


def migrate_scene(path, repair_gate):
    text = path.read_text(encoding="utf-8-sig")
    matches = list(DOCUMENT.finditer(text))
    docs = documents(text)
    names = {i: value(b, "m_Name") for k,i,b in docs if k == 1}
    output = [text[:matches[0].start()]]
    rebound, gate = 0, 0
    for match, (kind, file_id, body) in zip(matches, docs):
        if kind == 114:
            class_id = value(body, "m_EditorClassIdentifier") or ""
            for name in CLASSES:
                if class_id == "Assembly-CSharp::SerenityPeaks." + name:
                    body, count = re.subn(r"^  m_Script: .*?$",
                        f"  m_Script: {{fileID: 11500000, guid: {GUIDS[name]}, type: 3}}", body, flags=re.M)
                    assert count == 1
                    rebound += 1
        if kind == 4 and repair_gate:
            obj = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)
            name = names.get(obj[1]) if obj else None
            if name in ("Gate timber slat", "Gate lower brace"):
                y = "3.35" if name == "Gate timber slat" else "3.05"
                body = re.sub(r"(m_LocalPosition: \{x: [^,]+, y: )[^,]+", r"\g<1>" + y, body)
                if name == "Gate timber slat":
                    body = re.sub(r"(m_LocalScale: \{x: [^,]+, y: )[^,]+", r"\g<1>0.45", body)
                gate += 1
        output.extend((match[0], body))
    assert rebound == 6, f"Unexpected runtime component count in {path}: {rebound}"
    assert gate == (6 if repair_gate else 0)
    write_text(path, "".join(output))
    print(f"{path.name}: {rebound} explicit script bindings; {gate} entrance transforms repaired")


if __name__ == "__main__":
    assert (ROOT / "Backups/SerenityPeaks-20261011-Phase1/authoring-before.zip").is_file(), "Snapshot required"
    split_runtime()
    migrate_scene(ROOT / "Assets/VirtualPark_Main.unity", True)
    migrate_scene(ROOT / "Assets/a.unity", False)
