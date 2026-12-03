"""Check actual Windows build structure and its BuildReport; never starts a player."""
from pathlib import Path
import argparse
import datetime
import hashlib
import json

ROOT = Path(__file__).resolve().parents[1]

def digest(path):
    h = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            h.update(block)
    return h.hexdigest()

def inspect_build(root=ROOT):
    root = root.resolve()
    allowed = Path(r"D:\UNITY").resolve()
    if not root.is_relative_to(allowed):
        raise ValueError("Project must remain inside D:\\UNITY.")
    out = root / "Builds" / "Windows"
    report_path = root / "Evidence" / "Chapter" / "windows-build.json"
    exe = out / "SecondPerson.exe"
    data = out / "SecondPerson_Data"
    issues = []
    report = None
    files = []

    def required(path):
        if not path.is_file() or path.stat().st_size == 0:
            issues.append("Missing or empty: " + str(path))
            return False
        files.append({
            "path": str(path.relative_to(out)),
            "bytes": path.stat().st_size,
            "sha256": digest(path),
        })
        return True

    if report_path.is_file():
        try:
            report = json.loads(report_path.read_text(encoding="utf-8-sig"))
            if report.get("result") != "Succeeded" or report.get("totalErrors") != 0:
                issues.append("The recorded Unity BuildReport is not Succeeded with zero errors.")
            if report.get("scene") != "Assets/SecondPerson/Scenes/ChapterOne.unity":
                issues.append("The BuildReport is not for the complete ChapterOne scene.")
            if Path(report.get("output", "")).resolve() != exe.resolve():
                issues.append("The BuildReport output does not match this player.")
            if not report.get("exeExists") or not report.get("finishedUtc"):
                issues.append("The BuildReport does not establish a completed player build.")
        except (ValueError, OSError, TypeError) as error:
            issues.append("Invalid BuildReport: " + str(error))
    else:
        issues.append("Missing actual Unity BuildReport: " + str(report_path))

    if required(exe):
        with exe.open("rb") as stream:
            if stream.read(2) != b"MZ":
                issues.append("SecondPerson.exe is not a Windows PE executable.")
    required(out / "UnityPlayer.dll")
    required(data / "boot.config")
    if (data / "data.unity3d").is_file():
        required(data / "data.unity3d")
    else:
        required(data / "globalgamemanagers")
        required(data / "level0")
    backend = "unidentified"
    if (out / "GameAssembly.dll").is_file():
        backend = "IL2CPP"
        required(out / "GameAssembly.dll")
        required(data / "il2cpp_data" / "Metadata" / "global-metadata.dat")
    elif (out / "MonoBleedingEdge").is_dir():
        backend = "Mono"
        required(out / "MonoBleedingEdge" / "EmbedRuntime" / "mono-2.0-bdwgc.dll")
        required(data / "Managed" / "Assembly-CSharp.dll")
    else:
        issues.append("Neither MonoBleedingEdge nor the IL2CPP runtime is present.")

    return {
        "checkedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "passed": not issues,
        "root": str(root),
        "buildRoot": str(out),
        "backend": backend,
        "buildReport": str(report_path),
        "buildReportSha256": digest(report_path) if report_path.is_file() else None,
        "buildFinishedUtc": report.get("finishedUtc") if report else None,
        "buildWarnings": report.get("totalWarnings") if report else None,
        "files": files,
        "issues": issues,
        "scope": "Passive build structure / core-file hashes / existing Unity BuildReport only. Does not prove source freshness, successful startup, gameplay, native input or performance."
    }

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write-evidence", action="store_true")
    args = parser.parse_args()
    result = inspect_build()
    if args.write_evidence:
        target = ROOT / "Evidence" / "Chapter" / "windows-package-check.json"
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False, indent=2))
    raise SystemExit(0 if result["passed"] else 1)

if __name__ == "__main__":
    main()