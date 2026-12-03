"""Package user-facing instructions and notices beside a successful Windows build."""
from pathlib import Path
import shutil, json, datetime, hashlib
from VerifyWindowsBuild import inspect_build
root=Path(__file__).resolve().parents[1]
out=root/'Builds'/'Windows'
exe=out/'SecondPerson.exe'
if not exe.is_file() or exe.stat().st_size==0:
    raise SystemExit('Build the actual Windows player first; no placeholder package is created.')
check = inspect_build(root)
if not check["passed"]:
    raise SystemExit("Windows player packaging refused:\n" + "\n".join(check["issues"]))
notice=out/'Licenses'; notice.mkdir(exist_ok=True)
for src,name in [
 (root/'Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt','LiberationSans-OFL.txt'),
 (root/'Assets/SecondPerson/Common/Fonts/OFL-NotoSansSC.txt','OFL-NotoSansSC.txt'),
 (root/'Assets/SecondPerson/Art/Licenses/MakeHuman-CC0-1.0.txt','MakeHuman-CC0-1.0.txt'),
 (root/'Assets/SecondPerson/Art/Licenses/OriginalChapterAudio.md','OriginalChapterAudio.md'),
 (root/'Assets/SecondPerson/Art/ASSET_LICENSES.csv','ASSET_LICENSES.csv')]:
    shutil.copy2(src,notice/name)
shutil.copy2(root/'Docs/如何游玩.txt',out/'如何游玩.txt')
launcher=r'''param([switch]$Windowed)
$ErrorActionPreference='Stop'
$gameRoot=Split-Path -Parent $PSCommandPath
$env:TEMP=Join-Path $gameRoot 'Temp'
$env:TMP=$env:TEMP
$evidence=Join-Path $gameRoot 'Evidence'
New-Item -ItemType Directory -Force -Path $env:TEMP,$evidence|Out-Null
$log=Join-Path $evidence ('player-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.log')
$playerArgs=@('-logFile',('"'+$log+'"'),'-screen-width','1920','-screen-height','1080','-screen-fullscreen',$(if($Windowed){'0'}else{'1'}))
Start-Process -FilePath (Join-Path $gameRoot 'SecondPerson.exe') -WorkingDirectory $gameRoot -ArgumentList $playerArgs
'''
(out/'StartGame.ps1').write_text(launcher,encoding='utf-8-sig')
(out/'StartGame.cmd').write_text('@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0StartGame.ps1" %*\r\n',encoding='ascii')
(out/'README.txt').write_text('《第二人称》第一章《签字》\n\n双击 StartGame.cmd 开始游玩；它把日志、临时文件和存档保留在此游戏目录。\n请完整保留整个 Windows 文件夹，不能只复制 EXE。无需 Unity Editor、联网、API 或账号。\n\nWASD移动，Shift快走，鼠标环顾，E互动，Tab日志，Esc返回/暂停。\n具体玩法见 如何游玩.txt。角色基础素材、字体与音频来源见 Licenses。\n',encoding='utf-8-sig')
manifest={'packagedUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'exe':str(exe),'exeBytes':exe.stat().st_size,'exeSha256':hashlib.sha256(exe.read_bytes()).hexdigest(),'licenseFiles':sorted(p.name for p in notice.iterdir() if p.is_file()),'buildReportSha256':check['buildReportSha256'],'buildFinishedUtc':check['buildFinishedUtc'],'backend':check['backend'],'coreFiles':check['files'],'launcher':'StartGame.cmd','note':'This package manifest does not establish successful player startup or native input.'}
(out/'package-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(manifest,ensure_ascii=False,indent=2))
