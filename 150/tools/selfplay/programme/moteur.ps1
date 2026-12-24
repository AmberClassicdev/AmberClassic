# Logic of the self-play program, without any window: settings, running the tool, reading its journal, the score, the zip to send.
# fenetre.ps1 is the Windows window on top of it. Works with Windows PowerShell 5.1 and PowerShell 7.

$Modes = [ordered]@{ 'Faille (5 contre 5)' = 'rift'; 'Forêt torturée (3 contre 3)' = 'treeline'; 'ARAM' = 'aram'; 'Dominion' = 'dominion' }

function Read-Settings([string] $Root) {
    $file = Join-Path $Root 'reglages.json'
    if (-not (Test-Path -LiteralPath $file)) { throw "Le fichier reglages.json manque dans $Root." }
    Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
}

function Resolve-Setting([string] $Root, [string] $Path) {
    if ([IO.Path]::IsPathRooted($Path)) { $Path } else { Join-Path $Root $Path }
}

# The whole work folder (the night loop's) may be above this program's own: "dossier_travail" in reglages.json.
function Get-WorkFolder([string] $Root, $Settings) {
    if ($Settings.dossier_travail) { (Resolve-Path -LiteralPath (Resolve-Setting $Root $Settings.dossier_travail)).Path } else { $Root }
}

# The night loop (loop.ps1) holds loop.lock while it runs.
function Test-LoopRunning([string] $Root) {
    $file = Join-Path $Root 'loop.lock'
    if (-not (Test-Path -LiteralPath $file)) { return $false }
    try { [IO.File]::Open($file, 'Open', 'ReadWrite', 'None').Dispose(); $false } catch { $true }
}

