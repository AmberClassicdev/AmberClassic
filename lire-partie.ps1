# lire-partie.ps1 : resume d'une partie 150, lecture seule, PowerShell 5.1 ou plus.
# Aucun nom de joueur, chat, adresse ni identifiant de compte dans la sortie : les joueurs deviennent J1, J2...
# powershell -NoProfile -ExecutionPolicy Bypass -File lire-partie.ps1 -Dossier "<...>\logs\<date>" [-De HH:mm:ss -A HH:mm:ss (UTC)]
# [-Memoire "<...>\bots-memory.json"]
param([Parameter(Mandatory=$true)][string]$Dossier, [string]$De = '', [string]$A = '', [string]$Memoire = '')
$ErrorActionPreference = 'Stop'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
try { [Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'Idle' } catch {}
function Lire([string]$p) { $s = New-Object IO.FileStream($p, 'Open', 'Read', 'ReadWrite, Delete'); New-Object IO.StreamReader($s) }
function Tout([string]$p) { $r = Lire $p; try { $r.ReadToEnd() } finally { $r.Dispose() } }
$meta = (Tout (Join-Path $Dossier 'meta.json')) | ConvertFrom-Json
$t0 = (New-Object DateTime(1970,1,1,0,0,0,([DateTimeKind]::Utc))).AddSeconds([double]$meta.t0_epoch)
function Heure($t) { $t0.AddSeconds([double]$t).ToString('HH:mm:ss.f') }
$de_s = -1.0; $a_s = -1.0
if ($De) {
  $jour = $t0.Date
  $x = $jour + [TimeSpan]::Parse($De); if ($x -lt $t0.AddHours(-1)) { $x = $x.AddDays(1) }
  $y = $jour + [TimeSpan]::Parse($A); if ($y -lt $x) { $y = $y.AddDays(1) }
  $de_s = ($x - $t0).TotalSeconds; $a_s = ($y - $t0).TotalSeconds
}
$inv = [Globalization.CultureInfo]::InvariantCulture
$reT = New-Object Text.RegularExpressions.Regex('"t":([0-9.]+),"cat":"([A-Z_]+)","lvl":"([A-Z]+)","msg":"((?:[^"\\]|\\.)*)"', 'Compiled')
$ecrit = (Get-Item (Join-Path $Dossier 'session.jsonl')).LastWriteTimeUtc
if (([DateTime]::UtcNow - $ecrit).TotalSeconds -lt 120) { 'REFUS : ce journal a ete ecrit il y a moins de 2 minutes, la partie est peut-etre en cours.'; exit 2 }
$reP = New-Object Text.RegularExpressions.Regex('"player_id":(\d+)', 'Compiled')
$joueur = @{}; $dernier = @{}; $trous = New-Object Collections.ArrayList; $nb = @{}; $ex = @{}; $paquets = @{}
$sante = New-Object Collections.ArrayList; $lents = New-Object Collections.ArrayList; $discon = New-Object Collections.ArrayList
$debut = $null; $fin = $null; $lignes = 0; $invs = @{}; $longs = New-Object Collections.ArrayList; $recuF = @{}; $envF = @{}
$noms = New-Object Collections.ArrayList
function Noter($o) { foreach ($q in $o.PSObject.Properties) { if ($q.Name -match '^(summoner|name|player|player_name|display_name|account|user)$' -and $q.Value -is [string] -and $q.Value.Length -ge 2) { [void]$noms.Add($q.Value) } } }
function J([string]$id) { if (-not $joueur.ContainsKey($id)) { $joueur[$id] = 'J' + ($joueur.Count + 1) }; $joueur[$id] }
$r = Lire (Join-Path $Dossier 'session.jsonl')
while ($null -ne ($l = $r.ReadLine())) {
  $lignes++
  $m = $reT.Match($l); if (-not $m.Success) { continue }
  $t = [double]::Parse($m.Groups[1].Value, $inv); $cat = $m.Groups[2].Value; $msg = $m.Groups[4].Value
  $dans = $de_s -ge 0 -and $t -ge $de_s -and $t -le $a_s
  if ($cat -eq 'PKT') {
    $recu = $l.Contains('"dir":"\u003C-"')
    if ($recu) {
      $p = $reP.Match($l)
      if ($p.Success) {
        $j = J $p.Groups[1].Value
        if ($dernier.ContainsKey($j)) { $e = $t - $dernier[$j]; if ($e -gt 0.7) { [void]$trous.Add([pscustomobject]@{ j = $j; t = $dernier[$j]; s = $e }) } }
        $dernier[$j] = $t
        if ($dans) { $k = $j + ' ' + [int][Math]::Floor($t); $recuF[$k] = 1 + [int]$recuF[$k] }
      }
    } elseif ($dans) { $k = [int][Math]::Floor($t); $envF[$k] = 1 + [int]$envF[$k] }
    continue
  }
  $n = ($msg -replace '0x[0-9A-Fa-f]+', '0xN') -replace '\d+', 'N'
  $cle = $m.Groups[3].Value + ' ' + $cat + ' ' + $n; $nb[$cle] = 1 + [int]$nb[$cle]
  if ($msg -eq 'match.started') { $debut = $t }
  elseif ($msg -eq 'match.ended') { $fin = $t }
  if ($msg -eq 'server.health') { [void]$sante.Add(($l | ConvertFrom-Json)); continue }
  if ($msg -eq 'tick.slow') { [void]$lents.Add(($l | ConvertFrom-Json)); continue }
  if ($msg -eq 'connection.disconnected') { [void]$discon.Add(($l | ConvertFrom-Json)); continue }
  if ($msg -eq 'auth.accepted') { Noter ($l | ConvertFrom-Json) }
  if ($msg -like 'unhandled*' -or $msg -like 'ignored ch*') { $paquets[$msg] = 1 + [int]$paquets[$msg] }
  if ($cat -eq 'INVARIANT') { $o = $l | ConvertFrom-Json; $k = $msg + ' ' + $o.unit_type + ' ' + $o.champion; $invs[$k] = 1 + [int]$invs[$k]
    if ($o.detail.duration -ge 2) { [void]$longs.Add("$(Heure $t) $msg $($o.unit_type) $($o.champion) $([int]$o.pos[0]),$([int]$o.pos[1]) duree $('{0:0.0}' -f $o.detail.duration) s") } }
  elseif (($m.Groups[3].Value -eq 'ERROR' -or $m.Groups[3].Value -eq 'WARN' -or $m.Groups[3].Value -eq 'FATAL') -and -not $ex.ContainsKey($cle)) {
    $o = $l | ConvertFrom-Json
    $tb = ''; if ($o.PSObject.Properties['tb']) { $tb = (([string]$o.tb -split "`n") | Select-Object -Skip 1 -First 6 | ForEach-Object { ($_.Trim() -replace ' in [A-Za-z]:\\.*$', '') }) -join ' / ' }
    $ex[$cle] = "$(Heure $t) hero=$($o.hero) component=$($o.component) exc=$($o.exc) detail=$($o.detail) $tb"
  }
}
$r.Dispose()
"== partie $($meta.session_id.Substring(0,8)) build $($meta.build) debut journal $($t0.ToString('yyyy-MM-dd HH:mm:ss'))Z lignes $lignes"
if ($debut -ne $null) { "match.started $(Heure $debut)Z" }; if ($fin -ne $null) { "match.ended $(Heure $fin)Z" }
'-- messages (hors paquets)'
$nb.GetEnumerator() | Sort-Object Value -Descending | ForEach-Object { '{0,7} {1}' -f $_.Value, $_.Key }
'-- premier exemple de chaque alerte ou erreur'
$ex.GetEnumerator() | ForEach-Object { $z = "$($_.Key) : $($_.Value)"; foreach ($q in $noms) { $z = $z.Replace($q, '<joueur>') }; $z }
'-- paquets non traites'; $paquets.GetEnumerator() | ForEach-Object { "$($_.Value) x $($_.Key)" }
'-- positions anormales'; $invs.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 25 | ForEach-Object { "$($_.Value) x $($_.Key)" }
'-- blocages de 2 s ou plus (60 premiers)'; $longs | Select-Object -First 60
'-- pas longs (tick.slow) : heure UTC, ms, dette'
$lents | ForEach-Object { "$(Heure $_.t) $($_.ms) $($_.debt_ms)" }
'-- server.health : resume, demarrage exclu'
$h = @($sante | Where-Object { $debut -ne $null -and $_.t -gt $debut + 20 })
if ($h.Count) {
  foreach ($c in 'step_mean_ms','step_max_ms','steps_over_33ms','pump_max_ms','gc_pause_ms','gc2','alloc_mb','heap_mb','sim_ms','delivery_ms','send_ms','route_resyncs','route_gaps_100','debt_ms','units') {
    $v = @($h | ForEach-Object { [double]$_.$c } | Sort-Object)
    '{0,-16} mediane {1,8:0.0}  p90 {2,8:0.0}  max {3,8:0.0}  total {4:0}' -f $c, $v[[int](($v.Count-1)*0.5)], $v[[int](($v.Count-1)*0.9)], $v[-1], ($v | Measure-Object -Sum).Sum
  }
}
'-- fenetres server.health les plus chargees (et toutes celles de la plage demandee) : heure, steps, moy, max, >33ms, pompe max, GC ms, gc2, sim, envoi, dette, unites'
$pire = @($h | Sort-Object { [double]$_.step_max_ms } -Descending | Select-Object -First 8)
$sante | Where-Object { ($pire -contains $_) -or ($de_s -ge 0 -and $_.t -ge $de_s - 11 -and $_.t -le $a_s + 11) } | ForEach-Object {
  "$(Heure $_.t) $($_.steps) $($_.step_mean_ms) $($_.step_max_ms) $($_.steps_over_33ms) $($_.pump_max_ms) $($_.gc_pause_ms) $($_.gc2) $($_.sim_ms) $($_.send_ms) $($_.debt_ms) $($_.units)" }
'-- silences de plus de 0,7 s dans les paquets recus, par joueur (tous en meme temps = serveur ou reseau du VPS ; un seul = son cote ; un joueur qui ne clique pas fait aussi des silences courts)'
$trous | Group-Object j | ForEach-Object { "$($_.Name) : $($_.Count) silences, max $('{0:0.0}' -f ($_.Group | Measure-Object s -Maximum).Maximum) s" }
$trous | Where-Object { ($de_s -ge 0 -and $_.t -ge $de_s -and $_.t -le $a_s) -or $_.s -ge 2 } | Select-Object -First 60 | ForEach-Object { "  $($_.j) $(Heure $_.t) $('{0:0.00}' -f $_.s) s" }
if ($de_s -ge 0) {
  '-- paquets notes par seconde dans la plage (journal echantillonne) : heure, envoyes, recus par joueur'
  $js = @($joueur.Values | Sort-Object)
  for ($s = [int][Math]::Floor($de_s); $s -le [int]$a_s; $s++) { "$(Heure $s) env=$([int]$envF[$s]) " + (($js | ForEach-Object { "$_=$([int]$recuF["$_ $s"])" }) -join ' ') }
}
'-- deconnexions'
$discon | ForEach-Object { "$(J ([string]$_.player_id)) $(Heure $_.t) $($_.reason) rtt=$($_.rtt_ms) var=$($_.rtt_variance_ms) envoyes=$($_.packets_sent) perdus=$($_.packets_lost)" }
$bp = Join-Path $Dossier 'bots-report.json'
if (Test-Path $bp) {
  $b = (Tout $bp) | ConvertFrom-Json
  "-- robots : carte $($b.Map), duree $($b.Time) s, final $($b.Final)"
  foreach ($s in $b.Seats) {
    $ta = @($s.TaskSeconds.PSObject.Properties | Sort-Object { [double]$_.Value } -Descending | Select-Object -First 8 | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join ' '
    $rw = @($s.RefusedWhy.PSObject.Properties | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join ' '
    $ca = @($s.CastAt.PSObject.Properties | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join '; '
    $mo = @($s.Deaths | ForEach-Object { "$($_.Time):$($_.Task)/$($_.Enemies)c$($_.Allies)$(if ($_.UnderTurret) {'/tour'})" }) -join ' '
    "$($s.Champion) $($s.Team) $($s.Profile) vivant=$($s.AliveSeconds) inactif=$($s.IdleSeconds) sorts=$($s.Casts -join '/') invoc=$($s.Summoners -join '/') refuses=$($s.Refused) sbires=$($s.LaneMinions)"
    "   taches: $ta"; if ($rw) { "   refus: $rw" }; "   lances: $ca"; "   morts: $mo"
  }
}
if ($Memoire -and (Test-Path $Memoire)) {
  $f = Get-Item $Memoire; "-- bots-memory.json : $($f.Length) octets, ecrit $($f.LastWriteTimeUtc.ToString('yyyy-MM-dd HH:mm:ss'))Z"
  $o = (Tout $Memoire) | ConvertFrom-Json
  foreach ($p in $o.PSObject.Properties) { $n = if ($p.Value -is [Array]) { "$($p.Value.Count) elements" } elseif ($p.Value -is [Management.Automation.PSCustomObject]) { "$(@($p.Value.PSObject.Properties).Count) entrees" } else { "$($p.Value)" }; "$($p.Name) : $n" }
}
