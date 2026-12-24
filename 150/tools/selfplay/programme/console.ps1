# The same program in a terminal, for SteamOS (no Windows window there): choose, start, follow, stop, take up again, prepare the zip.
# All the logic is in moteur.ps1.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'moteur.ps1')
$Root = Split-Path $PSScriptRoot -Parent

$settings = Read-Settings $Root
$versions = @($settings.versions)
if ($versions.Count -lt 2) { throw 'reglages.json doit lister au moins deux versions de robots.' }
$work = Get-WorkFolder $Root $settings
# Each machine has its number, so that no two ever play the same draws: asked once, kept in reglages.json.
if (-not $settings.machine) {
    $names = 'Legion Go 2', 'Steam Deck', 'Une autre machine'
    Write-Host 'Quelle est cette machine ?'; for ($i = 0; $i -lt 3; $i++) { Write-Host "  $($i + 1). $($names[$i])" }
    do { $typed = Read-Host 'Numéro, puis Entrée' } until ($typed -in '1', '2', '3')
    # 1 is the Windows PC.
    $settings | Add-Member -NotePropertyName machine -NotePropertyValue ([int] $typed + 1) -Force
    [IO.File]::WriteAllText((Join-Path $Root 'reglages.json'), ($settings | ConvertTo-Json -Depth 6))
}
# One program at a time.
try { $lock = [IO.File]::Open((Join-Path $Root 'programme.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
catch { Write-Host 'Le programme est déjà ouvert dans une autre fenêtre.'; $null = Read-Host 'Entrée pour fermer'; exit 1 }

function Select-One([string] $Title, [string[]] $Items, [int] $Default) {
    Write-Host ''; Write-Host $Title
    for ($i = 0; $i -lt $Items.Count; $i++) { Write-Host ('  {0}. {1}' -f ($i + 1), $Items[$i]) }
    while ($true) {
        $typed = Read-Host "Numéro, puis Entrée (Entrée seule : $($Default + 1))"
        if (-not $typed) { return $Default }
        $n = 0
        if ([int]::TryParse($typed, [ref] $n) -and $n -ge 1 -and $n -le $Items.Count) { return $n - 1 }
    }
}
function Read-Number([string] $Title, [double] $Default, [double] $Min, [double] $Max) {
    while ($true) {
        $typed = (Read-Host "$Title (Entrée seule : $Default)") -replace ',', '.'
        if (-not $typed) { return $Default }
        $n = 0.0
        if ([double]::TryParse($typed, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref] $n) -and $n -ge $Min -and $n -le $Max) { return $n }
    }
}

function Test-Key {
    if ([Console]::IsInputRedirected) { return $null }
    if ([Console]::KeyAvailable) { return [Console]::ReadKey($true).KeyChar.ToString().ToLowerInvariant() }
    $null
}

function Invoke-Run($A, $B, [string] $Mode, [int] $Games, [double] $Minutes, [int] $Jobs, [string] $Folder) {
    foreach ($v in $A, $B) {
        if ($v.cartes -and $Mode -notin @($v.cartes)) { Write-Host "La version « $($v.nom) » ne change rien sur cette carte."; return }
    }
    $problem = Get-SpaceProblem $work $settings
    if ($problem) { Write-Host "Impossible de lancer : $problem."; return }
    $s = Start-Session $Root $settings $A $B $Mode $Games $Minutes $Jobs $Folder
    $why = 'Arrêté. Les parties finies sont gardées : « Reprendre » continue cette série.'
    $done = $false; $checked = Get-Date; $null = Get-Usage
    try {
        while ($true) {
            # A passing error (a file busy) must not end the night.
            try {
                if ($s.Process.HasExited) {
                    if ($s.Process.ExitCode -eq 0) { $why = 'Terminé.'; $done = $true }
                    else { $why = "L'outil s'est arrêté sur une erreur (code $($s.Process.ExitCode)) : $(@(Get-Content -LiteralPath (Join-Path $s.Folder 'erreurs.txt') -Tail 3) -join ' ')" }
                    break
                }
                if (Test-TimeOver $s) { $why = 'Temps écoulé. Les parties non finies ne sont pas comptées.'; $done = $true; break }
                if (((Get-Date) - $checked).TotalSeconds -ge 60) {
                    $checked = Get-Date
                    Save-Choice $s
                    $problem = Get-SpaceProblem $work $settings
                    if ($problem) { $why = "Arrêt : $problem."; break }
                }
                $summary = Get-Summary (Read-Games $s.Journal) $s.NameA $s.NameB
                $lines = @(Format-Score $summary $s.NameA $s.NameB) + @(Format-Left $s $summary) + @(Format-Machine $s $summary)
                if (-not [Console]::IsOutputRedirected) { Clear-Host }
                Write-Host "En cours : $($s.NameA) contre $($s.NameB)"; Write-Host ''
                $lines | ForEach-Object { Write-Host $_ }
                Write-Host ''; Write-Host 'Appuie sur A pour arrêter. Fermer la fenêtre arrête aussi.'
                [IO.File]::WriteAllText((Join-Path $s.Folder 'resume.txt'), ($lines -join "`n"))
            }
            catch { Write-Host "Erreur d'affichage, les parties continuent : $($_.Exception.Message)" }
            $stop = $false
            for ($i = 0; $i -lt 20 -and -not $s.Process.HasExited; $i++) { if ((Test-Key) -eq 'a') { $stop = $true; break }; Start-Sleep -Milliseconds 250 }
            if ($stop) { break }
        }
    }
    finally {
        Stop-Session $s
        Save-Choice $s -Done:$done
        Clear-SessionTemp $s
    }
    Write-Host ''; Write-Host $why
    Format-Score (Get-Summary (Read-Games $s.Journal) $s.NameA $s.NameB) $s.NameA $s.NameB | ForEach-Object { Write-Host $_ }
}

try {
    while ($true) {
        $old = Get-Unfinished $Root
        $items = @('Lancer avec les valeurs par défaut (1 heure, Faille)', 'Choisir puis lancer', 'Préparer l''envoi', 'Quitter')
        if ($old) { $items += "Reprendre la dernière série ($($old.a) contre $($old.b))" }
        Write-Host ''; Write-Host "PARTIES DE ROBOTS  (machine $($settings.machine))"
        $choice = Select-One 'Que veux-tu faire ?' $items $(if ($old) { 4 } else { 0 })
        try {
            if ($choice -eq 3) { break }
            elseif ($choice -eq 2) {
                $zip = New-SendZip $Root $settings.machine
                if (-not $zip) { Write-Host 'Aucun nouveau résultat à envoyer.'; continue }
                Write-Host ('Fichier prêt ({0} Mo) : {1}' -f [math]::Ceiling((Get-Item -LiteralPath $zip).Length / 1MB), $zip)
                Write-Host 'Glisse-le dans la page du projet.'
                if (Get-Command xdg-open -ErrorAction SilentlyContinue) {
                    & xdg-open (Split-Path $zip -Parent) 2>$null
                    if ($settings.page -and $settings.page.StartsWith('https://')) { & xdg-open $settings.page 2>$null }
                }
            }
            elseif ($choice -eq 4) {
                $a = $versions | Where-Object nom -eq $old.a | Select-Object -First 1
                $b = $versions | Where-Object nom -eq $old.b | Select-Object -First 1
                if (-not $a -or -not $b) { Write-Host 'Les versions de cette série ne sont plus dans reglages.json.'; continue }
                Invoke-Run $a $b $old.mode ([int] $old.parties) ([double] $old.minutes) ([int] $old.en_meme_temps) $old.dossier
            }
            else {
                $map = 0; $first = 0; $second = 1; $games = 0; $minutes = 60.0; $jobs = Get-DefaultJobs $settings
                if ($choice -eq 1) {
                    $map = Select-One 'Carte' @($Modes.Keys) 0
                    $names = @($versions | ForEach-Object nom)
                    $first = Select-One 'Version A' $names 0
                    $second = Select-One 'Version B (adversaire)' $names 1
                    if ($first -eq $second) { Write-Host 'Choisis deux versions différentes.'; continue }
                    if ((Select-One 'Durée ou nombre ?' @('Pendant un nombre d''heures (0 = jour et nuit jusqu''à arrêt)', 'Un nombre de parties') 0) -eq 0) {
                        $hours = Read-Number 'Heures' 1 0 10000
                        $minutes = if ($hours -eq 0) { 1e9 } else { $hours * 60 }
                    }
                    else { $games = [int] (Read-Number 'Parties' 32 2 1000000) }
                    $jobs = [int] (Read-Number 'Parties en même temps' $jobs 1 ([Environment]::ProcessorCount))
                }
                Invoke-Run $versions[$first] $versions[$second] @($Modes.Values)[$map] $games $minutes $jobs ''
            }
        }
        catch { Write-Host "Erreur : $($_.Exception.Message)" }
    }
}
finally { $lock.Dispose() }
