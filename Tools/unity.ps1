# Corre Unity sin abrir el editor (el editor debe estar cerrado para este proyecto).
#   .\Tools\unity.ps1 build      -> configura el proyecto y regenera la escena del prototipo
#   .\Tools\unity.ps1 editmode   -> pruebas del núcleo dentro de Unity
#   .\Tools\unity.ps1 playmode   -> el bot juega el día 1 en la escena real y guarda capturas en Logs\captures
param(
    [ValidateSet("build", "editmode", "playmode")]
    [string]$Mode = "build"
)

$ErrorActionPreference = "Stop"
$project = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$versionFile = Join-Path $project "ProjectSettings\ProjectVersion.txt"
$version = (Select-String -Path $versionFile -Pattern "^m_EditorVersion:\s*(\S+)").Matches[0].Groups[1].Value
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { throw "No se encontró Unity $version en $unity" }

$logs = Join-Path $project "Logs"
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$log = Join-Path $logs "$Mode.log"
$results = Join-Path $logs "$Mode-results.xml"
if (Test-Path $results) { Remove-Item $results -Force }

$arguments = @("-batchmode", "-projectPath", "`"$project`"", "-logFile", "`"$log`"")
switch ($Mode) {
    "build"    { $arguments += @("-quit", "-executeMethod", "ShokuPan.EditorTools.Batch.BuildAll") }
    "editmode" { $arguments += @("-runTests", "-testPlatform", "EditMode", "-testResults", "`"$results`"") }
    "playmode" { $arguments += @("-runTests", "-testPlatform", "PlayMode", "-testResults", "`"$results`"") }
}

$watch = [Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
"Unity terminó con código $($process.ExitCode) en $([int]$watch.Elapsed.TotalSeconds) s"

# Errores de compilación y excepciones del registro.
$problems = Select-String -Path $log -Pattern "error CS\d+|Scripts have compiler errors|^\[ShokuPan\]|Exception:|^.*Error\b.*ShokuPan" |
    ForEach-Object { $_.Line.Trim() } | Select-Object -Unique -First 60
if ($problems) { $problems }

if ($Mode -ne "build" -and (Test-Path $results)) {
    [xml]$xml = Get-Content $results
    $run = $xml.'test-run'
    "Pruebas: $($run.total) en total, $($run.passed) pasaron, $($run.failed) fallaron"
    $xml.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
        "FALLA $($_.fullname)"
        "  $($_.failure.message.'#cdata-section')"
    }
}

exit $process.ExitCode
