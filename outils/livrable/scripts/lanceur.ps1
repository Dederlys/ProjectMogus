# Lance la copie moddée d'Among Us (raccourci « Among Us - ProjetMogus »).
# Copié par l'installation dans %LOCALAPPDATA%\ProjetMogus. Fenêtre cachée : messages par boîtes de dialogue.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

function Show-Message([string]$texte, [string]$boutons = 'OK', [string]$icone = 'Warning') {
    [System.Windows.Forms.MessageBox]::Show($texte, 'Among Us - ProjetMogus', $boutons, $icone)
}

try {
    $installation = @{}
    foreach ($l in Get-Content (Join-Path $PSScriptRoot 'installation.ini') -Encoding UTF8) {
        if ($l -match '^\s*([^=#]+?)\s*=\s*(.*)$') { $installation[$Matches[1]] = $Matches[2] }
    }
    $exe = Join-Path $installation.Copie 'Among Us.exe'
    if (-not (Test-Path $exe)) {
        Show-Message "La copie du jeu est introuvable ($exe). Relancez « Installer.bat »." 'OK' 'Error' | Out-Null
        exit 1
    }

    # Steam a mis le jeu à jour depuis la copie : la copie n'est plus de la même version
    # que les autres joueurs, et le mod peut ne plus marcher avec la nouvelle version.
    $assemblySteam = Join-Path $installation.JeuSteam 'GameAssembly.dll'
    if (Test-Path $assemblySteam) {
        $f = Get-Item $assemblySteam
        $empreinte = "$($f.Length)-$($f.LastWriteTimeUtc.ToString('yyyyMMddHHmmss'))"
        if ($empreinte -ne $installation.Empreinte) {
            $choix = Show-Message ("Steam a mis Among Us à jour depuis l'installation de ProjetMogus.`n`n" +
                "La copie moddée est restée à l'ancienne version : vous ne pourrez peut-être pas rejoindre " +
                "les autres joueurs. Prévenez le développeur et réinstallez avec le dernier livrable.`n`n" +
                "Lancer quand même ?") 'YesNo'
            if ($choix -ne 'Yes') { exit 0 }
        }
    }

    # Le jeu a besoin de Steam ouvert (compte, achat du jeu).
    if (-not (Get-Process -Name 'steam' -ErrorAction SilentlyContinue)) {
        Start-Process 'steam://open/main'
        $limite = (Get-Date).AddSeconds(90)
        while (-not (Get-Process -Name 'steam' -ErrorAction SilentlyContinue) -and (Get-Date) -lt $limite) {
            Start-Sleep -Seconds 1
        }
        if (-not (Get-Process -Name 'steam' -ErrorAction SilentlyContinue)) {
            Show-Message 'Steam ne démarre pas. Ouvrez Steam, connectez-vous, puis relancez le raccourci.' | Out-Null
            exit 1
        }
        Start-Sleep -Seconds 15  # le temps que Steam se connecte
    }

    Start-Process -FilePath $exe -WorkingDirectory $installation.Copie
} catch {
    Show-Message "Lancement impossible : $($_.Exception.Message)" 'OK' 'Error' | Out-Null
    exit 1
}
