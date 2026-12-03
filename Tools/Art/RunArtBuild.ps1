param([switch]$AuditOnly)
$ErrorActionPreference='Stop'
$project=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$workspace=Split-Path $project -Parent
$blender=Join-Path $workspace 'Tools\blender\blender-4.5.17-windows-x64\blender.exe'
if (!(Test-Path -LiteralPath $blender)) { throw '需要 Blender 4.5.17 LTS。见 Art/README.md 中官方来源。' }
Set-Location -LiteralPath $workspace
function Run-BlenderScript([string]$name) {
    $script=Join-Path $PSScriptRoot $name
    & $blender --background --factory-startup --python-exit-code 1 --python $script
    if ($LASTEXITCODE -ne 0) { throw "Blender 退出码 $LASTEXITCODE：$name" }
}
if (!$AuditOnly) {
    python (Join-Path $PSScriptRoot 'generate_material_textures.py')
    if ($LASTEXITCODE -ne 0) { throw '材质贴图生成失败。' }
    Run-BlenderScript 'build_lab_assets.py'
    Run-BlenderScript 'build_characters.py'
    Run-BlenderScript 'freeze_character_macros.py'
    python (Join-Path $PSScriptRoot 'export_unity_material_manifest.py')
    if ($LASTEXITCODE -ne 0) { throw '材质清单生成失败。' }
}
Run-BlenderScript 'audit_fbx.py'
Run-BlenderScript 'audit_and_preview_characters.py'
Run-BlenderScript 'assemble_lab_preview.py'
Run-BlenderScript 'finalize_assembly_source.py'
Run-BlenderScript 'repair_source_paths.py'
Write-Output 'Blender资源生成/离线验证结束。这不是Unity导入或运行验证。'


