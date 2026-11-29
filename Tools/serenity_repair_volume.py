"""Create a clean copy of the existing volume profile; preserve the original asset."""
import re
from serenity_audit import ROOT, DOCUMENT, documents, value
from serenity_phase1_migrate import write_text

OLD_GUID = "ab09877e2e707104187f6f83e2f62510"
NEW_GUID = "a6c165467c5546888190679730a62f07"
MISSING_GUIDS = {
    "60f3b30c03e6ba64d9a27dc9dba8f28d", "0fd9ee276a1023e439cf7a9c393195fa",
    "5a00a63fdd6bd2a45ab1f2d869305ffd", "74955a4b0b4243bc87231e8b59ed9140"
}


def main():
    assert (ROOT / "Backups/SerenityPeaks-20261011-Phase1/authoring-before.zip").is_file()
    original = ROOT / "Assets/Settings/DefaultVolumeProfile.asset"
    target = ROOT / "Assets/Settings/SerenityDefaultVolumeProfile.asset"
    source = original.read_text(encoding="utf-8-sig")
    docs = documents(source)
    bad = {i for k,i,b in docs if value(b, "m_Script") == "{fileID: 0}" or
           any(guid in (value(b, "m_Script") or "") for guid in MISSING_GUIDS)}
    assert len(bad) == 9, "Unexpected source profile; review before repairing"
    headers = list(DOCUMENT.finditer(source))
    result = [source[:headers[0].start()]]
    preserved = 0
    for header, (kind, file_id, body) in zip(headers, docs):
        if file_id in bad:
            continue
        if file_id == "11400000":
            body = body.replace("m_Name: DefaultVolumeProfile", "m_Name: SerenityDefaultVolumeProfile")
            for bad_id in bad:
                body = re.sub(r"^  - \{fileID: " + bad_id + r"\}\n", "", body, flags=re.M)
        else:
            preserved += 1
        result.extend((header[0], body))
    output = "".join(result)
    if target.exists():
        assert target.read_text(encoding="utf-8-sig") == output, "Refusing to overwrite an edited repaired profile"
    else:
        write_text(target, output)
        write_text(ROOT / (str(target.relative_to(ROOT)) + ".meta"),
                   f"fileFormatVersion: 2\nguid: {NEW_GUID}\nNativeFormatImporter:\n  externalObjects: {{}}\n"
                   "  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    settings = ROOT / "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"
    text = settings.read_text(encoding="utf-8-sig")
    assert text.count(OLD_GUID) + text.count(NEW_GUID) == 1
    write_text(settings, text.replace(OLD_GUID, NEW_GUID))
    print(f"Assigned repaired default profile; {preserved} valid components preserved, {len(bad)} unavailable subassets omitted from COPY.")


if __name__ == "__main__":
    main()
