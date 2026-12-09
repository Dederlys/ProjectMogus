# Fabrique le son de la prise d'un piege du Trappeur (bruit de fer).
# Son de synthese : aucun echantillon du jeu ni d'un autre mod n'est repris.
#
# Histoire (9 decembre 2026), les series rejetees par l'utilisateur ne sont plus fabriquees :
#   1 a 3   claquements avec partiels de 1 a 7 kHz : « trop aigu les 3 » ;
#   4 a 6   clangs graves qui resonnent 0,1 a 0,5 s : « on dirait un bruit de cloche » ;
#   7 a 9   clacs secs et sourds ; 10 a 12  clic, ressort, claquement : « aucun ne me plait ».
# Serie 13 et suivantes : reglee sur des MESURES du son du piege de Better Other Roles
# (trapperTrap.raw, lui-meme un montage de deux sons Freesound en CC0), a la demande de
# l'utilisateur. Le fichier n'est pas repris : on en a mesure l'enveloppe, les frequences des
# partiels et leur amortissement, puis on refabrique un son de meme allure :
#   - un frottement faible de 40 ms ;
#   - un fracas dense de 150 ms : des dizaines de petits chocs qui excitent des partiels de fer
#     (270, 350 Hz pour le corps ; 1150 a 2800 Hz pour le metal) ;
#   - trois clics secs et aigus, 0,27 s, 0,42 s et 0,47 s apres le debut du fracas ;
#   - le ressort qui tinte encore une seconde, surtout a 1172 et 1629 Hz.
#   powershell -ExecutionPolicy Bypass -File .\docs\propositions\son-piege.ps1
$ErrorActionPreference = 'Stop'

Add-Type -TypeDefinition @'
using System;
using System.IO;

public static class SonPiege
{
    public const int Rate = 48000;

    // Une serie de petits chocs a intervalles irreguliers : chacun est un grain de bruit tres court.
    public static void Impacts(float[] excitation, double from, double to, double minGap, double maxGap,
        double gainStart, double gainEnd, double grain, int seed)
    {
        var random = new Random(seed);
        double t = from;
        while (t < to)
        {
            double part = (t - from) / (to - from);
            double gain = gainStart * Math.Pow(gainEnd / gainStart, part) * (0.4 + 0.6 * random.NextDouble());
            int start = (int)(t * Rate);
            int count = (int)(grain * 4 * Rate);
            for (int i = 0; i < count && start + i < excitation.Length; i++)
                excitation[start + i] += (float)(gain * Math.Exp(-i / (grain * Rate)) * (random.NextDouble() * 2 - 1));
            t += minGap + (maxGap - minGap) * random.NextDouble();
        }
    }

    // Le metal : chaque partiel est un resonateur (frequence, temps d'amortissement, force)
    // que les chocs font sonner.
    public static float[] Resonate(float[] excitation, double[] freqs, double[] decays, double[] gains)
    {
        var output = new float[excitation.Length];
        for (int p = 0; p < freqs.Length; p++)
        {
            double w = 2 * Math.PI * freqs[p] / Rate;
            double r = Math.Exp(-1.0 / (decays[p] * Rate));
            double a1 = 2 * r * Math.Cos(w), a2 = -r * r, b = gains[p] * Math.Sin(w);
            double y1 = 0, y2 = 0;
            for (int n = 0; n < excitation.Length; n++)
            {
                double y = a1 * y1 + a2 * y2 + b * excitation[n];
                output[n] += (float)y;
                y2 = y1; y1 = y;
            }
        }
        return output;
    }

    // Clics : bruit de quelques millisecondes.
    public static void Clicks(float[] buffer, double[] times, double[] gains, double decay, int seed)
    {
        var random = new Random(seed);
        for (int c = 0; c < times.Length; c++)
        {
            int start = (int)(times[c] * Rate);
            int count = (int)(decay * 8 * Rate);
            for (int i = 0; i < count && start + i < buffer.Length; i++)
                buffer[start + i] += (float)(gains[c] * Math.Exp(-i / (decay * Rate)) * (random.NextDouble() * 2 - 1));
        }
    }