function Get-FolderGB([string] $Root) {
    [double] (Get-ChildItem -LiteralPath $Root -Recurse -File -Force -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum / 1GB
}

function Get-FreeGB([string] $Root) {
    $full = (Resolve-Path -LiteralPath $Root).Path
    # The disk that holds the folder: on Linux several are mounted, the longest mount point that starts the path is it.
    $drive = [IO.DriveInfo]::GetDrives() | Where-Object { $full.StartsWith($_.Name, [StringComparison]::OrdinalIgnoreCase) } | Sort-Object { $_.Name.Length } | Select-Object -Last 1
    $drive.AvailableFreeSpace / 1GB
}

# Null when there is room, else the reason to show. Limits: "place_max_go" and "place_libre_min_go" in reglages.json.
function Get-SpaceProblem([string] $Root, $Settings) {
    $MaxGB = if ($Settings.place_max_go) { [double] $Settings.place_max_go } else { 20 }
    $MinFreeGB = if ($Settings.place_libre_min_go) { [double] $Settings.place_libre_min_go } else { 15 }
    $size = Get-FolderGB $Root
    if ($size -gt $MaxGB) { return ('le dossier occupe {0:0.0} Go (limite {1} Go)' -f $size, $MaxGB) }
    $free = Get-FreeGB $Root
    if ($free -lt $MinFreeGB) { return ('il ne reste que {0:0.0} Go sur le disque (minimum {1} Go)' -f $free, $MinFreeGB) }
    $null
}

# Processor load in percent, free and total memory in GB.
$script:cpuBefore = $null
function Get-Usage {
    if ($env:OS -eq 'Windows_NT') {
        $os = Get-CimInstance Win32_OperatingSystem
        $cpu = (Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime
        return [pscustomobject]@{ Cpu = [double] $cpu; FreeGB = $os.FreePhysicalMemory / 1MB; TotalGB = $os.TotalVisibleMemorySize / 1MB }
    }
    $memory = @{}; foreach ($line in [IO.File]::ReadAllLines('/proc/meminfo')) { $part = $line -split '\s+'; $memory[$part[0].TrimEnd(':')] = [double] $part[1] }
    $ticks = @(([IO.File]::ReadAllLines('/proc/stat')[0] -split '\s+')[1..8] | ForEach-Object { [double] $_ })
    $now = [pscustomobject]@{ Total = ($ticks | Measure-Object -Sum).Sum; Idle = $ticks[3] + $ticks[4] }
    $cpu = $null
    if ($script:cpuBefore -and $now.Total -gt $script:cpuBefore.Total) { $cpu = 100 * (1 - ($now.Idle - $script:cpuBefore.Idle) / ($now.Total - $script:cpuBefore.Total)) }
    $script:cpuBefore = $now
    [pscustomobject]@{ Cpu = $cpu; FreeGB = $memory['MemAvailable'] / 1MB; TotalGB = $memory['MemTotal'] / 1MB }
}

# How many games at once: "parties_en_meme_temps" in reglages.json, else by the machine. A game takes under 1 GB here (measured: 1.7 GB for
# two), 4 GB are left to the system, and a quarter of the threads (2 at least): on a Ryzen 7 5700X3D, 14 at once gave only 2 % more than 12.
function Get-DefaultJobs($Settings) {
    $cores = [Environment]::ProcessorCount
    if ($Settings.parties_en_meme_temps) { return [math]::Min($cores, [int] $Settings.parties_en_meme_temps) }
    $byCores = $cores - [math]::Max(2, [int][math]::Floor($cores / 4))
    [int] [math]::Max(1, [math]::Min($byCores, [math]::Floor((Get-Usage).TotalGB - 4)))
}

# The newest session that was stopped or cut off (power, sleep, a closed window) before its end; null when there is none.
function Get-Unfinished([string] $Root) {
    $last = Get-ChildItem -LiteralPath (Join-Path $Root 'parties') -Directory -ErrorAction SilentlyContinue |
        Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'choix.json') } | Sort-Object Name | Select-Object -Last 1
    if (-not $last -or (Test-Path -LiteralPath (Join-Path $last.FullName 'fini'))) { return $null }
    $choice = Get-Content -LiteralPath (Join-Path $last.FullName 'choix.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $choice | Add-Member -NotePropertyName dossier -NotePropertyValue $last.FullName -PassThru
}

# Kept beside the results, rewritten while games run, so that the session can be taken up again.
function Save-Choice($Session, [switch] $Done) {
    $spent = $Session.SpentBefore + ((Get-Date) - $Session.Started).TotalMinutes
    $choice = @{ a = $Session.NameA; b = $Session.NameB; mode = $Session.Mode; parties = $Session.Games; minutes = $Session.Minutes; en_meme_temps = $Session.Jobs; deja = $spent }
    [IO.File]::WriteAllText((Join-Path $Session.Folder 'choix.json'), ($choice | ConvertTo-Json))
    if ($Done) { [IO.File]::WriteAllText((Join-Path $Session.Folder 'fini'), '') }
}

# Finished games an hour since this start; null before the first one.
function Get-Rate($Session, $Summary) {
    $new = $Summary.Played + $Summary.Crashed - $Session.PlayedBefore
    $hours = ((Get-Date) - $Session.Started).TotalHours
    if ($new -gt 0 -and $hours -gt 0) { $new / $hours } else { $null }
}

# The lines about the machine and the pace, shown under the score.
function Format-Machine($Session, $Summary) {
    $use = Get-Usage
    $load = if ($null -ne $use.Cpu) { '{0:0} %' -f $use.Cpu } else { '...' }
    'Processeur : {0}   Mémoire libre : {1:0.0} Go sur {2:0.0}' -f $load, $use.FreeGB, $use.TotalGB
    'Parties en même temps : {0}   Disque libre : {1:0.0} Go' -f $Session.Jobs, (Get-FreeGB $Session.Root)
    $rate = Get-Rate $Session $Summary
    if ($null -ne $rate) { 'Parties par heure : {0:0}' -f $rate }
}

# Time left: by the clock for a duration, else estimated from the pace.
function Format-Left($Session, $Summary) {
    function Time([double] $Minutes) { '{0} h {1:00} min' -f [int][math]::Floor($Minutes / 60), [int][math]::Floor($Minutes % 60) }
    $spent = $Session.SpentBefore + ((Get-Date) - $Session.Started).TotalMinutes
    "Temps écoulé : $(Time $spent)"
    if ($Session.Games -eq 0 -and $Session.Minutes -ge 1e8) { 'Temps restant : sans limite, jusqu''à ce que tu arrêtes'; return }
    if ($Session.Games -eq 0) { "Temps restant : $(Time ([math]::Max(0, $Session.Minutes - $spent)))"; return }
    "Parties prévues : $($Session.Games)"
    $rate = Get-Rate $Session $Summary
    if ($rate) { "Temps restant (estimation) : $(Time ([math]::Max(0, $Session.Games - $Summary.Played - $Summary.Crashed) / $rate * 60))" }
    else { 'Temps restant : connu après la première partie finie' }
}

function Test-TimeOver($Session) { $Session.Games -eq 0 -and $Session.SpentBefore + ((Get-Date) - $Session.Started).TotalMinutes -ge $Session.Minutes }

# Starts one session. A and B are entries of "versions" in reglages.json; Games 0 means "until Minutes is over".
# $Resume: the folder of an earlier session of the same choice; its finished games are kept and not played twice.
function Start-Session([string] $Root, $Settings, $A, $B, [string] $Mode, [int] $Games, [double] $Minutes, [int] $Jobs, [string] $Resume = '') {
    $tool = Resolve-Setting $Root $Settings.outil
    if (-not (Test-Path -LiteralPath $tool)) { throw "L'outil de parties est introuvable : $tool" }
    $stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'
    $folder = if ($Resume) { $Resume } else { Join-Path (Join-Path $Root 'parties') $stamp }
    $temp = Join-Path $folder 'tmp'
    New-Item -ItemType Directory -Force -Path $temp | Out-Null

    # A version is a built-in profile, or one with some settings changed.
    $profiles = @{}
    # "profils": a tuning file of the build (old.json names the present bots), whose profiles the versions may use.
    if ($Settings.profils) {
        $file = Resolve-Setting $Root $Settings.profils
        if (-not (Test-Path -LiteralPath $file)) { throw "Le fichier des versions est introuvable : $file" }
        foreach ($p in (Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json).profiles.PSObject.Properties) { $profiles[$p.Name] = $p.Value }
    }
    $names = foreach ($version in @($A, $B)) {
        $changes = @{}
        if ($version.changements) { foreach ($p in $version.changements.PSObject.Properties) { $changes[$p.Name] = $p.Value } }
        if ($changes.Count -eq 0) { $version.profil; continue }
        $name = if ($version -eq $A) { 'versionA' } else { 'versionB' }
        $changes['base'] = $version.profil
        $profiles[$name] = $changes
        $name
    }
    $tuning = Join-Path $folder 'versions.json'
    [IO.File]::WriteAllText($tuning, (@{ profiles = $profiles } | ConvertTo-Json -Depth 6))

    # A game is played twice with the sides swapped: a pair. Without a count, far more pairs than the time allows.
    $pairs = if ($Games -gt 0) { [int][math]::Ceiling($Games / 2) } else { 100000 }
    # Draws of its own for every session, and for every machine that has a number in reglages.json: no two ever play the same ones.
    $seriesFile = Join-Path $folder 'serie.txt'
    $series = if (Test-Path -LiteralPath $seriesFile) { [int] (Get-Content -LiteralPath $seriesFile -Raw) }
              elseif ($Settings.machine) { [int] $Settings.machine * 100000000 + (Get-Random -Minimum 0 -Maximum 100000000) }
              else { Get-Random -Minimum 10000 -Maximum 100000000 }
    [IO.File]::WriteAllText($seriesFile, "$series")
    $journal = Join-Path $folder 'parties.jsonl'
    $before = @(Read-Games $journal).Count
    $spent = 0.0
    if ($Resume) {
        # A stopped session is sent again with what it gains.
        Remove-Item -LiteralPath (Join-Path $folder 'envoye') -ErrorAction SilentlyContinue
        $old = Join-Path $folder 'choix.json'
        if (Test-Path -LiteralPath $old) { $spent = [double] (Get-Content -LiteralPath $old -Raw -Encoding UTF8 | ConvertFrom-Json).deja }
    }
    $words = @('match', 'duel', '--mode', $Mode, '--a', $names[0], '--b', $names[1], '--pairs', $pairs, '--series', $series,
        '--jobs', $Jobs, '--bot-tuning', "`"$tuning`"", '--journal', "`"$journal`"")
    # "garder": the folder where the tool keeps every game in numbers, for learning (builds that know --keep only).
    # "session": beside each session's results, so that the zip to send takes them along.
    if ($Settings.garder) {
        $keep = if ($Settings.garder -eq 'session') { Join-Path $folder 'apprentissage' } else { Resolve-Setting $Root $Settings.garder }
        $words += '--keep', "`"$keep`""
    }
    if ($Settings.environnement) { foreach ($p in $Settings.environnement.PSObject.Properties) { Set-Item -Path "Env:$($p.Name)" -Value (Resolve-Setting $Root $p.Value) } }
    $env:TEMP = $temp; $env:TMP = $temp; $env:TMPDIR = $temp
    # A tool published with its own runtime is a program; a .dll needs dotnet.
    $program = $tool
    if ($tool.EndsWith('.dll')) {
        $program = if ($Settings.dotnet -and $Settings.dotnet -ne 'dotnet') { Resolve-Setting $Root $Settings.dotnet } else { 'dotnet' }
        $words = @("`"$tool`"") + $words
    }
    # On Windows the tool shares the window's hidden console, so no black window opens.
    $window = @{}; if ($env:OS -eq 'Windows_NT') { $window.NoNewWindow = $true }
    $process = Start-Process -FilePath $program -ArgumentList ($words -join ' ') -PassThru -WorkingDirectory $temp `
        -RedirectStandardOutput (Join-Path $folder 'outil.txt') -RedirectStandardError (Join-Path $folder 'erreurs.txt') @window
    $null = $process.Handle   # or ExitCode stays empty
    # The night loop keeps the processor when both run.
    try { $process.PriorityClass = if (Test-LoopRunning (Get-WorkFolder $Root $Settings)) { 'Idle' } else { 'BelowNormal' } } catch { }
    $session = [pscustomobject]@{
        Root = $Root; Folder = $folder; Journal = $journal; Process = $process; Started = Get-Date; Jobs = $Jobs; SpentBefore = $spent; PlayedBefore = $before
        NameA = $A.nom; NameB = $B.nom; Mode = $Mode; Games = if ($Games -gt 0) { $pairs * 2 } else { 0 }; Minutes = $Minutes
    }
    Save-Choice $session
    $session
}

# Stops the tool and the games it started, nothing else.
function Stop-Session($Session) {
    if ($Session.Process.HasExited) { return }
    if ($env:OS -eq 'Windows_NT') { & taskkill.exe /PID $Session.Process.Id /T /F 2>&1 | Out-Null }
    else { $Session.Process.Kill($true) }
    $null = $Session.Process.WaitForExit(30000)
}

function Clear-SessionTemp($Session) {
    Remove-Item -LiteralPath (Join-Path $Session.Folder 'tmp') -Recurse -Force -ErrorAction SilentlyContinue
}

# The finished games. The tool appends while we read: share the file, and leave a half written last line for the next time. Only
# what is new is read: a console that plays day and night has tens of thousands of lines.
$script:read = @{}
function Read-Games([string] $Journal) {
    if (-not (Test-Path -LiteralPath $Journal)) { return @() }
    $known = $script:read[$Journal]
    if (-not $known) { $known = $script:read[$Journal] = @{ Offset = 0L; Games = [Collections.Generic.List[object]]::new() } }
    $stream = [IO.FileStream]::new($Journal, 'Open', 'Read', 'ReadWrite')
    try {
        if ($stream.Length -lt $known.Offset) { $known.Offset = 0L; $known.Games.Clear() }
        $null = $stream.Seek($known.Offset, 'Begin')
        $bytes = [byte[]]::new($stream.Length - $known.Offset)
        $got = 0; while ($got -lt $bytes.Length) { $n = $stream.Read($bytes, $got, $bytes.Length - $got); if ($n -le 0) { break }; $got += $n }
    }
    finally { $stream.Dispose() }
    $end = [Array]::LastIndexOf($bytes, [byte] 10)
    if ($end -ge 0) {
        $known.Offset += $end + 1
        foreach ($line in [Text.Encoding]::UTF8.GetString($bytes, 0, $end).Split("`n")) {
            if (-not $line.Trim()) { continue }
            try { $row = $line | ConvertFrom-Json } catch { continue }
            $known.Games.Add([pscustomobject]@{ Seed = $row.seed; AIsOrder = [bool] $row.game.AIsOrder; Outcome = $row.game.Outcome; AWon = $row.game.AWon; Minutes = [double] $row.game.Minutes })
        }
    }
    $known.Games.ToArray()
}

