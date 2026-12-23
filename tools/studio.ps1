[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Check', 'Open', 'PrepareAll', 'NewWorkspace', 'Initialize', 'Test', 'EditTests', 'Encode', 'ImportVisuals', 'PrepareModels', 'GenerateLandscape', 'GenerateVfx', 'PrepareCharacters', 'GenerateMaterials')]
    [string]$Action,

    [string]$UnityEditorPath,
    [string]$ReceiptPath,
    [string]$ReferenceProject
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$expectedVersion = '6000.7.0f1'
$versionFile = Join-Path $repoRoot 'ProjectSettings\ProjectVersion.txt'

function Resolve-UnityEditor {
    param([string]$ExplicitPath)

    if ($ExplicitPath) {
        if (-not (Test-Path -LiteralPath $ExplicitPath)) {
            throw "Nie znaleziono wskazanej ścieżki UnityEditorPath: $ExplicitPath"
        }
        return (Resolve-Path -LiteralPath $ExplicitPath).Path
    }

    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$expectedVersion\Editor\Unity.exe",
        "C:\Program Files\Unity\Editor\Unity.exe"
    )

    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate) {
            return $candidate
        }
    }

    return $null
}

function Assert-MetaParity {
    $assetsRoot = Join-Path $repoRoot 'Assets'
    if (-not (Test-Path -LiteralPath $assetsRoot)) {
        return
    }

    $missingMeta = @()
    Get-ChildItem -LiteralPath $assetsRoot -Recurse -Force | Where-Object { $_.Extension -ne '.meta' } | ForEach-Object {
        $metaPath = "$($_.FullName).meta"
        if (-not (Test-Path -LiteralPath $metaPath)) {
            $missingMeta += $_.FullName
        }
    }

    if ($missingMeta.Count -gt 0) {
        throw "Brakujące pliki .meta:`n$($missingMeta -join "`n")"
    }
}

New-Item -ItemType Directory -Force -Path (Join-Path $repoRoot 'renders'), (Join-Path $repoRoot 'outputs') | Out-Null

$unityExe = Resolve-UnityEditor -ExplicitPath $UnityEditorPath
$projectVersion = if (Test-Path -LiteralPath $versionFile) {
    (Get-Content -LiteralPath $versionFile -Raw).Trim()
} else {
    'brak ProjectVersion.txt'
}

switch ($Action) {
    'Check' {
        Assert-MetaParity
        Write-Output "Repo: $repoRoot"
        Write-Output "ProjectVersion: $projectVersion"
        Write-Output "Unity.exe: $(if ($unityExe) { $unityExe } else { 'NOT_FOUND' })"
        Write-Output "Git: $(if (Get-Command git -ErrorAction SilentlyContinue) { (git --version) } else { 'NOT_FOUND' })"
        Write-Output "FFmpeg: $(if (Get-Command ffmpeg -ErrorAction SilentlyContinue) { 'AVAILABLE' } else { 'NOT_FOUND' })"
    }
    'Encode' {
        if (-not $ReceiptPath -or -not (Test-Path -LiteralPath $ReceiptPath)) {
            throw "Akcja Encode wymaga poprawnego parametru -ReceiptPath."
        }
        if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) {
            throw "Brak ffmpeg w PATH."
        }
        throw "Kodowanie według receipt.json nie jest jeszcze zaimplementowane w szkielecie tools/studio.ps1."
    }
    default {
        if (-not $unityExe) {
            throw "Nie znaleziono Unity Editor $expectedVersion. Podaj -UnityEditorPath."
        }
        throw "Akcja '$Action' wymaga podpięcia metody -executeMethod w tools/studio.ps1 (Unity: $unityExe)."
    }
}
