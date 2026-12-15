param([string]$UnityHub = "$env:ProgramFiles/Unity/Hub/Editor")

$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot/../.."
$version = (Get-Content "$root/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
$mono = "$UnityHub/$version/Editor/Data/MonoBleedingEdge"
$binary = Join-Path ([IO.Path]::GetTempPath()) "Timing-$([guid]::NewGuid()).exe"
try {
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" "-out:$binary" `
        "$root/Assets/Metronomes/Timing/EnsembleClock.cs" `
        "$root/Assets/Metronomes/Timing/TickLights.cs" "$PSScriptRoot/EnsembleClockTests.cs"
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    & "$mono/bin/mono.exe" $binary
    if ($LASTEXITCODE) { throw 'Timing tests failed' }
} finally {
    if (Test-Path -LiteralPath $binary) { Remove-Item -LiteralPath $binary }
}
