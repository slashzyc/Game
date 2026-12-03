"""Prepare a local Windows release ZIP after a verified real build; never publishes."""
from pathlib import Path
import argparse
import datetime
import json
import sys
import zipfile
from VerifyWindowsBuild import ROOT, inspect_build, digest

PUBLIC_FILES = {
    "SecondPerson.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
    "GameAssembly.dll", "WinPixEventRuntime.dll", "baselib.dll",
    "StartGame.ps1", "StartGame.cmd", "README.txt", "如何游玩.txt",
    "package-manifest.json",
}
PUBLIC_DIRS = {"SecondPerson_Data", "MonoBleedingEdge", "D3D12", "Licenses"}

def inspect_package():
    result = inspect_build()
    out = ROOT / "Builds" / "Windows"
    manifest_path = out / "package-manifest.json"
    issues = list(result["issues"])
    manifest = None
    if manifest_path.is_file():
        try:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
            exe = out / "SecondPerson.exe"
            if not exe.is_file() or manifest.get("exeSha256") != digest(exe):
                issues.append("Package manifest does not match the current EXE; rerun PackageWindows.py.")
            if manifest.get("buildReportSha256") != result["buildReportSha256"]:
                issues.append("Package manifest does not match the current BuildReport.")
            expected = {item["path"]: item["sha256"] for item in result["files"]}
            recorded = {item["path"]: item["sha256"] for item in manifest.get("coreFiles", [])}
            if expected != recorded:
                issues.append("Core build hashes changed since packaging; rerun PackageWindows.py.")
        except (ValueError, TypeError, KeyError) as error:
            issues.append("Invalid package manifest: " + str(error))
    else:
        issues.append("Run PackageWindows.py after building; package-manifest.json is missing.")
    required = {
        "StartGame.ps1", "StartGame.cmd", "README.txt", "如何游玩.txt",
        "Licenses/OFL-NotoSansSC.txt", "Licenses/LiberationSans-OFL.txt",
        "Licenses/MakeHuman-CC0-1.0.txt", "Licenses/OriginalChapterAudio.md",
        "Licenses/ASSET_LICENSES.csv",
    }
    for name in sorted(required):
        path = out / name
        if not path.is_file() or path.stat().st_size == 0:
            issues.append("Missing packaged instructions/notice: " + name)
    files = []
    if out.is_dir():
        for path in out.rglob("*"):
            if not path.is_file():
                continue
            relative = path.relative_to(out)
            if relative.parts[0] not in PUBLIC_DIRS and str(relative) not in PUBLIC_FILES:
                continue
            if path.is_symlink() or not path.resolve().is_relative_to(out.resolve()):
                issues.append("Symlink or external file excluded: " + relative.as_posix())
                continue
            if path.suffix.lower() in {".log", ".pdb", ".tmp", ".bak"}:
                continue
            files.append(path)
    result.update({
        "passed": not issues,
        "issues": issues,
        "candidateFiles": len(files),
        "candidateBytes": sum(path.stat().st_size for path in files),
        "excludedByDesign": ["UserData", "Evidence", "Temp", "Logs", "debug symbols", "unlisted root files/directories"],
        "scope": "Build/package integrity and local archive preparation only; no startup, gameplay, visual or performance acceptance. No upload or Git operation."
    })
    return result, files

def main():
    if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--create", action="store_true", help="Create a new local ZIP only if all package checks pass.")
    args = parser.parse_args()
    result, files = inspect_package()
    if not result["passed"]:
        print(json.dumps(result, ensure_ascii=False, indent=2))
        raise SystemExit(1)
    if not args.create:
        print(json.dumps(result, ensure_ascii=False, indent=2))
        return
    destination = ROOT / "Builds" / "ReleaseArtifacts"
    allowed = Path(r"D:\UNITY").resolve()
    if not destination.resolve().is_relative_to(allowed):
        raise SystemExit("Release artifacts must remain inside D:\\UNITY.")
    destination.mkdir(parents=True, exist_ok=True)
    stamp = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%d-%H%M%S-%f")
    archive = destination / ("SecondPerson-Chapter1-Windows-" + stamp + ".zip")
    base = ROOT / "Builds" / "Windows"
    with zipfile.ZipFile(archive, mode="x", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as packed:
        for path in sorted(files):
            packed.write(path, "SecondPerson-Chapter1/" + path.relative_to(base).as_posix())
    with zipfile.ZipFile(archive, mode="r") as packed:
        bad_member = packed.testzip()
        if bad_member is not None:
            raise RuntimeError("ZIP CRC validation failed: " + bad_member)
    result.update({
        "archive": str(archive),
        "archiveBytes": archive.stat().st_size,
        "archiveSha256": digest(archive),
        "zipCrcPassed": True,
        "createdUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "published": False,
    })
    archive.with_suffix(".json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False, indent=2))

if __name__ == "__main__":
    main()
