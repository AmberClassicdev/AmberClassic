<#
Makes the key that signs publications, and writes a publication: the packages, manifeste.json and its signature, in one folder
to be copied as it is to the file server. Nothing is sent from here.

    pwsh publier.ps1 cle -Dossier C:\amber-calcul\signature          # asks a password twice; keep cle-privee.pem out of the repository
    pwsh publier.ps1 signer -Cle ...\cle-privee.pem -Manifeste <manifeste.json>   # signs a manifest whose packages were made elsewhere
    pwsh publier.ps1 publier -Cle ...\cle-privee.pem -Sortie <folder> [-Precedent <last manifeste.json>]
        [-Juge <judge .json>] [-RobotsWindows <folder>] [-RobotsLinux <folder>] [-LogicielWindows <exe>] [-LogicielLinux <file>] [-NumeroLogiciel n]

A robots folder holds outil\ (published self-contained), scripts\, exehost\ and generations.json. What is not given stays as in -Precedent. Without -Cle the
manifest is written unsigned, for the action signer on the machine that holds the key.
#>
param(
    [Parameter(Mandatory, Position = 0)] [ValidateSet('cle', 'publier', 'signer')] [string] $Action,
    [string] $Dossier, [string] $Cle, [string] $Manifeste, [string] $Sortie, [string] $Precedent, [string] $Juge,
    [string] $RobotsWindows, [string] $RobotsLinux, [string] $LogicielWindows, [string] $LogicielLinux, [int] $NumeroLogiciel,
    [securestring] $MotDePasse)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Plain([securestring] $s) { [Net.NetworkCredential]::new('', $s).Password }
function Full($p) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($p) }

if ($Action -eq 'cle') {
    if (-not $Dossier) { throw '-Dossier manque' }
    $Dossier = Full $Dossier
    $private = Join-Path $Dossier 'cle-privee.pem'
    if (Test-Path -LiteralPath $private) { throw "une clé existe déjà : $private (rien n'est remplacé)" }
    if (-not $MotDePasse) {
        $MotDePasse = Read-Host 'Mot de passe de la clé (12 caractères au moins)' -AsSecureString
        if ((Plain $MotDePasse) -cne (Plain (Read-Host 'Encore une fois' -AsSecureString))) { throw 'les deux mots de passe diffèrent' }
    }
    if ((Plain $MotDePasse).Length -lt 12) { throw 'mot de passe trop court' }
    $null = New-Item -ItemType Directory -Force -Path $Dossier
    $key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
    $how = [Security.Cryptography.PbeParameters]::new('Aes256Cbc', [Security.Cryptography.HashAlgorithmName]::SHA256, 600000)
    [IO.File]::WriteAllText($private, $key.ExportEncryptedPkcs8PrivateKeyPem([char[]](Plain $MotDePasse), $how))
    [IO.File]::WriteAllText((Join-Path $Dossier 'cle-publique.pem'), $key.ExportSubjectPublicKeyInfoPem())
    Write-Output "Clé créée. La partie publique, à intégrer au logiciel : $(Join-Path $Dossier 'cle-publique.pem')"
    return
}

