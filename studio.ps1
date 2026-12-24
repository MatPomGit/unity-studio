[CmdletBinding()]
param(
    [ValidateSet('Check','Initialize','ConfigureProfiles','PrepareAll','NewWorkspace','Open','Test','EditTests','RenderPreview','RenderFilm','PrepareModels','PrepareCharacters','PrepareVehicles','GenerateLandscape','GenerateVfx','GenerateMaterials','ImportVisuals','Encode')][string]$Action = 'Open',
    [string]$UnityEditorPath = $env:UNITY_EDITOR_PATH,
    [string]$ReceiptPath,
    [string]$FFmpegPath,
    [string]$LandscapePreset,
    [string]$VfxPreset,
    [string]$MaterialPreset,
    [string]$ReferenceProject,
    [ValidateRange(1,86400)][int]$EditorTimeoutSeconds = 1800
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if ($Action -eq 'Encode') {
    if (-not $ReceiptPath) { throw 'Supply -ReceiptPath (receipt.json from a completed cinematic shot).' }
    $renderRoot = [IO.Path]::GetFullPath((Join-Path $root 'renders')) + [IO.Path]::DirectorySeparatorChar
    $receiptFile = (Resolve-Path -LiteralPath $ReceiptPath).Path
    if (-not $receiptFile.StartsWith($renderRoot, [StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetFileName($receiptFile) -ne 'receipt.json') { throw 'Receipt must be a receipt.json inside renders/.' }
    if (-not $FFmpegPath) { $FFmpegPath = (Get-Command ffmpeg.exe -ErrorAction Stop).Source }
    $FFmpegPath = (Resolve-Path -LiteralPath $FFmpegPath).Path
    if (-not (Test-Path -LiteralPath $FFmpegPath -PathType Leaf)) { throw 'FFmpeg executable not found.' }
    $shotDir = Split-Path -Parent $receiptFile
    $receipt = Get-Content -LiteralPath $receiptFile -Raw | ConvertFrom-Json
    $files = @($receipt.files)
    if ($receipt.schema -ne 1 -or $receipt.frames -lt 2 -or $files.Count -ne $receipt.frames -or
        $receipt.fps -lt 1 -or $receipt.fps -gt 120 -or [int]$receipt.fps -ne $receipt.fps -or
        $receipt.width -lt 2 -or $receipt.height -lt 2 -or $receipt.width % 2 -ne 0 -or $receipt.height % 2 -ne 0) {
        throw 'Invalid video receipt (schema, frame count, fps, or even resolution). A photo does not require encoding.'
    }
    $first = $null
    $expected = $null
    foreach ($frame in $files) {
        if ($frame.name -notmatch '^frame_([0-9]{4,})\.png$' -or $frame.sha256 -notmatch '^[0-9a-f]{64}$') {
            throw 'Invalid frame filename or hash in receipt.'
        }
        # Save the frame number before any subsequent regex overwrites $Matches.
        $index = [int]([regex]::Match($frame.name, '^frame_([0-9]{4,})\.png$').Groups[1].Value)
        if ($null -eq $first) { $first = 0; $expected = 0 }
        if ($index -ne $expected -or $frame.name -ne ('frame_{0:D4}.png' -f $index)) { throw 'Non-consecutive frames in receipt.' }
        $expected++
        $framePath = Join-Path $shotDir $frame.name
        $entry = Get-Item -LiteralPath $framePath
        if ($entry.PSIsContainer -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $entry.Length -ne $frame.bytes -or
            (Get-FileHash -LiteralPath $framePath -Algorithm SHA256).Hash -ne $frame.sha256) { throw "Frame integrity check failed: $($frame.name)" }
    }
    $target = Join-Path $shotDir 'film.mp4'
    if (Test-Path -LiteralPath $target) { throw "Output already exists: $target" }
    $temporary = Join-Path $shotDir ('.partial-' + [Guid]::NewGuid().ToString('N') + '.mp4')
    try {
        & $FFmpegPath -n -framerate ([string][int]$receipt.fps) -start_number $first -i (Join-Path $shotDir 'frame_%04d.png') -frames:v $files.Count -an -c:v libx264 -preset slow -crf 18 -pix_fmt yuv420p -movflags +faststart $temporary
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $temporary -PathType Leaf)) { throw 'FFmpeg failed. PNG originals remain unchanged.' }
        [IO.File]::Move($temporary, $target)
        Write-Host "Encoded: $target"
    } finally {
        if (Test-Path -LiteralPath $temporary -PathType Leaf) { Remove-Item -LiteralPath $temporary }
    }
    return
}
$version = ((Get-Content (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -First 1) -split ':',2)[1].Trim()
if (-not $UnityEditorPath) {
    $UnityEditorPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityEditorPath -PathType Leaf)) {
    throw "Unity $version not found. Install in Unity Hub or supply -UnityEditorPath."
}
if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw 'Install Git for Windows and ensure git.exe is on PATH (required by Unity Package Manager).'
}
$UnityEditorPath = (Resolve-Path -LiteralPath $UnityEditorPath).Path
$editorVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($UnityEditorPath).ProductVersion
if (-not $editorVersion -or $editorVersion -notmatch ('^' + [regex]::Escape($version) + '(?:$|\s|\(|_[0-9a-f]{12}$)')) {
    throw "Unity version mismatch: expected $version, executable reports '$editorVersion'."
}