    public static void Noise(float[] buffer, double from, double to, double gain, int seed)
    {
        var random = new Random(seed);
        int start = (int)(from * Rate), end = Math.Min(buffer.Length, (int)(to * Rate));
        for (int i = start; i < end; i++)
        {
            double part = (i - start) / (double)(end - start);
            buffer[i] += (float)(gain * Math.Min(1.0, part * 8) * (random.NextDouble() * 2 - 1));
        }
    }

    // Ne garde que la bande entre ces deux frequences (pentes douces ; 0 = pas de coupure).
    public static void Band(float[] buffer, double lowHz, double highHz)
    {
        if (highHz > 0)
        {
            double k = 1 - Math.Exp(-2 * Math.PI * highHz / Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                double state = 0;
                for (int i = 0; i < buffer.Length; i++) { state += k * (buffer[i] - state); buffer[i] = (float)state; }
            }
        }
        if (lowHz > 0)
        {
            double k = 1 - Math.Exp(-2 * Math.PI * lowHz / Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                double state = 0;
                for (int i = 0; i < buffer.Length; i++) { state += k * (buffer[i] - state); buffer[i] = (float)(buffer[i] - state); }
            }
        }
    }

    // Ajoute une couche, ramenee d'abord a une crete de 1 : les forces du melange se comparent.
    public static void Mix(float[] into, float[] from, double gain)
    {
        float peak = 0;
        foreach (var sample in from) peak = Math.Max(peak, Math.Abs(sample));
        if (peak <= 0) return;
        for (int i = 0; i < into.Length && i < from.Length; i++) into[i] += (float)(gain * from[i] / peak);
    }

    public static void Write(string path, float[] buffer)
    {
        float peak = 0;
        foreach (var sample in buffer) peak = Math.Max(peak, Math.Abs(sample));
        int fade = Rate / 20;
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            int bytes = buffer.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' }); writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2);
            writer.Write((short)2); writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' }); writer.Write(bytes);
            for (int i = 0; i < buffer.Length; i++)
            {
                double end = Math.Min(1.0, (buffer.Length - i) / (double)fade);
                double value = Math.Max(-1.0, Math.Min(1.0, buffer[i] / peak * 0.9 * end));
                writer.Write((short)(value * short.MaxValue));
            }
        }
    }
}
'@

$dossier = $PSScriptRoot
$rate = [SonPiege]::Rate
Remove-Item "$dossier\son-piege-*.wav" -ErrorAction SilentlyContinue

# Partiels mesures : frequence (Hz), amortissement (s), force.
# Corps grave du fracas, eteint en quelques centiemes de seconde.
$corps   = @(@(129, 0.020, 0.30), @(211, 0.020, 0.80), @(270, 0.022, 1.80), @(352, 0.020, 1.25), @(492, 0.020, 0.90), @(586, 0.018, 0.85), @(700, 0.020, 0.50))
# Metal du fracas, de 0,9 a 2,8 kHz.
$metal   = @(@(938, 0.030, 0.55), @(1148, 0.060, 0.50), @(1254, 0.090, 1.00), @(1324, 0.030, 0.30), @(1406, 0.035, 0.45), @(1605, 0.050, 0.90),
             @(1723, 0.090, 0.80), @(1781, 0.030, 0.40), @(2027, 0.020, 0.60), @(2191, 0.025, 0.90), @(2262, 0.020, 1.20), @(2473, 0.020, 1.45), @(2812, 0.015, 1.10), @(3300, 0.012, 0.60), @(3900, 0.010, 0.50))
# Ressort qui tinte : amortissements mesures sur la queue du son (22 a 45 dB par seconde).
# Il n'est lance que par les derniers gros chocs, pas par tout le fracas.
$ressort = @(@(1172, 0.26, 0.70), @(1629, 0.39, 0.47), @(1371, 0.21, 0.80), @(527, 0.26, 0.35), @(2191, 0.19, 0.45))

