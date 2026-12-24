<#
Plays a list of self-play series one after another, alone, inside one folder, and stops by itself.

    pwsh -File loop.ps1 -Root C:\amber-calcul -Until '2026-12-24 10:00' [-MaxGB 20] [-MinFreeGB 15] [-Jobs 10]

Root holds:
    queue.txt   one series a line: name | build folder (under builds) | arguments of the tool (match simulate ...). Read again before each series, so lines
                may be added while it runs. '#' starts a comment. A line with 'forever' as its fourth part is played again with a new --series number
                whenever nothing else is left. A third part that starts with 'run' is another program and its words, '{tool}' standing for the
                build's Amberline.Tools.dll and '{jobs}' for -Jobs, as they are (judge/cycle.py learns round after round this way); it must go on where it was
                when it is started again.
    builds\     the tool's builds
    results\    <name>.txt (what the tool said), <name>.jsonl (every finished game); loop.log
    stop        create this file to stop at once; delete it and start again to go on: finished games are not played twice.
It needs no window: whoever starts it may hide it (a window left open stops it as soon as somebody selects text in it).
It writes nowhere else, installs nothing and starts nothing with Windows. The environment gives the game: GAME_DATA_ROOT, AMBERLINE_EXEHOST, AMBERLINE_AUTHORED_SCRIPTS.
#>
param(
    [Parameter(Mandatory)] [string] $Root,
    [Parameter(Mandatory)] [datetime] $Until,
    [double] $MaxGB = 20, [double] $MinFreeGB = 15, [int] $Jobs = 10, [int] $PollSeconds = 5)
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path -LiteralPath $Root).Path
$results = Join-Path $Root 'results'; $temp = Join-Path $Root 'tmp'
New-Item -ItemType Directory -Force -Path $results, $temp | Out-Null
$env:TEMP = $temp; $env:TMP = $temp; $env:TMPDIR = $temp
$log = Join-Path $results 'loop.log'
function Say($text) { $line = '{0:yyyy-MM-dd HH:mm:ss} {1}' -f (Get-Date), $text; Add-Content -LiteralPath $log -Value $line; Write-Output $line }

# One loop at a time in a folder.
$lock = [IO.File]::Open((Join-Path $Root 'loop.lock'), 'OpenOrCreate', 'ReadWrite', 'None')

$script:sized = [datetime]::MinValue; $script:size = 0.0
function Why-Stop {
    if ((Get-Date) -ge $Until) { return "it is $Until" }
    if (Test-Path -LiteralPath (Join-Path $Root 'stop')) { return 'a stop file is there' }
    if (((Get-Date) - $script:sized).TotalSeconds -ge 60) {
        $script:sized = Get-Date
        # The games' own files come and go meanwhile: one gone between its listing and its measure stopped the loop (24 December 2026).
        $sum = 0L
        $all = [IO.EnumerationOptions]@{ RecurseSubdirectories = $true; IgnoreInaccessible = $true; AttributesToSkip = 0 }
        foreach ($file in [IO.Directory]::EnumerateFiles($Root, '*', $all)) { try { $sum += [IO.FileInfo]::new($file).Length } catch { } }
        $script:size = $sum / 1GB
    }
    if ($script:size -gt $MaxGB) { return ('the folder holds {0:0.0} GB, more than {1}' -f $script:size, $MaxGB) }
    $free = ([IO.DriveInfo]::new([IO.Path]::GetPathRoot($Root))).AvailableFreeSpace / 1GB
    if ($free -lt $MinFreeGB) { return ('{0:0.0} GB free on the disk, less than {1}' -f $free, $MinFreeGB) }
    return $null
}

function Clear-Temp { Get-ChildItem -LiteralPath $temp -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue }

