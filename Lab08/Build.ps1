param(
    [string] $Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe",
    [ValidateSet('Checks', 'Development', 'Windows')]
    [string] $Target = 'Windows'
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) {
    throw 'Unity 6000.3.28f1 not found. Set -Editor to the path of Unity.exe.'
}
$project = Join-Path $PSScriptRoot 'TrainingTrack8'
$builds = Join-Path $project 'Builds'
[void][IO.Directory]::CreateDirectory($builds)
$log = Join-Path $builds "$Target.log"
$method = @{ Checks='Run'; Development='BuildDevelopment'; Windows='BuildWindows' }[$Target]
$arguments = "-batchmode -quit -projectPath ""$project"" -buildTarget Win64 -executeMethod TrainingTrack8.EditorTools.LabChecks.$method -logFile ""$log"""
$process = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw "Unity exited with code $($process.ExitCode). See $log" }
if ($Target -eq 'Checks') {
    $passed = @(Select-String -LiteralPath $log -Pattern '^OK: ').Count
    if ($passed -ne 41 -or (Select-String -LiteralPath $log -Pattern '^FAIL: ' -Quiet)) {
        throw "Save checks failed ($passed/41). See $log"
    }
    Write-Output '41/41 save checks passed.'
} else {
    $folder = Join-Path $builds $Target
    foreach ($item in 'TrainingTrack.exe','TrainingTrack_Data','UnityPlayer.dll') {
        if (!(Test-Path -LiteralPath (Join-Path $folder $item))) { throw "Missing $item. See $log" }
    }
    Write-Output "Windows x64 player: $folder"
}
