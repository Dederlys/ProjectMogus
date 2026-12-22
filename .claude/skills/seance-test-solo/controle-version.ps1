# Controle de debut de seance d'essais : la derniere version du mod est-elle installee, puis chargee ?
# Lecture seule : ne compile rien, n'installe rien, ne ferme ni ne lance le jeu.
#   powershell -ExecutionPolicy Bypass -File .claude\skills\seance-test-solo\controle-version.ps1
#   ... -ApresLancement   (a relancer une a deux minutes apres le lancement du jeu)
# Chaines sans accents : PowerShell 5.1 lit ce fichier en ANSI.
param(
    [string]$Profil = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\AmongUs\profiles\Default",
    [switch]$ApresLancement
)

$racine = (Resolve-Path "$PSScriptRoot\..\..\..").Path
$installee = "$Profil\BepInEx\plugins\ProjetMogus.dll"
# Le mod sort en deux versions (images IA ou images d'artistes), chacune compilee dans son dossier :
# la DLL du profil dit laquelle elle est dans son nom de produit, "ProjetMogus (IA)" par exemple.
$edition = 'IA'
if (Test-Path $installee) {
    $produit = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($installee).ProductName
    if ($produit -match '\((IA|Artistes)\)') { $edition = $Matches[1] }
}
$autre = if ($edition -eq 'IA') { 'Artistes' } else { 'IA' }
$compilee = "$racine\bin\Release\$edition\ProjetMogus.dll"
$journal = "$Profil\BepInEx\LogOutput.log"
$problemes = @()

# 1. Le jeu tourne-t-il ?
$jeu = Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($jeu) { "Jeu : OUVERT depuis $($jeu.StartTime)" } else { 'Jeu : ferme' }

# 2. DLL du profil contre derniere compilation
if (-not (Test-Path $installee)) { $problemes += 'aucune ProjetMogus.dll dans le profil' }
if (-not (Test-Path $compilee)) { $problemes += 'aucune compilation Release dans bin' }
if (-not $problemes) {
    $a = Get-Item $installee; $b = Get-Item $compilee
    $ha = (Get-FileHash $a.FullName -Algorithm SHA256).Hash
    $hb = (Get-FileHash $b.FullName -Algorithm SHA256).Hash
    $numero = ([System.Diagnostics.FileVersionInfo]::GetVersionInfo($a.FullName).ProductVersion -split '\+')[0]
    "Profil    : $numero, images $edition, $($a.LastWriteTime), $($ha.Substring(0, 8))"
    "Compilee  : $($b.LastWriteTime), $($hb.Substring(0, 8))"
    if ($ha -ne $hb) { $problemes += 'la DLL du profil differe de la derniere compilation' }

    # 3. Sources plus recentes que la compilation
    $recentes = Get-ChildItem $racine -Recurse -File -Include *.cs, *.csproj, *.json, *.png, *.wav, *.resx |
        Where-Object { $_.FullName -notmatch '\\(obj|bin|livrable|tests|beta-tests|docs|\.git|\.claude)\\' -and $_.FullName -notmatch "\\(Resources|Editions)\\$autre\\" -and $_.LastWriteTime -gt $b.LastWriteTime }
    if ($recentes) {
        $problemes += "$(@($recentes).Count) source(s) plus recente(s) que la compilation"
        $recentes | Select-Object -First 10 | ForEach-Object { "  source recente : $($_.FullName.Substring($racine.Length + 1)) ($($_.LastWriteTime))" }
    }

    # 4. Numero du csproj et du plugin (ils doivent etre montes ensemble)
    $csproj = [regex]::Match((Get-Content "$racine\ProjetMogus.csproj" -Raw), '<Version>([^<]+)</Version>').Groups[1].Value
    "Numero du csproj : $csproj"
    if ($csproj -ne $numero) { $problemes += "le csproj annonce $csproj, la DLL du profil $numero" }

    # 5. Journal : quelle version le jeu a-t-il chargee, et quand ?
    if (Test-Path $journal) {
        $log = Get-Item $journal
        $ligne = Select-String -Path $journal -Pattern 'Loading \[ProjetMogus ([^\]]+)\]' | Select-Object -Last 1
        $chargee = if ($ligne) { $ligne.Matches[0].Groups[1].Value } else { 'aucune' }
        "Journal   : version chargee $chargee, ecrit jusqu'a $($log.LastWriteTime)"
        if ($jeu -or $ApresLancement) {
            if (-not $jeu) { $problemes += 'le jeu ne tourne pas' }
            elseif ($jeu.StartTime -lt $a.LastWriteTime) { $problemes += 'le jeu a ete lance AVANT la derniere installation' }
            if ($jeu -and $log.LastWriteTime -lt $jeu.StartTime) { $problemes += 'le journal date d''avant ce lancement : le jeu ne l''a pas encore reecrit, reessayer dans une minute' }
            elseif ($chargee -ne $numero) { $problemes += "le jeu a charge $chargee, pas $numero (journal ecrit avec retard : reessayer dans une minute)" }
            $erreurs = @(Select-String -Path $journal -Pattern '\[(Error|Fatal)')
            $duMod = @($erreurs | Where-Object { $_.Line -match 'ProjetMogus' })
            "Erreurs au journal : $($erreurs.Count), dont $($duMod.Count) qui nomment ProjetMogus"
            $duMod | Select-Object -First 5 | ForEach-Object { "  $($_.Line)" }
        }
    } else { 'Journal   : absent' }
}

# 6. Depot
$git = git -C $racine status --short
if ($git) { "Depot : $(@($git).Count) fichier(s) modifie(s) non commites" } else { 'Depot : propre' }
"Dernier commit : $(git -C $racine log -1 --format='%h %ad %s' --date=format:'%d/%m %H:%M')"

''
if ($problemes) {
    'VERDICT : PAS PRET'
    $problemes | ForEach-Object { "  - $_" }
    exit 1
}
if ($jeu -or $ApresLancement) { 'VERDICT : le jeu tourne avec la derniere version.' }
else { 'VERDICT : derniere version installee, jeu ferme. On peut lancer.' }