function New-Piege([string]$nom, [double]$duree, [double]$queue, [double]$forceFrottement, [double]$ecartMin, [double]$ecartMax, [double]$forceGrain) {
    $n = [int]($rate * $duree)
    # Chocs : denses et forts pendant 150 ms, puis plus rares et plus faibles pendant 120 ms.
    $chocs = New-Object 'float[]' $n
    [SonPiege]::Impacts($chocs, 0.040, 0.188, $ecartMin, $ecartMax, 1.0, 1.0, 0.0003, 51)
    [SonPiege]::Impacts($chocs, 0.188, 0.310, 0.0030, 0.0090, 1.00, 0.40, 0.0003, 52)
    $modes = $corps + $metal
    $f = [double[]]($modes | ForEach-Object { $_[0] }); $d = [double[]]($modes | ForEach-Object { $_[1] }); $g = [double[]]($modes | ForEach-Object { $_[2] })
    $fer = [SonPiege]::Resonate($chocs, $f, $d, $g)

    # Le ressort, lance par trois coups en fin de fracas.
    $coups = New-Object 'float[]' $n
    [SonPiege]::Clicks($coups, [double[]](0.100, 0.165, 0.186), [double[]](0.4, 1.0, 0.8), 0.00004, 56)
    $f = [double[]]($ressort | ForEach-Object { $_[0] }); $d = [double[]]($ressort | ForEach-Object { $_[1] * $queue }); $g = [double[]]($ressort | ForEach-Object { $_[2] })
    $tinte = [SonPiege]::Resonate($coups, $f, $d, $g)

    # Le bruit des chocs eux-memes, entre 1,5 et 5 kHz.
    $grain = New-Object 'float[]' $n; [SonPiege]::Mix($grain, $chocs, 1.0); [SonPiege]::Band($grain, 1500, 5000)

    # Frottement faible avant le fracas.
    $frottement = New-Object 'float[]' $n; [SonPiege]::Noise($frottement, 0.0, 0.040, 1.0, 53); [SonPiege]::Band($frottement, 600, 2400)

    # Clics secs et aigus : quelques-uns dans le fracas, puis trois nets apres.
    $clics = New-Object 'float[]' $n
    [SonPiege]::Clicks($clics, [double[]](0.046, 0.107, 0.113, 0.116, 0.119, 0.128, 0.171), [double[]](0.2, 0.4, 0.4, 0.4, 0.4, 0.45, 0.4), 0.0008, 54)
    [SonPiege]::Clicks($clics, [double[]](0.311, 0.314, 0.459, 0.513), [double[]](1.0, 0.8, 0.55, 0.45), 0.0015, 55)
    [SonPiege]::Band($clics, 2500, 5500)

    # Forces du melange, chaque couche ramenee a une crete de 1.
    $son = New-Object 'float[]' $n
    [SonPiege]::Mix($son, $fer, 1.0)
    [SonPiege]::Mix($son, $tinte, 0.27)
    [SonPiege]::Mix($son, $grain, $forceGrain)
    if ($forceFrottement -gt 0) { [SonPiege]::Mix($son, $frottement, $forceFrottement) }
    [SonPiege]::Mix($son, $clics, 0.70)
    # Sans frottement, le son commence au premier choc (a 40 ms).
    if ($forceFrottement -le 0) { $son = [float[]]($son[([int]($rate * 0.039))..($n - 1)]) }
    [SonPiege]::Write("$dossier\$nom", $son)
}

# 13. Au plus pres des mesures : frottement, fracas, clics, ressort qui tinte une seconde.
#     Avis de l'utilisateur : « pas mal mais le debut du son est parasite ». Garde pour comparer.
New-Piege 'son-piege-13-fracas-et-ressort.wav' 1.30 1.0 0.08 0.0018 0.0052 1.2
# 15. Le 13 sans le frottement du debut (un souffle de 40 ms) : le son part sur le premier choc.
New-Piege 'son-piege-15-sans-frottement.wav' 1.30 1.0 0 0.0018 0.0052 1.2
# 16. Sans frottement non plus, chocs plus serres et moins de bruit brut : fracas moins granuleux.
New-Piege 'son-piege-16-fracas-plus-lisse.wav' 1.30 1.0 0 0.0010 0.0030 0.7

Get-ChildItem "$dossier\son-piege-*.wav" | ForEach-Object { "{0}  {1} octets" -f $_.Name, $_.Length }