Say "start: until $Until, at most $MaxGB GB here, $MinFreeGB GB left free, $Jobs games at once"
$rounds = @{}; $failed = @{}; $errors = 0; $why = $null; $play = $null
try {
    while (-not $why) { try { while (-not ($why = Why-Stop)) {
        $lines = @(Get-Content -LiteralPath (Join-Path $Root 'queue.txt') -ErrorAction SilentlyContinue | Where-Object { $_ -match '\S' -and $_ -notmatch '^\s*#' })
        $series = $lines | ForEach-Object {
            $part = @($_.Split('|') | ForEach-Object { $_.Trim() })
            if ($part.Count -ge 3) { [pscustomobject]@{ Name = $part[0]; Build = $part[1]; Words = $part[2]; Forever = $part.Count -gt 3 -and $part[3] -eq 'forever' } }
        }
        $next = $series | Where-Object { -not $_.Forever -and -not (Test-Path -LiteralPath (Join-Path $results "$($_.Name).done")) -and $failed[$_.Name] -lt 3 } | Select-Object -First 1
        if ($null -eq $next) {
            $next = $series | Where-Object { $_.Forever -and $failed[$_.Name] -lt 3 } | Sort-Object { [int]$rounds[$_.Name] } | Select-Object -First 1
            if ($null -eq $next) { Start-Sleep -Seconds $PollSeconds; continue }
        }
        $name = $next.Name; $words = $next.Words
        $other = $words -match '^run\s+("[^"]+"|\S+)\s*(.*)$'
        if ($other) { $program = $Matches[1].Trim('"'); $rest = $Matches[2] }
        if ($next.Forever -and -not $other) {
            # The first round not finished yet, also after a restart.
            $round = 1; while (Test-Path -LiteralPath (Join-Path $results "$($next.Name)-$round.done")) { $round++ }
            $rounds[$next.Name] = $round; $name = "$($next.Name)-$round"; $words += " --series $(1000 + $round)"
        }
        Clear-Temp
        $tool = Join-Path $Root "builds/$($next.Build)/Amberline.Tools.dll"
        $said = Join-Path $results "$name.txt"
        $list = "`"$tool`" match $words --jobs $Jobs --journal `"$(Join-Path $results "$name.jsonl")`""
        if ($other) { $list = $rest.Replace('{tool}', "`"$tool`"").Replace('{jobs}', "$Jobs"); Say "run ${name}: $program $list" }
        else { $program = 'dotnet'; Say "play ${name}: match $words" }
        # No window of its own: closing it would end the games.
        $hidden = if ($IsWindows) { @{ WindowStyle = 'Hidden' } } else { @{} }
        $play = Start-Process $program -ArgumentList $list -PassThru -RedirectStandardOutput $said -RedirectStandardError "$said.err" -WorkingDirectory $temp @hidden
        $null = $play.Handle
        try { $play.PriorityClass = 'BelowNormal' } catch { Say "priority unchanged: $_" }
        while (-not $play.WaitForExit($PollSeconds * 1000)) {
            if ($why = Why-Stop) { $play.Kill($true); $null = $play.WaitForExit(30000); break }
        }
        if ($why) { break }
        if ($play.ExitCode -eq 0) { New-Item -ItemType File -Force -Path (Join-Path $results "$name.done") | Out-Null; Say "done $name" }
        else { $failed[$next.Name] = 1 + [int]$failed[$next.Name]; Say "FAILED $name (exit $($play.ExitCode)): $(Get-Content -LiteralPath "$said.err" -Tail 1)" }
    } }
        catch {
            # The loop's own error, not a game's: told, and it goes on with the same series (finished games are not played twice).
            $errors++
            try { Say "ERROR $errors in the loop, line $($_.InvocationInfo.ScriptLineNumber): $($_.Exception.Message)" } catch { }
            if ($play -and -not $play.HasExited) { $play.Kill($true); $null = $play.WaitForExit(30000) }
            if ($errors -ge 20) { $why = '20 errors in the loop' } else { Start-Sleep -Seconds 10 }
        }
    }
    Say "stop: $why"
}
finally {
    # Neither an hour, a file nor a limit: its window was closed or it was interrupted.
    if (-not $why) { try { Say 'stop: interrupted from outside (window closed, Ctrl+C or the like)' } catch { } }
    if ($play -and -not $play.HasExited) { $play.Kill($true) }
    Clear-Temp
    $lock.Dispose()
}
