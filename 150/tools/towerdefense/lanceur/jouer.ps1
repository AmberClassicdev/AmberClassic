# Tower defense personnel : prépare une copie du client à côté de ce fichier, puis lance le serveur local et le jeu.
# Le client d'origine est seulement lu. Tout est dans ce dossier : le supprimer suffit à désinstaller.
param([string]$Carte, [string]$Difficulte, [string]$Champion, [string]$Source, [string]$Projets, [switch]$PreparerSeulement)
$ErrorActionPreference = 'Stop'
$ici = $PSScriptRoot
$client = Join-Path $ici 'client'
$serveur = Join-Path $ici 'serveur'
$empreinte = '0F830C6438F24270FDFAEA9702D20E6692FC7AFEE94BA048AD264A2C2E3BA1F0'
$port = 5487

function Choisir([string]$titre, [object[]]$choix, [int]$defaut) {
    Write-Host ''
    Write-Host $titre
    for ($i = 0; $i -lt $choix.Count; $i++) { Write-Host ('  {0}. {1}' -f ($i + 1), $choix[$i].Nom) }
    while ($true) {
        $lu = Read-Host ('Numéro (Entrée = {0})' -f $defaut)
        if ($lu -eq '') { return $choix[$defaut - 1].Cle }
        $n = 0
        if ([int]::TryParse($lu, [ref]$n) -and $n -ge 1 -and $n -le $choix.Count) { return $choix[$n - 1].Cle }
    }
}

function EstLeClient([string]$dossier) {
    $exe = Join-Path $dossier 'League of Legends.exe'
    (Test-Path -LiteralPath $exe) -and (Test-Path -LiteralPath (Join-Path $dossier 'DATA')) -and ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -eq $empreinte)
}

function ALesProjets([string]$dossier) {
    (Test-Path -LiteralPath (Join-Path $dossier 'lol_game_client\releases\0.0.0.68\DATA')) -and (Test-Path -LiteralPath (Join-Path $dossier 'lol_game_client_en_us\releases\0.0.0.112\DATA'))
}

function Copier([string]$de, [string]$vers) {
    & robocopy.exe $de $vers /E /MT:16 /R:2 /W:2 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "La copie de $de a échoué (robocopy $LASTEXITCODE)." }
    $global:LASTEXITCODE = 0
}

function Preparer {
    $dossiers = @($Source, 'C:\Client 150\patch-1.0.0.150-client-bundle\game', 'C:\Amberline 150\game') | Where-Object { $_ }
    $de = $dossiers | Where-Object { EstLeClient $_ } | Select-Object -First 1
    while (-not $de) {
        $lu = (Read-Host 'Client 1.0.0.150 introuvable. Dossier qui contient « League of Legends.exe »').Trim('"')
        if ($lu -and (EstLeClient $lu)) { $de = $lu } else { Write-Host 'Ce dossier ne contient pas le client 1.0.0.150.' }
    }
    $projets = @($Projets, (Join-Path $de 'projects'), 'C:\Amberline 150\game\projects') | Where-Object { $_ -and (ALesProjets $_) } | Select-Object -First 1
    if (-not $projets) { throw 'Les dossiers lol_game_client et lol_game_client_en_us sont introuvables (attendus dans C:\Amberline 150\game\projects).' }
    $libre = (New-Object System.IO.DriveInfo ([System.IO.Path]::GetPathRoot($ici))).AvailableFreeSpace
    if ($libre -lt 5GB) { throw 'Il faut 5 Go libres sur ce disque.' }
    Write-Host "Première fois : copie du client depuis $de (environ 3,5 Go)..."
    if (Test-Path -LiteralPath $client) { Remove-Item -LiteralPath $client -Recurse -Force }
    New-Item -ItemType Directory -Path $client | Out-Null
    Get-ChildItem -LiteralPath $de -File | Copy-Item -Destination $client
    Copier (Join-Path $de 'DATA') (Join-Path $client 'DATA')
    foreach ($projet in 'lol_game_client\releases\0.0.0.68', 'lol_game_client_en_us\releases\0.0.0.112') {
        Copier (Join-Path $projets $projet) (Join-Path $client "projects\$projet")
    }
    # Les textes anglais du client se posent sur ses données, comme le faisait son installation d'époque.
    Copier (Join-Path $projets 'lol_game_client_en_us\releases\0.0.0.112\DATA') (Join-Path $client 'DATA')
    Set-Content -LiteralPath (Join-Path $client 'pret.txt') -Value $de
}

