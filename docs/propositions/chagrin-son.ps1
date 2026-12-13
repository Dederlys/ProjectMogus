# Son de l'animation de chagrin des Amoureux (demande de l'utilisateur le 13 decembre 2026 : "un son
# triste pour aller avec"). Sons maison, fabriques par ce script (aucun fichier du jeu ni d'ailleurs,
# donc aucune licence a suivre) : trois propositions de 3,0 s, calees sur l'animation
# (pleurs de 0,30 a 1,68 s, coeur fele a 0,84 s, chute de 1,68 a 2,16 s, choc au sol a 2,16 s).
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\chagrin-son.ps1              (les trois propositions)
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\chagrin-son.ps1 -Installer 2 (ecrit aussi Resources\Chagrin.wav)
# Sorties : docs\propositions\chagrin-son-1.wav (boite a musique), -2 (trombone triste), -3 (sanglots).
# Une note : depart (s), duree (s), frequence de depart et d'arrivee (Hz), timbre, force, extinction,
# vibrato (Hz), attaque (s). Timbres : 0 son pur, 1 triangle, 2 cuivre, 3 souffle, 4 boite a musique.
# L'apercu montre dans la conversation calcule le son avec les memes notes et la meme formule.
# (Script en ASCII pur.)
param([int]$Installer = 0)

$ErrorActionPreference = 'Stop'
$racine = Resolve-Path (Join-Path $PSScriptRoot '..\..')

Add-Type -TypeDefinition @'
using System;
using System.IO;
public static class ChagrinSon {
    public static double Render(string path, double seconds, double[][] notes) {
        int sr = 44100; int n = (int)(seconds * sr); double[] buf = new double[n]; Random rnd = new Random(7);
        foreach (double[] e in notes) {
            double t0 = e[0], dur = e[1], f0 = e[2], f1 = e[3]; int wave = (int)e[4];
            double gain = e[5], decay = e[6], vib = e[7], attack = e[8];
            int s0 = (int)(t0 * sr), len = (int)(dur * sr); double phase = 0;
            for (int i = 0; i < len && s0 + i < n; i++) {
                double tau = i / (double)sr, p = tau / dur;
                double f = f0 * Math.Pow(f1 / f0, p) + vib * Math.Sin(2 * Math.PI * 7 * tau);
                phase += 2 * Math.PI * f / sr;
                double v;
                if (wave == 1) v = 2 / Math.PI * Math.Asin(Math.Sin(phase));
                else if (wave == 2) v = (Math.Sin(phase) + 0.5 * Math.Sin(2 * phase) + 0.33 * Math.Sin(3 * phase) + 0.2 * Math.Sin(4 * phase) + 0.12 * Math.Sin(5 * phase)) / 1.6;
                else if (wave == 3) v = rnd.NextDouble() * 2 - 1;
                else if (wave == 4) v = (Math.Sin(phase) + 0.4 * Math.Sin(2 * phase) + 0.15 * Math.Sin(4 * phase)) / 1.3;
                else v = Math.Sin(phase);
                double env = Math.Min(1, tau / attack) * Math.Exp(-decay * p) * Math.Min(1, (dur - tau) / 0.03);
                buf[s0 + i] += v * gain * env;
            }
        }
        double peak = 0; foreach (double v in buf) peak = Math.Max(peak, Math.Abs(v));
        double k = peak > 0 ? 0.85 / peak : 1;
        using (BinaryWriter w = new BinaryWriter(File.Create(path))) {
            w.Write(new char[] { 'R', 'I', 'F', 'F' }); w.Write(36 + n * 2); w.Write(new char[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new char[] { 'd', 'a', 't', 'a' }); w.Write(n * 2);
            foreach (double v in buf) w.Write((short)Math.Round(v * k * 32767));
        }
        return peak;
    }
}
'@

$choc = @(2.16, 0.35, 90, 45, 0, 0.80, 3, 0, 0.003)
$felure = @(0.84, 0.05, 2000, 2000, 3, 0.20, 5, 0, 0.001)
$sons = @(
    @{ Nom = 'boite a musique'; Notes = @(
        @(0.30, 0.80, 659.3, 659.3, 4, 0.50, 4, 0, 0.005), @(0.57, 0.80, 587.3, 587.3, 4, 0.50, 4, 0, 0.005),
        @(0.84, 0.80, 523.3, 523.3, 4, 0.50, 4, 0, 0.005), $felure, @(1.11, 0.80, 493.9, 493.9, 4, 0.50, 4, 0, 0.005),
        @(1.38, 0.90, 440.0, 440.0, 4, 0.50, 4, 0, 0.005), @(1.68, 0.90, 349.2, 349.2, 4, 0.50, 4, 0, 0.005),
        @(1.95, 1.05, 329.6, 329.6, 4, 0.55, 3, 0, 0.005), $choc, @(2.20, 0.80, 220.0, 220.0, 4, 0.35, 3, 0, 0.005)) },
    @{ Nom = 'trombone triste'; Notes = @(
        @(0.30, 0.42, 293.7, 285, 2, 0.55, 0.8, 3, 0.03), @(0.78, 0.42, 277.2, 269, 2, 0.55, 0.8, 3, 0.03),
        @(1.26, 0.42, 261.6, 254, 2, 0.55, 0.8, 3, 0.03), @(1.74, 1.15, 246.9, 180, 2, 0.60, 1.2, 6, 0.03),
        @(2.16, 0.35, 90, 45, 0, 0.60, 3, 0, 0.003)) },
    @{ Nom = 'sanglots'; Notes = @(
        @(0.34, 0.22, 700, 480, 1, 0.50, 1.0, 8, 0.02), @(0.62, 0.24, 660, 450, 1, 0.50, 1.0, 8, 0.02), $felure,
        @(1.00, 0.24, 740, 500, 1, 0.50, 1.0, 8, 0.02), @(1.30, 0.28, 620, 420, 1, 0.50, 1.0, 8, 0.02),
        @(1.68, 0.50, 520, 160, 1, 0.55, 0.6, 0, 0.02), $choc) })

for ($i = 0; $i -lt $sons.Count; $i++) {
    $notes = New-Object 'double[][]' $sons[$i].Notes.Count
    for ($j = 0; $j -lt $notes.Length; $j++) { $notes[$j] = [double[]]$sons[$i].Notes[$j] }
    $fichier = Join-Path $PSScriptRoot "chagrin-son-$($i + 1).wav"
    $crete = [ChagrinSon]::Render($fichier, 3.0, $notes)
    "Son $($i + 1) ($($sons[$i].Nom)) : $($notes.Length) notes, crete avant mise a niveau $([Math]::Round($crete, 2)), $([Math]::Round((Get-Item $fichier).Length / 1024)) Ko"
    if ($Installer -eq $i + 1) { Copy-Item $fichier (Join-Path $racine 'Resources\Chagrin.wav') -Force; "Ecrit : Resources\Chagrin.wav (son $($i + 1))" }
}
