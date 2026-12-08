# Lance les tests unitaires de la logique du mod (sans le jeu).
#   powershell -ExecutionPolicy Bypass -File .\tester.ps1
$ErrorActionPreference = 'Stop'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'

& $dotnet run -c Release --project "$PSScriptRoot\tests\ProjetMogus.Tests"
if ($LASTEXITCODE -ne 0) { throw "Des tests ont echoue ($LASTEXITCODE)." }