if ($Action -eq 'signer') {
    if (-not $Cle -or -not $Manifeste) { throw '-Cle et -Manifeste sont nécessaires' }
    $Manifeste = Full $Manifeste
    $bytes = [IO.File]::ReadAllBytes($Manifeste)
    Write-Output 'Ce qui va être signé :'
    foreach ($p in ([Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json).composants) { Write-Output ('  {0} ({1}) version {2} : {3}  {4}' -f $p.nom, $p.systeme, $p.numero, $p.fichier, $p.sha256) }
    if (-not $MotDePasse) { $MotDePasse = Read-Host 'Mot de passe de la clé' -AsSecureString }
    $key = [Security.Cryptography.ECDsa]::Create()
    $key.ImportFromEncryptedPem([IO.File]::ReadAllText((Full $Cle)), [char[]](Plain $MotDePasse))
    [IO.File]::WriteAllText("$Manifeste.sig", [Convert]::ToBase64String($key.SignData($bytes, [Security.Cryptography.HashAlgorithmName]::SHA256)))
    Write-Output "Signé : $Manifeste.sig"
    return
}

if (-not $Sortie) { throw '-Sortie est nécessaire' }
$Sortie = Full $Sortie
if ((Test-Path -LiteralPath $Sortie) -and (Get-ChildItem -LiteralPath $Sortie -Force)) { throw "le dossier de sortie n'est pas vide : $Sortie" }
if ($Cle) {
    if (-not $MotDePasse) { $MotDePasse = Read-Host 'Mot de passe de la clé' -AsSecureString }
    $key = [Security.Cryptography.ECDsa]::Create()
    $key.ImportFromEncryptedPem([IO.File]::ReadAllText((Full $Cle)), [char[]](Plain $MotDePasse))
}

$parts = [ordered]@{}
if ($Precedent) { foreach ($p in (Get-Content -LiteralPath $Precedent -Raw | ConvertFrom-Json).composants) { $parts["$($p.nom)/$($p.systeme)"] = $p } }
$null = New-Item -ItemType Directory -Force -Path $Sortie
$work = Join-Path ([IO.Path]::GetTempPath()) "publication-$PID"

# Never published: game files, settings (they hold local paths and the project's page), keys, debug symbols, journals.
$forbidden = '\.(pdb|inibin|raf|dat|luaobj|troybin|swf|dds|tga|sco|scb|skn|skl|anm|wpk|bnk|pem|jsonl|log)$|^reglages.*\.json$|^League of Legends'
function Add-Part($name, $system, $number, $folder) {
    $bad = Get-ChildItem -LiteralPath $folder -Recurse -File -Force | Where-Object { $_.Name -match $forbidden }
    if ($bad) { throw "fichiers qui ne doivent pas être publiés : $(($bad | Select-Object -First 5).FullName -join ', ')" }
    $file = "$name-$system-$number.zip"
    $zip = Join-Path $Sortie $file
    [IO.Compression.ZipFile]::CreateFromDirectory($folder, $zip)
    $parts["$name/$system"] = [pscustomobject]@{ nom = $name; systeme = $system; numero = $number; fichier = $file
        taille = (Get-Item -LiteralPath $zip).Length; sha256 = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant() }
}
function Next($name, $system) { 1 + [int] $parts["$name/$system"].numero }

try {
    if ($Juge) {
        $text = [IO.File]::ReadAllText((Full $Juge))
        $judge = $text | ConvertFrom-Json
        if ($judge.kind -ne 'amberline match judge' -or $judge.version -ne 1 -or $judge.fair_in_a_match -ne $true) { throw "ce fichier n'est pas un juge utilisable en partie" }
        if ($text -match '[A-Za-z]:\\\\|/home/|/Users/') { throw 'le juge contient un chemin de disque' }
        $folder = Join-Path $work 'juge'; $null = New-Item -ItemType Directory -Force -Path $folder
        Copy-Item -LiteralPath (Full $Juge) -Destination (Join-Path $folder 'juge.json')
        Add-Part 'juge' 'tous' (Next 'juge' 'tous') $folder
    }
    foreach ($robots in @(@('windows', $RobotsWindows, 'Amberline.Tools.exe'), @('linux', $RobotsLinux, 'Amberline.Tools'))) {
        $system, $folder, $program = $robots
        if (-not $folder) { continue }
        $folder = Full $folder
        if (-not (Test-Path -LiteralPath (Join-Path $folder "outil/$program"))) { throw "outil/$program manque dans $folder" }
        if (-not (Test-Path -LiteralPath (Join-Path $folder 'scripts'))) { throw "scripts manque dans $folder" }
        if (-not (Test-Path -LiteralPath (Join-Path $folder 'generations.json'))) { throw "generations.json manque dans $folder" }
        Add-Part 'robots' $system (Next 'robots' $system) $folder
    }
    foreach ($software in @(@('windows', $LogicielWindows, 'PartiesRobots.exe'), @('linux', $LogicielLinux, 'PartiesRobots'))) {
        $system, $file, $program = $software
        if (-not $file) { continue }
        if ($NumeroLogiciel -lt (Next 'logiciel' $system)) { throw "-NumeroLogiciel doit être la constante Update.Build de ce logiciel (au moins $(Next 'logiciel' $system))" }
        $folder = Join-Path $work "logiciel-$system"; $null = New-Item -ItemType Directory -Force -Path $folder
        Copy-Item -LiteralPath (Full $file) -Destination (Join-Path $folder $program)
        Add-Part 'logiciel' $system $NumeroLogiciel $folder
    }
}
finally { if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force } }

$manifest = Join-Path $Sortie 'manifeste.json'
[IO.File]::WriteAllText($manifest, ([pscustomobject]@{ format = 1; composants = @($parts.Values) } | ConvertTo-Json -Depth 4))
if ($Cle) {
    $signature = $key.SignData([IO.File]::ReadAllBytes($manifest), [Security.Cryptography.HashAlgorithmName]::SHA256)
    [IO.File]::WriteAllText("$manifest.sig", [Convert]::ToBase64String($signature))
    Write-Output "Publication prête dans $Sortie"
}
else { Write-Output "Publication préparée dans $Sortie, PAS signée : action « signer » là où se trouve la clé." }
$parts.Values | ForEach-Object { '  {0} {1} version {2} : {3}' -f $_.nom, $_.systeme, $_.numero, $_.fichier }
Write-Output 'Les paquets inchangés ne sont pas recopiés ici : ils restent sur le serveur.'
