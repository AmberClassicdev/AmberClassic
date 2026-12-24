<#
Reads the kept games of one series (match simulate --keep) and says where side A and side B differ: gold, farm and deaths over time, where they die,
what their team aims come to, and how long a won game takes to end.

    pwsh -File look.ps1 -Journal results\name.jsonl -Games games
#>
param([Parameter(Mandatory)] [string] $Journal, [Parameter(Mandatory)] [string] $Games)
$ErrorActionPreference = 'Stop'
$culture = [cultureinfo]::InvariantCulture
$sum = @{}; $count = @{}
function Add([string] $key, [double] $value) { $sum[$key] = [double]$sum[$key] + $value; $count[$key] = 1 + [int]$count[$key] }
function Mean([string] $key, [string] $format = '0.0') { if ($count[$key]) { ($sum[$key] / $count[$key]).ToString($format, $culture) } else { '-' } }
$plans = @{}; $styles = @{}; $games0 = 0; $wins = 0; $over = 0; $minutes = [Collections.Generic.List[double]]::new(); $pairs = @{}
foreach ($line in [IO.File]::ReadLines((Resolve-Path $Journal).Path)) {
    if (-not $line.Trim()) { continue }
    $j = $line | ConvertFrom-Json -AsHashtable
    $file = Join-Path $Games "$($j.key).json.gz"
    if (-not (Test-Path -LiteralPath $file)) { continue }
    $stream = [IO.StreamReader]::new([IO.Compression.GZipStream]::new([IO.File]::OpenRead($file), [IO.Compression.CompressionMode]::Decompress))
    try { $g = $stream.ReadToEnd() | ConvertFrom-Json -AsHashtable } finally { $stream.Dispose() }
    $games0++
    $aTeam = if ($g.aIsOrder) { 'Order' } else { 'Chaos' }; $bTeam = if ($g.aIsOrder) { 'Chaos' } else { 'Order' }
    $won = if ($g.winner -eq $aTeam) { 'A' } elseif ($g.winner) { 'B' } else { '' }
    if ($won) { $over++; $minutes.Add($g.minutes); Add "minutes when $won wins" $g.minutes; Add "A as ${aTeam} wins" ([int]($won -eq 'A')); $pairs["$($g.seed)"] = [int]$pairs["$($g.seed)"] + $(if ($won -eq 'A') { 1 } else { -1 }) }
    if ($won -eq 'A') { $wins++ }
    foreach ($s in @($j.game.Look.A.Styles)) { if ($s -and $won) { if (-not $styles[$s]) { $styles[$s] = @(0, 0) }; $styles[$s][0]++; if ($won -eq 'A') { $styles[$s][1]++ } } }
    $col = @{}; $i = 0; foreach ($c in $g.trace.Columns) { $col[$c] = $i++ }
    $rows = $g.trace.Rows; $last = $rows[$rows.Count - 1]
    $buildings = @($g.trace.Columns | Where-Object { $_ -match ':hp$' -and ($_ -split ':').Count -eq 5 })
    $inhibitor = @{}; $first = @{}
    foreach ($side in 'A', 'B') {
        $team = if ($side -eq 'A') { $aTeam } else { $bTeam }; $foe = if ($side -eq 'A') { $bTeam } else { $aTeam }
        $heroes = @($g.trace.Columns | Where-Object { $_ -match "^${team}:.*:gold$" } | ForEach-Object { $_ -replace ':gold$', '' })
        $foes = @($g.trace.Columns | Where-Object { $_ -match "^${foe}:.*:gold$" } | ForEach-Object { $_ -replace ':gold$', '' })
        foreach ($at in 600, 900, 1200, 1500) {
            $row = $rows | Where-Object { $_[0] -ge $at } | Select-Object -First 1
            if ($null -eq $row) { continue }
            foreach ($what in 'gold', 'cs', 'deaths', 'level') { $total = 0.0; foreach ($h in $heroes) { $total += $row[$col["${h}:$what"]] }; Add "$side $what $($at / 60)" $total }
        }
        # Where they die: the last place alive, by how far it is from the enemy's nexus, and how many of each side stood within 1500.
        foreach ($h in $heroes) {
            $x = $col["${h}:x"]; $z = $col["${h}:z"]; $d = $col["${h}:deaths"]; $back = $col["${h}:back"]
            for ($k = 1; $k -lt $rows.Count; $k++) {
                if ($rows[$k][$d] -le $rows[$k - 1][$d]) { continue }
                $p = $rows[$k - 1]; $mine = 0; $theirs = 0; $down = 0
                foreach ($o in $heroes) { if ($p[$col["${o}:hp"]] -gt 0) { if ([Math]::Abs($p[$col["${o}:x"]] - $p[$x]) + [Math]::Abs($p[$col["${o}:z"]] - $p[$z]) -lt 2400) { $mine++ } } }
                foreach ($o in $foes) { if ($p[$col["${o}:hp"]] -gt 0) { if ([Math]::Abs($p[$col["${o}:x"]] - $p[$x]) + [Math]::Abs($p[$col["${o}:z"]] - $p[$z]) -lt 2400) { $theirs++ } } }
                $along = ($p[$x] + $p[$z]) / 2; if ($team -eq 'Chaos') { $along = 14000 - $along }
                $place = if ($along -gt 10700) { 'their base' } elseif ($along -gt 7300) { 'their half' } elseif ($along -gt 3500) { 'own half' } else { 'own base' }
                $phase = if ($p[0] -lt 840) { 'before 14' } else { 'after 14' }
                Add "$side deaths $phase $place" 1
                Add "$side deaths $phase $(if ($mine -lt $theirs) { 'outnumbered' } elseif ($mine -eq $theirs) { 'even' } else { 'ahead' })" 1
                if ($mine -le 1) { Add "$side deaths $phase alone" 1 }
            }
            # What the player is told to do, after 14 minutes, and how long he is dead.
            foreach ($row in $rows) { if ($row[0] -lt 840) { continue }; Add "$side time dead" ([int]($row[$back] -gt 0)); Add "$side time errand $([int]$row[$col["${h}:errand"]])" 1; Add "$side time all" 1 }
        }
        foreach ($b in $buildings) {
            if ($b -notlike "${foe}:*") { continue }
            $hit = $rows | Where-Object { $_[$col[$b]] -le 0 } | Select-Object -First 1
            if ($null -eq $hit) { continue }
            if ($b -match 'Inhibitor') { if (-not $inhibitor[$side] -or $hit[0] -lt $inhibitor[$side]) { $inhibitor[$side] = $hit[0] } }
            elseif ($b -match 'Turret') { if (-not $first[$side] -or $hit[0] -lt $first[$side]) { $first[$side] = $hit[0] } }
        }
        if ($first[$side]) { Add "$side first turret min" ($first[$side] / 60) }
        foreach ($plan in $g.plans) {
            if ($plan.Team -ne $team -or $plan.Sent -lt 2 -or $plan.To - $plan.From -lt 5) { continue }
            $target = ($plan.Target -split ' ')[0]; if ($plan.Kind -eq 'Boss') { $target = $plan.Target }
            $key = "$side $target"; if (-not $plans[$key]) { $plans[$key] = @{ n = 0; seconds = 0.0; there = 0.0 } }
            $plans[$key].n++; $plans[$key].seconds += $plan.To - $plan.From; $plans[$key].there += [Math]::Min(1, $plan.There / $plan.Sent); $plans[$key][$plan.End] = 1 + [int]$plans[$key][$plan.End]
        }
    }
    if ($won) {
        $lost = if ($won -eq 'A') { 'B' } else { 'A' }
        if ($inhibitor[$won]) { Add "$won wins: first inhibitor min" ($inhibitor[$won] / 60); Add "$won wins: from there to the end" ($g.minutes - $inhibitor[$won] / 60) }
        Add "$won wins: the other took an inhibitor" ([int][bool]$inhibitor[$lost])
        $gold = 0.0; $row = $rows | Where-Object { $_[0] -ge 1200 } | Select-Object -First 1
        if ($row) { foreach ($c in $g.trace.Columns) { if ($c -match ':gold$') { $gold += $(if ($c -like "$($g.winner):*") { 1 } else { -1 }) * $row[$col[$c]] } }; Add 'winner ahead at 20' ([int]($gold -gt 0)) }
    }
}
"$games0 games kept, $over over, A won $wins; same players both ways: A both $(@($pairs.Values | Where-Object { $_ -ge 2 }).Count), B both $(@($pairs.Values | Where-Object { $_ -le -2 }).Count)"
if ($over) { $order = @($minutes | Sort-Object); "minutes: median $($order[[int][Math]::Floor($order.Count / 2)].ToString($culture)); under 27: $(@($order | Where-Object { $_ -lt 27 }).Count), 27-30: $(@($order | Where-Object { $_ -ge 27 -and $_ -le 30 }).Count), 30-35: $(@($order | Where-Object { $_ -gt 30 -and $_ -le 35 }).Count), over 35: $(@($order | Where-Object { $_ -gt 35 }).Count)" }
foreach ($key in @($sum.Keys | Where-Object { $_ -notmatch '^[AB] (deaths|time|gold|cs|level)' } | Sort-Object)) { "${key}: $(Mean $key '0.00')" }
foreach ($what in 'gold', 'cs', 'level', 'deaths') { "$what of a team at 10/15/20/25: A " + ((10, 15, 20, 25 | ForEach-Object { Mean "A $what $_" }) -join ' / ') + '   B ' + ((10, 15, 20, 25 | ForEach-Object { Mean "B $what $_" }) -join ' / ') }
foreach ($key in @($sum.Keys | Where-Object { $_ -match '^A deaths (before|after)' } | Sort-Object)) { $other = $key -replace '^A', 'B'; "$($key.Substring(2)) a game: A $(($sum[$key] / $games0).ToString('0.00', $culture))   B $(([double]$sum[$other] / $games0).ToString('0.00', $culture))" }
foreach ($side in 'A', 'B') { "$side after 14 min: dead $(Mean "$side time dead" '0.0%'); told " + ((@($sum.Keys | Where-Object { $_ -like "$side time errand *" } | Sort-Object) | ForEach-Object { "$($_ -replace '.* ', ''): $(($sum[$_] / $sum["$side time all"]).ToString('0%', $culture))" }) -join ', ') }
foreach ($key in ($plans.Keys | Sort-Object)) { $p = $plans[$key]; "aims ${key}: $(($p.n / $games0).ToString('0.0', $culture)) a game, $(($p.seconds / $p.n).ToString('0', $culture)) s, there $(($p.there / $p.n).ToString('0%', $culture)); " + ((@($p.Keys | Where-Object { $_ -notin 'n', 'seconds', 'there' } | Sort-Object) | ForEach-Object { "$_ $(($p[$_] / $p.n).ToString('0%', $culture))" }) -join ', ') }
'A wins with a player of style: ' + ((@($styles.Keys | Sort-Object) | ForEach-Object { "$_ $($styles[$_][1])/$($styles[$_][0])" }) -join ', ')