# Two-sided 95 % point of Student's t (same as SelfPlayStatistics.cs).
function Get-Student95([int] $Freedom) {
    $small = 12.706, 4.303, 3.182, 2.776
    if ($Freedom -le 4) { return $small[[math]::Max(1, $Freedom) - 1] }
    $z = 1.959964; $n = [double] $Freedom; $z3 = [math]::Pow($z, 3); $z5 = [math]::Pow($z, 5); $z7 = [math]::Pow($z, 7)
    $z + ($z3 + $z) / (4 * $n) + (5 * $z5 + 16 * $z3 + 3 * $z) / (96 * $n * $n) + (3 * $z7 + 19 * $z5 + 17 * $z3 - 15 * $z) / (384 * $n * $n * $n)
}

# Score of A against B. The unit is a pair (same draw, sides swapped), so that a strong team or side cancels out. A game not
# over at the time limit counts half for each. Below 12 pairs, or while the margin includes 50 %, nothing is concluded.
function Get-Summary($Games, [string] $NameA, [string] $NameB) {
    $Games = @($Games | Where-Object { $_ })   # no game yet reads as $null, not as one game
    $good = @($Games | Where-Object { $_.Outcome -ne 'crash' })
    $pairs = @($good | Group-Object Seed | Where-Object { $_.Count -eq 2 } | ForEach-Object {
        ($_.Group | ForEach-Object { if ($null -eq $_.AWon) { 0.5 } elseif ($_.AWon) { 1.0 } else { 0.0 } } | Measure-Object -Average).Average
    })
    $wonA = @($good | Where-Object { $_.AWon -eq $true }).Count
    $wonB = @($good | Where-Object { $null -ne $_.AWon -and -not $_.AWon }).Count
    $over = @($good | Where-Object { $null -ne $_.AWon })
    $summary = [ordered]@{
        Played = $good.Count; Crashed = $Games.Count - $good.Count; WonA = $wonA; WonB = $wonB; Unfinished = $good.Count - $wonA - $wonB
        Pairs = $pairs.Count; Share = $null; Margin = $null
        Minutes = if ($over.Count) { ($over | Measure-Object Minutes -Average).Average } else { $null }
        Verdict = 'trop tôt pour conclure'
    }
    if ($pairs.Count -ge 2) {
        $mean = ($pairs | Measure-Object -Average).Average
        $variance = ($pairs | ForEach-Object { ($_ - $mean) * ($_ - $mean) } | Measure-Object -Sum).Sum / ($pairs.Count - 1)
        # A spread of 0.15 at least: a few alike pairs must not read as certainty.
        $variance = [math]::Max($variance, 0.15 * 0.15)
        $margin = (Get-Student95 ($pairs.Count - 1)) * [math]::Sqrt($variance / $pairs.Count)
        $summary.Share = $mean; $summary.Margin = $margin
        if ($pairs.Count -ge 12) {
            $summary.Verdict = if ($mean - $margin -gt 0.5) { "$NameA est meilleure" } elseif ($mean + $margin -lt 0.5) { "$NameB est meilleure" } else { 'pas de différence nette' }
        }
    }
    [pscustomobject] $summary
}

