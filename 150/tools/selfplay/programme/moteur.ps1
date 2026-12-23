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

# Null when there is room, else the reason to show.
function Get-SpaceProblem([string] $Root, [double] $MaxGB = 20, [double] $MinFreeGB = 15) {
    $size = Get-FolderGB $Root
    if ($size -gt $MaxGB) { return ('le dossier occupe {0:0.0} Go (limite {1} Go)' -f $size, $MaxGB) }
    $free = ([IO.DriveInfo]::new([IO.Path]::GetPathRoot((Resolve-Path -LiteralPath $Root).Path))).AvailableFreeSpace / 1GB
    if ($free -lt $MinFreeGB) { return ('il ne reste que {0:0.0} Go sur le disque (minimum {1} Go)' -f $free, $MinFreeGB) }
    $null
}

# Starts one session. A and B are entries of "versions" in reglages.json; Games 0 means "until Minutes is over".
function Start-Session([string] $Root, $Settings, $A, $B, [string] $Mode, [int] $Games, [double] $Minutes, [int] $Jobs) {
    $tool = Resolve-Setting $Root $Settings.outil
    if (-not (Test-Path -LiteralPath $tool)) { throw "L'outil de parties est introuvable : $tool" }
    $stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'
    $folder = Join-Path (Join-Path $Root 'parties') $stamp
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
    # Draws of its own for every session and machine.
    $series = Get-Random -Minimum 10000 -Maximum 2000000000
    $journal = Join-Path $folder 'parties.jsonl'
    $words = @("`"$tool`"", 'match', 'duel', '--mode', $Mode, '--a', $names[0], '--b', $names[1], '--pairs', $pairs, '--series', $series,
        '--jobs', $Jobs, '--bot-tuning', "`"$tuning`"", '--journal', "`"$journal`"")
    # "garder": the folder where the tool keeps every game in numbers, for learning (builds that know --keep only).
    if ($Settings.garder) { $words += '--keep', "`"$(Resolve-Setting $Root $Settings.garder)`"" }
    if ($Settings.environnement) { foreach ($p in $Settings.environnement.PSObject.Properties) { Set-Item -Path "Env:$($p.Name)" -Value (Resolve-Setting $Root $p.Value) } }
    $env:TEMP = $temp; $env:TMP = $temp; $env:TMPDIR = $temp
    $dotnet = if ($Settings.dotnet -and $Settings.dotnet -ne 'dotnet') { Resolve-Setting $Root $Settings.dotnet } else { 'dotnet' }
    # On Windows the tool shares the window's hidden console, so no black window opens.
    $window = @{}; if ($env:OS -eq 'Windows_NT') { $window.NoNewWindow = $true }
    $process = Start-Process -FilePath $dotnet -ArgumentList ($words -join ' ') -PassThru -WorkingDirectory $temp `
        -RedirectStandardOutput (Join-Path $folder 'outil.txt') -RedirectStandardError (Join-Path $folder 'erreurs.txt') @window
    $null = $process.Handle   # or ExitCode stays empty
    # The night loop keeps the processor when both run.
    try { $process.PriorityClass = if (Test-LoopRunning (Get-WorkFolder $Root $Settings)) { 'Idle' } else { 'BelowNormal' } } catch { }
    [pscustomobject]@{
        Root = $Root; Folder = $folder; Journal = $journal; Process = $process; Started = Get-Date
        NameA = $A.nom; NameB = $B.nom; Mode = $Mode; Games = if ($Games -gt 0) { $pairs * 2 } else { 0 }; Minutes = $Minutes
    }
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

# The finished games. The tool appends while we read: share the file, and skip a half written last line.
function Read-Games([string] $Journal) {
    if (-not (Test-Path -LiteralPath $Journal)) { return @() }
    $stream = [IO.FileStream]::new($Journal, 'Open', 'Read', 'ReadWrite')
    try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    foreach ($line in $text.Split("`n")) {
        if (-not $line.Trim()) { continue }
        try { $row = $line | ConvertFrom-Json } catch { continue }
        [pscustomobject]@{ Seed = $row.seed; AIsOrder = [bool] $row.game.AIsOrder; Outcome = $row.game.Outcome; AWon = $row.game.AWon; Minutes = [double] $row.game.Minutes }
    }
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
    $Text = $Text -replace '/(home|Users)/[^\s"'']*', '<chemin>'
    foreach ($word in @($env:USERNAME, $env:COMPUTERNAME) | Where-Object { $_ -and $_.Length -ge 3 }) { $Text = $Text -replace [regex]::Escape($word), '<masqué>' }
    $Text
}

# One zip with the results of every session of this folder not sent yet. Returns its path, or null when there is nothing new.
function New-SendZip([string] $Root) {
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
    }
    $zip = Join-Path $send "resultats-$stamp.zip"
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
    Remove-Item -LiteralPath $stage -Recurse -Force
    foreach ($session in $sessions) { New-Item -ItemType File -Force -Path (Join-Path $session.FullName 'envoye') | Out-Null }
    $zip
}
