# Compile le mod, le copie dans le profil BepInEx, puis lance Among Us modde via Steam.
# Le jeu doit etre ferme (sinon la DLL du mod est verrouillee).
#   powershell -ExecutionPolicy Bypass -File .\lancer.ps1
#   powershell -ExecutionPolicy Bypass -File .\lancer.ps1 -SansLancer
#   powershell -ExecutionPolicy Bypass -File .\lancer.ps1 -Version Artistes
# -Version : IA (defaut, images et melodie d'origine) ou Artistes (images d'artistes, celle de
# Starlight). Ici rien ne controle que la version artistes a toutes ses images : une image
# absente n'est pas montree et le journal le dit. Pour une DLL a donner : outils\fabriquer-versions.ps1.
param(
    [ValidateSet('IA', 'Artistes')][string]$Version = 'IA',
    [string]$Profil = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default",
    [switch]$SansLancer
)

$ErrorActionPreference = 'Stop'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$steam = 'C:\Program Files (x86)\Steam\steam.exe'
$amongUsAppId = '945360'

& $dotnet build "$PSScriptRoot\ProjetMogus.csproj" -c Release -nologo -v minimal "-p:Edition=$Version" "-p:AmongUs=$Profil"
if ($LASTEXITCODE -ne 0) { throw 'Echec de la compilation ou de la copie du mod.' }
Write-Host "Version installee dans le profil : $Version" -ForegroundColor Green

if ($SansLancer) { return }

# Meme commande que le gestionnaire Thunderstore : Doorstop charge BepInEx depuis le profil.
$cible = ($Profil -replace '\\', '/') + '/BepInEx/core/BepInEx.Unity.IL2CPP.dll'
Start-Process $steam -ArgumentList @(
    '-applaunch', $amongUsAppId,
    '--doorstop-enabled', 'true',
    '--doorstop-target-assembly', "`"$cible`""
)