function Format-Score($Summary, [string] $NameA, [string] $NameB) {
    $lines = @("Parties jouées : $($Summary.Played)" + $(if ($Summary.Crashed) { "  (plantées, non comptées : $($Summary.Crashed))" }))
    $lines += "Victoires : $NameA $($Summary.WonA), $NameB $($Summary.WonB), non finies $($Summary.Unfinished)"
    if ($null -ne $Summary.Share) {
        $lines += ('Score de {0} : {1:0} % (marge de {2:0} points, sur {3} paires)' -f $NameA, (100 * $Summary.Share), (100 * $Summary.Margin), $Summary.Pairs)
    }
    $lines += "Conclusion : $($Summary.Verdict)"
    if ($null -ne $Summary.Minutes) { $lines += ('Durée moyenne d''une partie finie : {0:0.0} min de jeu' -f $Summary.Minutes) }
    $lines
}

# Paths, the Windows user and the machine's name never leave in the zip.
function Hide-Personal([string] $Text) {
    $Text = $Text -replace '[A-Za-z]:(\\\\|\\|/)[^\r\n"''<>|]*', '<chemin>'
    $Text = $Text -replace '/(home|Users|run/media)/[^\s"'']*', '<chemin>'
    # "deck" is every Steam Deck's user: not personal, and part of ordinary words.
    foreach ($word in @($env:USERNAME, $env:USER, [Environment]::MachineName) | Where-Object { $_ -and $_.Length -ge 3 -and $_ -ne 'deck' -and $_ -ne 'root' }) { $Text = $Text -replace [regex]::Escape($word), '<masqué>' }
    $Text
}

