# Compile le mod, le copie dans le profil BepInEx, puis lance Among Us modde via Steam.
# Le jeu doit etre ferme (sinon la DLL du mod est verrouillee).
#   powershell -ExecutionPolicy Bypass -File .\lancer.ps1
#   powershell -ExecutionPolicy Bypass -File .\lancer.ps1 -SansLancer
param(
    [string]$Profil = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default",
    [switch]$SansLancer
)

$ErrorActionPreference = 'Stop'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$steam = 'C:\Program Files (x86)\Steam\steam.exe'
$amongUsAppId = '945360'

& $dotnet build "$PSScriptRoot\ProjetMogus.csproj" -c Release -nologo -v minimal "-p:AmongUs=$Profil"
if ($LASTEXITCODE -ne 0) { throw 'Echec de la compilation ou de la copie du mod.' }

if ($SansLancer) { return }

# Meme commande que le gestionnaire Thunderstore : Doorstop charge BepInEx depuis le profil.
$cible = ($Profil -replace '\\', '/') + '/BepInEx/core/BepInEx.Unity.IL2CPP.dll'
Start-Process $steam -ArgumentList @(
    '-applaunch', $amongUsAppId,
    '--doorstop-enabled', 'true',
    '--doorstop-target-assembly', "`"$cible`""
)
