# Compila y corre el núcleo del juego fuera de Unity (pruebas o simulador de balance).
#   .\run.ps1                  -> todas las pruebas
#   .\run.ps1 test Fermenter   -> solo las pruebas cuyo nombre contenga "Fermenter"
#   .\run.ps1 balance 10 5     -> simulador de balance: 10 días, 5 partidas por tipo de bot
param(
    [string]$Mode = "test",
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Rest
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "CoreRunner.csproj"

# El editor de Unity trae un SDK de .NET; se usa el de la versión del proyecto.
$versionFile = Join-Path $PSScriptRoot "..\..\ProjectSettings\ProjectVersion.txt"
$version = (Select-String -Path $versionFile -Pattern "^m_EditorVersion:\s*(\S+)").Matches[0].Groups[1].Value
$dotnet = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\DotNetSdk\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

& $dotnet build $project -c Release -v q --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dll = Join-Path $PSScriptRoot "bin\Release\net8.0\CoreRunner.dll"
if ($Rest) { & $dotnet $dll $Mode @Rest } else { & $dotnet $dll $Mode }
exit $LASTEXITCODE