# One zip with the results of every session of this folder not sent yet. Returns its path, or null when there is nothing new.
function New-SendZip([string] $Root, [string] $Machine = '') {
    $sessions = @(Get-ChildItem -LiteralPath (Join-Path $Root 'parties') -Directory -ErrorAction SilentlyContinue |
        Where-Object { (Test-Path -LiteralPath (Join-Path $_.FullName 'parties.jsonl')) -and -not (Test-Path -LiteralPath (Join-Path $_.FullName 'envoye')) })
    if (-not $sessions) { return $null }
    $send = Join-Path $Root 'envois'
    $stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'
    $stage = Join-Path $send "tmp-$stamp"
    foreach ($session in $sessions) {
        $to = Join-Path $stage $session.Name
        New-Item -ItemType Directory -Force -Path $to | Out-Null
        foreach ($name in 'parties.jsonl', 'outil.txt', 'erreurs.txt', 'resume.txt', 'versions.json') {
            $from = Join-Path $session.FullName $name
            if (-not (Test-Path -LiteralPath $from)) { continue }
            $stream = [IO.FileStream]::new($from, 'Open', 'Read', 'ReadWrite')
            try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
            [IO.File]::WriteAllText((Join-Path $to $name), (Hide-Personal $text))
        }
        # The games in numbers hold champions and figures only (SelfPlay.KeepGame): copied as they are.
        $kept = Join-Path $session.FullName 'apprentissage'
        if (Test-Path -LiteralPath $kept) { Copy-Item -LiteralPath $kept -Destination $to -Recurse }
    }
    $zip = Join-Path $send $(if ($Machine) { "resultats-machine$Machine-$stamp.zip" } else { "resultats-$stamp.zip" })
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
    Remove-Item -LiteralPath $stage -Recurse -Force
    foreach ($session in $sessions) { New-Item -ItemType File -Force -Path (Join-Path $session.FullName 'envoye') | Out-Null }
    $zip
}