if (-not (Test-Path -LiteralPath (Join-Path $client 'pret.txt'))) { Preparer }

$cartes = @(@{ Cle = 'spirales'; Nom = 'Spirales' }, @{ Cle = 'vallees'; Nom = 'Deux vallées' }, @{ Cle = 'carrefours'; Nom = 'Carrefours' })
$niveaux = @(@{ Cle = 'easy'; Nom = 'Facile' }, @{ Cle = 'normal'; Nom = 'Normal' }, @{ Cle = 'hard'; Nom = 'Difficile' }, @{ Cle = 'extreme'; Nom = 'Extrême' })
if (-not $PreparerSeulement) {
    if (-not $Carte) { $Carte = Choisir 'Carte' $cartes 1 }
    if (-not $Difficulte) { $Difficulte = Choisir 'Difficulté' $niveaux 2 }
    if (-not $Champion) { $Champion = Read-Host 'Champion, nom anglais sans espace (Entrée = Lux)'; if (-not $Champion) { $Champion = 'Lux' } }
}
if (-not $Carte) { $Carte = 'spirales' }
$carteDe = Join-Path $ici "cartes\$Carte\Map3"
if (-not (Test-Path -LiteralPath $carteDe)) { throw "Carte inconnue : $Carte" }
$carteVers = Join-Path $client 'LEVELS\Map3'
if (Test-Path -LiteralPath $carteVers) { Remove-Item -LiteralPath $carteVers -Recurse -Force }
Copier $carteDe $carteVers
Copier (Join-Path $ici 'ajouts\DATA') (Join-Path $client 'DATA')
Copy-Item -LiteralPath (Join-Path $ici 'HudChat.gfx') -Destination (Join-Path $client 'DATA\Menu\HudChat.gfx') -Force
if ($PreparerSeulement) { Write-Host 'Prêt.'; return }

$env:AMBERLINE_TD = '1'
$env:AMBERLINE_TD_DIFFICULTY = $Difficulte
$env:GAME_DATA_ROOT = $client
$journaux = Join-Path $ici 'journaux'
New-Item -ItemType Directory -Path $journaux -Force | Out-Null
$processus = Start-Process -FilePath (Join-Path $serveur 'Amberline.Server.exe') -WorkingDirectory $serveur -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput (Join-Path $journaux 'serveur.log') -RedirectStandardError (Join-Path $journaux 'serveur-erreurs.log') `
    -ArgumentList '--solo', '--bind', '127.0.0.1', '--port', $port, '--map-id', '3', '--order-champion', $Champion, '--log-dir', ('"{0}"' -f $journaux)
$null = $processus.Handle
try {
    Write-Host 'Démarrage du serveur...'
    Start-Sleep -Seconds 10
    if ($processus.HasExited) {
        Get-Content -LiteralPath (Join-Path $journaux 'serveur.log'), (Join-Path $journaux 'serveur-erreurs.log') -Tail 8 | Write-Host
        throw "Le serveur s'est arrêté. Le détail est dans $journaux."
    }
    Write-Host 'Lancement du jeu. Laisse cette fenêtre ouverte pendant la partie.'
    $jeu = Start-Process -FilePath (Join-Path $client 'League of Legends.exe') -WorkingDirectory $client -PassThru `
        -ArgumentList ('8394 "" "" "127.0.0.1 {0} MTIzNDU2Nzg5MDEyMzQ1Ng== 1"' -f $port)
    $jeu.WaitForExit()
} finally {
    if (-not $processus.HasExited) { $processus.Kill() }
}
