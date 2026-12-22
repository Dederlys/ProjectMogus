# Lance les tests unitaires de la logique du mod (sans le jeu).
#   powershell -ExecutionPolicy Bypass -File .\tester.ps1
# Les deux versions du mod (images IA, images d'artistes) sont compilees d'abord : des tests
# lisent les deux DLL et verifient qu'elles peuvent jouer ensemble (memes classes dans le meme
# ordre, memes messages reseau, memes textes).
$ErrorActionPreference = 'Stop'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'

foreach ($edition in 'IA', 'Artistes') {
    & $dotnet build "$PSScriptRoot\ProjetMogus.csproj" -c Release -nologo -v quiet -clp:NoSummary "-p:Edition=$edition"
    if ($LASTEXITCODE -ne 0) { throw "Echec de la compilation de la version $edition." }
}

& $dotnet run -c Release --project "$PSScriptRoot\tests\ProjetMogus.Tests"
if ($LASTEXITCODE -ne 0) { throw "Des tests ont echoue ($LASTEXITCODE)." }