function Invoke-UpmValidation([switch]$RequireLock) {
    $launcher = Get-Command py.exe -ErrorAction SilentlyContinue
    if (-not $launcher) { throw 'Python launcher py.exe is required for UPM validation.' }
    $validator = Join-Path $root 'scripts/validate_upm.py'
    $validatorArgs = @($validator, '--root', $root)
    if ($RequireLock) { $validatorArgs += '--require-lock' }
    else { $validatorArgs += '--manifest-only' }
    & $launcher.Source @validatorArgs
    if ($LASTEXITCODE -ne 0) { throw 'UPM validation failed. See JSON diagnostics above.' }
}
Invoke-UpmValidation
if ($Action -eq 'Check') {
    Write-Host "Unity: $UnityEditorPath; project: $root; required version: $version"
    Write-Host "Unity executable version: $editorVersion"
    Write-Host "PowerShell: $($PSVersionTable.PSVersion)"
    Write-Host "Git: $(& git --version)"
    Write-Host "Python: $(& py.exe --version)"
    $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($root))
    Write-Host ("Project drive free space: {0:N1} GiB" -f ($drive.AvailableFreeSpace / 1GB))
    Write-Host "UPM lockfile present: $(Test-Path -LiteralPath (Join-Path $root 'Packages/packages-lock.json') -PathType Leaf)"

    if (Get-Command ffmpeg.exe -ErrorAction SilentlyContinue) { Write-Host 'FFmpeg: available' }
    else { Write-Host 'FFmpeg: optional for MP4 encoding; install locally when needed.' }
    return
}
$output = Join-Path $root 'outputs'
New-Item -ItemType Directory -Force -Path $output | Out-Null
function Invoke-BoundedEditor([string]$arguments, [string]$log) {
    $started = [DateTime]::UtcNow
    $status = 'FAIL'
    $exitCode = $null
    $proc = $null
    try {
        $proc = Start-Process -FilePath $UnityEditorPath -ArgumentList $arguments -PassThru
        if (-not $proc.WaitForExit($EditorTimeoutSeconds * 1000)) {
            $status = 'TIMEOUT'
            try {
                if (-not $proc.HasExited) { $proc.Kill() }
            } catch {
                if (-not $proc.HasExited) { throw "Unity timeout; termination failed. PID $($proc.Id). See $log" }
            }
            if (-not $proc.WaitForExit(10000)) { throw "Unity timeout; process still active. PID $($proc.Id). See $log" }
            throw "Unity timed out after $EditorTimeoutSeconds seconds. See $log"
        }
        $exitCode = $proc.ExitCode
        if ($exitCode -eq 0) { $status = 'PASS' }
        return $exitCode
    } finally {
        if ($null -ne $proc) { $proc.Dispose() }
        $report = [ordered]@{
            schema = 1
            status = $status
            exit_code = $exitCode
            started_utc = $started.ToString('o')
            duration_seconds = [Math]::Round(([DateTime]::UtcNow - $started).TotalSeconds, 3)
            log = [IO.Path]::GetFileName($log)
        }
        $report | ConvertTo-Json | Set-Content -LiteralPath ([IO.Path]::ChangeExtension($log, '.json')) -Encoding UTF8
    }
}
function Invoke-EditorJob([string]$method, [string]$extra = '') {
    $log = Join-Path $output ($method + '-' + [Guid]::NewGuid().ToString('N') + '.log')
    $arguments = "-batchmode -quit -projectPath `"$root`" -executeMethod $method -logFile `"$log`""
    if ($extra) { $arguments += " $extra" }
    $exitCode = Invoke-BoundedEditor $arguments $log
    if ($exitCode -ne 0) { throw "Unity failed (exit $exitCode). See $log" }
}
function Get-PresetArguments([string]$path, [string]$flag) {
    if (-not $path) { return '' }
    $preset = $path.Replace('\', '/')
    if ($preset -notmatch '^Assets/[A-Za-z0-9_./ -]+[.]asset$' -or ($preset.Split('/') -contains '..') -or
        -not (Test-Path -LiteralPath (Join-Path $root $preset) -PathType Leaf)) {
        throw 'Preset must be an existing project-relative Assets/...asset path.'
    }
    return $flag + ' "' + $preset + '"'
}
if ($Action -eq 'GenerateLandscape') {
    $extra = Get-PresetArguments $LandscapePreset '-landscapePreset'
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.Initialize'
    Invoke-EditorJob 'MatPom.Landscape.Editor.LandscapeBuilder.GenerateFromCommandLine' $extra
    return
}
if ($Action -eq 'GenerateVfx') {
    $extra = Get-PresetArguments $VfxPreset '-vfxPreset'
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.Initialize'
    Invoke-EditorJob 'MatPom.Vfx.Editor.VfxBuilder.GenerateFromCommandLine' $extra
    return
}
if ($Action -eq 'GenerateMaterials') {
    $extra = Get-PresetArguments $MaterialPreset '-materialPreset'
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.Initialize'
    Invoke-EditorJob 'MatPom.Materials.Editor.MaterialBuilder.GenerateFromCommandLine' $extra
    return
}
if ($Action -eq 'ImportVisuals') {
    if (-not $ReferenceProject) { throw 'Supply -ReferenceProject with a hydrated local Unity project directory.' }
    $source = (Resolve-Path -LiteralPath $ReferenceProject).Path
    if (-not (Test-Path -LiteralPath (Join-Path $source 'Assets') -PathType Container) -or
        [IO.Path]::GetFullPath($source).TrimEnd([IO.Path]::DirectorySeparatorChar).Equals(
        [IO.Path]::GetFullPath($root).TrimEnd([IO.Path]::DirectorySeparatorChar), [StringComparison]::OrdinalIgnoreCase)) {
        throw 'ReferenceProject must be a different local Unity project with an Assets folder.'
    }
    if ($source.Contains('"')) { throw 'Invalid source directory.' }
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.Initialize'
    Invoke-EditorJob 'MatPom.Materials.Editor.ReferencePaletteIntake.ImportFromCommandLine' ('-referenceProject "' + $source + '"')
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.PrepareWorkspace'
    return
}
if ($Action -eq 'PrepareCharacters') {
    Invoke-EditorJob 'MatPom.Characters.Editor.CharacterIntake.PrepareInbox'
    return
}
if ($Action -eq 'PrepareVehicles') {
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioVehicleStudy.Create'
    return
}
if ($Action -eq 'PrepareModels') {
    Invoke-EditorJob 'MatPom.Assets.Editor.ModelIntake.PrepareInbox'
    return
}
if ($Action -eq 'NewWorkspace') {
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.CreateNewWorkspace'
    return
}
# The committed lock is the acceptance reference; do not silently rewrite it.
$acceptanceLockHash = $null
if ($Action -in @('PrepareAll','Test','Open','RenderPreview','RenderFilm')) {
    if ($Action -eq 'Test') {
        Invoke-UpmValidation -RequireLock
        $acceptanceLockHash = (Get-FileHash -LiteralPath (Join-Path $root 'Packages/packages-lock.json') -Algorithm SHA256).Hash
        $receiptId = [Guid]::NewGuid().ToString('N')
        $receiptArgument = "-studioWorkspaceReceipt $receiptId"
        Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.PrepareWorkspaceForAcceptance' $receiptArgument
        if (-not (Test-Path -LiteralPath (Join-Path $output "workspace-$receiptId.txt") -PathType Leaf)) {
            throw 'Missing workspace acceptance receipt from the first Editor process.'
        }
    } else {
        Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.PrepareWorkspace'
    }
    Invoke-UpmValidation -RequireLock
    if ($Action -eq 'Test') {
        Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.VerifyWorkspaceReuse' $receiptArgument
        $Action = 'EditTests'
    } else {
        Invoke-EditorJob 'MatPom.Studio.Editor.StudioWorkspace.VerifyWorkspace'
    }
    if ($Action -eq 'PrepareAll') { return }
}
if ($Action -eq 'EditTests') {
    $result = Join-Path $output ('editmode-' + [Guid]::NewGuid().ToString('N') + '.xml')
    $log = [IO.Path]::ChangeExtension($result, '.log')
    $arguments = "-batchmode -projectPath `"$root`" -runTests -testPlatform EditMode -testResults `"$result`" -logFile `"$log`""
    $exitCode = Invoke-BoundedEditor $arguments $log
    if ($exitCode -ne 0 -or -not (Test-Path -LiteralPath $result -PathType Leaf)) { throw "Unity EditMode tests failed or no result: $log" }
    [xml]$report = Get-Content -LiteralPath $result -Raw
    if ($report.'test-run'.result -ne 'Passed' -or [int]$report.'test-run'.passed -lt 1 -or
        [int]$report.'test-run'.total -ne [int]$report.'test-run'.passed -or
        [int]$report.'test-run'.failed -ne 0 -or [int]$report.'test-run'.skipped -ne 0 -or
        [int]$report.'test-run'.inconclusive -ne 0) { throw "EditMode test report was not passing: $result" }
    $manifest = Get-Content -LiteralPath (Join-Path $root 'Packages/manifest.json') -Raw | ConvertFrom-Json
    $suites = @($report.SelectNodes("//test-suite[@type='Assembly']"))
    $expectedAssemblies = @('UnityStudio.Tests.EditMode')
    foreach ($package in $manifest.testables) {
        if ($package -eq 'com.matpom.imaging') {
            # Imaging's test assembly intentionally does not use the .Editor.Tests suffix.
            $expectedAssemblies += 'MatPom.Imaging.Tests'
            continue
        }
        $suffix = $package.Substring('com.matpom.'.Length)
        $title = (($suffix -split '[.-]' | ForEach-Object { $_.Substring(0,1).ToUpperInvariant() + $_.Substring(1) }) -join '')
        $expectedAssemblies += "MatPom.$title.Editor.Tests"
    }
    foreach ($assembly in $expectedAssemblies) {
        $matching = @($suites | Where-Object {
            ($_.name -eq $assembly -or $_.name -eq "$assembly.dll" -or $_.fullname -eq $assembly) -and
            $_.result -eq 'Passed' -and [int]$_.passed -gt 0
        })
        if ($matching.Count -eq 0) { throw "Missing passing EditMode assembly $assembly. See $result" }
    }
    Invoke-UpmValidation -RequireLock
    if ($acceptanceLockHash -and (Get-FileHash -LiteralPath (Join-Path $root 'Packages/packages-lock.json') -Algorithm SHA256).Hash -ne $acceptanceLockHash) {
        throw 'UPM lockfile changed during workspace acceptance. Review the difference; no files were reset.'
    }
    Write-Host "EditMode tests passed: $result"
    if ($acceptanceLockHash) { Write-Host 'Workspace reuse and lock verification: PASS. GPU/Recorder: NOT_RUN.' }
    return
}
if ($Action -eq 'Initialize') {
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.Initialize'
}
if ($Action -eq 'ConfigureProfiles') {
    Invoke-EditorJob 'MatPom.Studio.Editor.StudioBootstrap.ApplyRecommendedProfiles'
    Invoke-UpmValidation -RequireLock
    return
}
if ($Action -eq 'RenderPreview' -or $Action -eq 'RenderFilm') {
    $method = 'MatPom.Studio.Editor.StudioWorkspace.' + $Action
    Start-Process -FilePath $UnityEditorPath -ArgumentList "-projectPath `"$root`" -executeMethod $method"
    return
}
if ($Action -eq 'Open') {
    Start-Process -FilePath $UnityEditorPath -ArgumentList "-projectPath `"$root`" -executeMethod MatPom.Studio.Editor.StudioWorkspace.OpenWorkspace"
}
