#requires -Version 7.0
[CmdletBinding()]
param([string]$VpkPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    function Invoke-BuildTool([string]$Tool, [string[]]$Arguments) {
        & $Tool @Arguments
        if ($LASTEXITCODE -ne 0) { throw "$Tool failed with exit code $LASTEXITCODE" }
    }
    $version = ([xml](Get-Content -Raw -LiteralPath MissGPT.csproj)).Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a stable semantic version.' }
    $dest = Join-Path $root "artifacts/$version"
    if (Test-Path -LiteralPath $dest) { throw "Output already exists: $dest" }
    if (!$VpkPath) { Invoke-BuildTool dotnet @('tool','restore') }
    Invoke-BuildTool dotnet @('restore','MissGPT.csproj','--locked-mode')
    Invoke-BuildTool dotnet @('publish','MissGPT.csproj','-c','Release','--no-restore','-o',"$dest/app")
    $names = @('MissGPT.exe','MissGPT.exe.config','Velopack.dll','Newtonsoft.Json.dll','LICENSE','ASSETS.md','THIRD-PARTY-NOTICES.md')
    $actual = (Get-ChildItem -LiteralPath "$dest/app" -Recurse -File).Name
    if (Compare-Object $names $actual) { throw 'Unexpected files in publication directory.' }
    $params = @('pack','--packId','MissGPT','--packVersion',$version,
        '--packDir',"$dest/app",'--mainExe','MissGPT.exe','--packAuthors','CaoWenzhao',
        '--packTitle','GPT小姐','--runtime','win-x64','--framework','net48',
        '--releaseNotes',"$root/RELEASE_NOTES.md",'--icon',"$root/assets/MissGPT.ico",
        '--outputDir',"$dest/packages",'--delta','None')
    if ($VpkPath) { Invoke-BuildTool $VpkPath $params }
    else { Invoke-BuildTool dotnet (@('tool','run','vpk','--') + $params) }
    Get-ChildItem -LiteralPath "$dest/packages" -File | Select-Object Name,Length
} finally { Pop-Location }
