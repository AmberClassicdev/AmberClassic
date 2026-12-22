# Compare un dossier app a son BUILD.json : manquants, empreintes differentes, fichiers en trop. Lecture seule. Code 0 = tout est identique.
param([Parameter(Mandatory)][string]$App)
$m = Get-Content -Raw -LiteralPath (Join-Path $App 'BUILD.json') | ConvertFrom-Json
$bad = 0; $known = @{}
foreach ($f in $m.files) {
  $p = Join-Path $App ($f.path -replace '/', '\'); $known[$p.ToLowerInvariant()] = 1
  if (-not (Test-Path -LiteralPath $p)) { "MANQUE $($f.path)"; $bad++; continue }
  if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash -ne $f.sha256) { "DIFFERENT $($f.path)"; $bad++ }
}
Get-ChildItem -LiteralPath $App -Recurse -File | Where-Object { -not $known.ContainsKey($_.FullName.ToLowerInvariant()) -and $_.FullName -ne (Join-Path $App 'BUILD.json') } | ForEach-Object { "EN TROP $($_.FullName.Substring($App.Length))" }
"version $($m.version), $($m.files.Count) entrees, $bad ecart(s)"
exit [int]($bad -ne 0)
