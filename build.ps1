<#
.SYNOPSIS
    Build FriendMemeTraits and its Qing compatibility layer,
    then optionally deploy the runtime files to RimWorld's local Mods folder.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\build.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\build.ps1 -Deploy

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\build.ps1 -RimWorldDir 'D:\SteamLibrary\steamapps\common\RimWorld' -WorkshopRoot 'D:\SteamLibrary\steamapps\workshop\content\294100'
#>
[CmdletBinding()]
param(
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',

    [string]$RimWorldDir = 'A:\steam\steamapps\common\RimWorld',

    [string]$WorkshopRoot = 'A:\steam\steamapps\workshop\content\294100',

    [string]$DotnetPath,

    [switch]$Deploy
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

function Find-DotnetSdk {
    param([string]$ExplicitPath)

    $candidates = New-Object 'System.Collections.Generic.List[string]'
    if ($ExplicitPath) { $candidates.Add($ExplicitPath) }

    $onPath = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($onPath -and $onPath.Source) { $candidates.Add($onPath.Source) }
    if ($env:DOTNET_ROOT) { $candidates.Add((Join-Path $env:DOTNET_ROOT 'dotnet.exe')) }
    $candidates.Add((Join-Path $env:LOCALAPPDATA 'dsh-dotnet\dotnet.exe'))
    $candidates.Add((Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'))
    $candidates.Add((Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'))

    foreach ($candidate in $candidates) {
        if (-not $candidate) { continue }
        if (-not (Test-Path -LiteralPath $candidate)) { continue }

        $sdks = & $candidate --list-sdks 2>$null
        if ($LASTEXITCODE -eq 0 -and ($sdks | Where-Object { $_ -match '^\d+\.' })) {
            return $candidate
        }
    }

    throw 'No .NET SDK found. Install .NET SDK 10 (the runtime alone is not enough) or pass -DotnetPath <path to dotnet.exe>.'
}

$dotnet = Find-DotnetSdk -ExplicitPath $DotnetPath
$harmonyAssembliesDir = Join-Path $WorkshopRoot '2009463077\1.7\Assemblies'
$qingTraitsAssembliesDir = Join-Path $WorkshopRoot '3660313939\1.7\Assemblies'

# The base project needs RimWorld + Harmony.
# The QingCompat project additionally needs QING_Traits.dll.
$requiredFiles = @(
    (Join-Path $RimWorldDir 'Assembly-CSharp.dll'),
    (Join-Path $RimWorldDir 'UnityStubs.dll'),
    (Join-Path $harmonyAssembliesDir '0Harmony.dll'),
    (Join-Path $qingTraitsAssembliesDir 'QING_Traits.dll')
)
foreach ($file in $requiredFiles) {
    if (-not (Test-Path -LiteralPath $file)) {
        throw "Required file not found: $file"
    }
}

$mainProject = Join-Path $modRoot 'Source\FriendMemeTraits.csproj'
$compatProject = Join-Path $modRoot 'Source.QingCompat\FriendMemeTraits.QingCompat.csproj'

Write-Host "dotnet SDK : $dotnet"
Write-Host "RimWorld   : $RimWorldDir"
Write-Host "QING_Traits: $qingTraitsAssembliesDir"
Write-Host ''
Write-Host '=== [1/2] FriendMemeTraits ==='

& $dotnet build $mainProject -c $Configuration --nologo `
    "-p:RimWorldDir=$RimWorldDir" `
    "-p:HarmonyAssembliesDir=$harmonyAssembliesDir"
if ($LASTEXITCODE -ne 0) {
    throw "Main project build failed (exit code $LASTEXITCODE)."
}

Write-Host ''
Write-Host '=== [2/2] Qing compatibility layer ==='

& $dotnet build $compatProject -c $Configuration --nologo `
    "-p:RimWorldDir=$RimWorldDir" `
    "-p:HarmonyAssembliesDir=$harmonyAssembliesDir" `
    "-p:QingTraitsAssembliesDir=$qingTraitsAssembliesDir"
if ($LASTEXITCODE -ne 0) {
    throw "QingCompat project build failed (exit code $LASTEXITCODE)."
}

$mainDll = Join-Path $modRoot '1.7\Assemblies\FriendMemeTraits.dll'
$compatDll = Join-Path $modRoot '1.7-QingCompat\Assemblies\FriendMemeTraits.QingCompat.dll'
foreach ($dll in @($mainDll, $compatDll)) {
    if (-not (Test-Path -LiteralPath $dll)) {
        throw "Build succeeded but the expected output was not found: $dll"
    }
}

Write-Host ''
Write-Host "Main DLL   : $mainDll"
Write-Host "Compat DLL : $compatDll"
Write-Host 'Build OK.'

if ($Deploy) {
    $modsDir = Join-Path $RimWorldDir 'Mods'
    $destination = Join-Path $modsDir 'FriendMemeTraits'

    if (-not (Test-Path -LiteralPath $modsDir)) {
        throw "Mods directory not found: $modsDir"
    }

    if (Test-Path -LiteralPath $destination) {
        $resolved = (Resolve-Path -LiteralPath $destination).Path
        $expectedParent = (Resolve-Path -LiteralPath $modsDir).Path.TrimEnd('\')
        if ((Split-Path -Parent $resolved) -ne $expectedParent -or (Split-Path -Leaf $resolved) -ne 'FriendMemeTraits') {
            throw "Refusing to remove an unexpected path: $resolved"
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }

    # 部署清单在 Deploy/files.txt（一行一项，相对仓库根目录）；改清单比改脚本方便。
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    $deployList = @('About', 'Textures', '1.7', '1.7-QingCompat', 'Languages', 'README.md', 'CHANGELOG.md', 'LICENSE', 'LoadFolders.xml')
    $deployListFile = Join-Path $modRoot 'Deploy\files.txt'
    if (Test-Path -LiteralPath $deployListFile) {
        $deployList = Get-Content -LiteralPath $deployListFile | Where-Object { $_.Trim() -and -not $_.Trim().StartsWith('#') } | ForEach-Object { $_.Trim() }
    }
    foreach ($item in $deployList) {
        $source = Join-Path $modRoot $item
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $destination -Recurse -Force
        }
    }

    Write-Host ''
    Write-Host "Deployed   : $destination"
    Write-Host 'Enable "Friend Meme Traits" in RimWorld''s mod list.'
}
