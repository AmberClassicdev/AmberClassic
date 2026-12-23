# The window: choose, start, follow, stop, prepare the zip to send. All the logic is in moteur.ps1.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
. (Join-Path $PSScriptRoot 'moteur.ps1')
$Root = Split-Path $PSScriptRoot -Parent

function Show-Message([string] $Text, [string] $Buttons = 'OK', [string] $Icon = 'Information') {
    [System.Windows.Forms.MessageBox]::Show($Text, 'Parties de robots', $Buttons, $Icon)
}

try {
    $settings = Read-Settings $Root
    $versions = @($settings.versions)
    if ($versions.Count -lt 2) { throw 'reglages.json doit lister au moins deux versions de robots.' }
    $work = Get-WorkFolder $Root $settings
    # One window at a time.
    try { $lock = [IO.File]::Open((Join-Path $Root 'programme.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
    catch { throw 'La fenêtre des parties de robots est déjà ouverte.' }
}
catch { $null = Show-Message "$($_.Exception.Message)" 'OK' 'Error'; exit 1 }

# Keeps the PC awake while games run; nothing is changed in Windows' settings.
Add-Type -Namespace Amber -Name Power -MemberDefinition '[System.Runtime.InteropServices.DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);'
function Set-Awake([bool] $On) {
    $continuous = [uint32] 2147483648   # ES_CONTINUOUS
    $null = [Amber.Power]::SetThreadExecutionState($(if ($On) { $continuous -bor [uint32] 1 } else { $continuous }))
}

[System.Windows.Forms.Application]::EnableVisualStyles()
$form = New-Object System.Windows.Forms.Form
$form.Text = 'Parties de robots'
$form.Font = New-Object System.Drawing.Font('Segoe UI', 10)
$form.ClientSize = New-Object System.Drawing.Size(620, 520)
$form.FormBorderStyle = 'FixedSingle'; $form.MaximizeBox = $false; $form.StartPosition = 'CenterScreen'
$form.AutoScaleDimensions = New-Object System.Drawing.SizeF(96, 96); $form.AutoScaleMode = 'Dpi'

function Add-Control($Type, [int] $X, [int] $Y, [int] $W, [int] $H, [string] $Text) {
    $control = New-Object "System.Windows.Forms.$Type"
    $control.SetBounds($X, $Y, $W, $H)
    if ($Text) { $control.Text = $Text }
    $form.Controls.Add($control)
    $control
}
function Add-List([int] $Y, [string] $Label, $Items, [int] $Selected) {
    $null = Add-Control Label 16 ($Y + 3) 190 24 $Label
    $list = Add-Control ComboBox 216 $Y 388 28 ''
    $list.DropDownStyle = 'DropDownList'
    foreach ($item in $Items) { $null = $list.Items.Add($item) }
    $list.SelectedIndex = $Selected
    $list
}
function Add-Number([int] $X, [int] $Y, [double] $Min, [double] $Max, [double] $Value, [int] $Decimals) {
    $number = Add-Control NumericUpDown $X $Y 90 28 ''
    $number.DecimalPlaces = $Decimals; $number.Minimum = $Min; $number.Maximum = $Max; $number.Value = $Value
    $number
}

$modeList = Add-List 16 'Carte' @($Modes.Keys) 0
$listA = Add-List 52 'Version A' @($versions | ForEach-Object nom) 0
$listB = Add-List 88 'Version B (adversaire)' @($versions | ForEach-Object nom) 1
$byTime = Add-Control RadioButton 16 128 190 28 'Pendant (heures)'
$byTime.Checked = $true
$hours = Add-Number 216 128 0.1 168 1 1
$byCount = Add-Control RadioButton 16 162 190 28 'Nombre de parties'
$count = Add-Number 216 162 2 100000 32 0
$null = Add-Control Label 16 201 190 24 'Parties en même temps'
$cores = [Environment]::ProcessorCount
$jobsDefault = if ($settings.parties_en_meme_temps) { [int] $settings.parties_en_meme_temps } else { [math]::Max(1, $cores - 6) }
$jobs = Add-Number 216 198 1 $cores ([math]::Min($cores, $jobsDefault)) 0

$start = Add-Control Button 16 240 190 36 'Lancer'
$stop = Add-Control Button 216 240 190 36 'Arrêter'
$send = Add-Control Button 414 240 190 36 'Préparer l''envoi'
$stop.Enabled = $false
$state = Add-Control TextBox 16 292 588 212 ''
$state.Multiline = $true; $state.ReadOnly = $true; $state.ScrollBars = 'Vertical'
$state.Text = 'Prêt. Choisis puis clique sur Lancer.'

$script:session = $null
$script:checked = [datetime]::MinValue
$choices = $modeList, $listA, $listB, $byTime, $hours, $byCount, $count, $jobs

function Format-Time([timespan] $Span) { '{0} h {1:00} min' -f [int][math]::Floor($Span.TotalHours), $Span.Minutes }

function Update-State([string] $Ending) {
    $s = $script:session
    $summary = Get-Summary (Read-Games $s.Journal) $s.NameA $s.NameB
    $lines = @(Format-Score $summary $s.NameA $s.NameB)
    $spent = (Get-Date) - $s.Started
    $lines += "Temps écoulé : $(Format-Time $spent)"
    if (-not $Ending) {
        if ($s.Games -eq 0) {
            $left = [timespan]::FromMinutes($s.Minutes) - $spent
            if ($left.Ticks -lt 0) { $left = [timespan]::Zero }
            $lines += "Temps restant : $(Format-Time $left)"
        }
        else {
            $done = $summary.Played + $summary.Crashed
            $lines += "Parties prévues : $($s.Games)"
            $lines += if ($done -gt 0) { "Temps restant (estimation) : $(Format-Time ([timespan]::FromSeconds($spent.TotalSeconds / $done * [math]::Max(0, $s.Games - $done))))" }
                      else { 'Temps restant : connu après la première partie finie' }
        }
    }
    $head = if ($Ending) { $Ending } else { "En cours : $($s.NameA) contre $($s.NameB)" }
    $state.Text = (@($head, '') + $lines) -join "`r`n"
    [IO.File]::WriteAllText((Join-Path $s.Folder 'resume.txt'), ((@("$($s.NameA) contre $($s.NameB), mode $($s.Mode)") + $lines) -join "`r`n"))
}

function Complete-Session([string] $Why) {
    $timer.Stop()
    Stop-Session $script:session
    Update-State $Why
    Clear-SessionTemp $script:session
    Set-Awake $false
    $script:session = $null
    foreach ($c in $choices) { $c.Enabled = $true }
    $start.Enabled = $true; $send.Enabled = $true; $stop.Enabled = $false
}

$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 3000
$timer.add_Tick({
    try {
        $s = $script:session
        if ($s.Process.HasExited) {
            if ($s.Process.ExitCode -eq 0) { Complete-Session 'Terminé.' }
            else {
                $errors = @(Get-Content -LiteralPath (Join-Path $s.Folder 'erreurs.txt') -Tail 3 -ErrorAction SilentlyContinue) -join ' '
                Complete-Session "L'outil s'est arrêté sur une erreur (code $($s.Process.ExitCode)) : $errors"
            }
            return
        }
        if ($s.Games -eq 0 -and ((Get-Date) - $s.Started).TotalMinutes -ge $s.Minutes) { Complete-Session 'Temps écoulé. Les parties non finies ne sont pas comptées.'; return }
        if (((Get-Date) - $script:checked).TotalSeconds -ge 60) {
            $script:checked = Get-Date
            $problem = Get-SpaceProblem $work
            if ($problem) { Complete-Session "Arrêt : $problem."; return }
        }
        Update-State ''
    }
    # A passing error (a file busy) must not end the night: show it and go on.
    catch { $state.Text = "Erreur d'affichage, les parties continuent : $($_.Exception.Message)" }
})

$start.add_Click({
    try {
        if ($listA.SelectedIndex -eq $listB.SelectedIndex) { $null = Show-Message 'Choisis deux versions différentes.' 'OK' 'Warning'; return }
        # "cartes" on a version: the maps where it differs from the others.
        foreach ($v in $versions[$listA.SelectedIndex], $versions[$listB.SelectedIndex]) {
            if ($v.cartes -and $Modes[[string] $modeList.SelectedItem] -notin @($v.cartes)) {
                $only = @($Modes.Keys | Where-Object { $Modes[$_] -in @($v.cartes) }) -join ', '
                $null = Show-Message "La version « $($v.nom) » ne change rien sur cette carte. Choisis : $only." 'OK' 'Warning'; return
            }
        }
        $problem = Get-SpaceProblem $work
        if ($problem) { $null = Show-Message "Impossible de lancer : $problem." 'OK' 'Warning'; return }
        if ((Test-LoopRunning $work) -and (Show-Message 'La boucle de nuit de Claude tourne en ce moment. Lancer quand même va la ralentir un peu, et toi aussi. Continuer ?' 'YesNo' 'Warning') -ne 'Yes') { return }
        $games = if ($byCount.Checked) { [int] $count.Value } else { 0 }
        $script:session = Start-Session $Root $settings $versions[$listA.SelectedIndex] $versions[$listB.SelectedIndex] $Modes[[string] $modeList.SelectedItem] $games ([double] $hours.Value * 60) ([int] $jobs.Value)
        $timer.Start()
        Set-Awake $true
        foreach ($c in $choices) { $c.Enabled = $false }
        $start.Enabled = $false; $send.Enabled = $false; $stop.Enabled = $true
        $state.Text = 'Démarrage... La première partie finie apparaît après quelques minutes.'
    }
    catch { $null = Show-Message "Le lancement a échoué : $($_.Exception.Message)" 'OK' 'Error' }
})

$stop.add_Click({ try { Complete-Session 'Arrêté à ta demande. Les parties finies sont gardées.' } catch { $null = Show-Message "$($_.Exception.Message)" 'OK' 'Error' } })

$send.add_Click({
    try {
        $zip = New-SendZip $Root
        if (-not $zip) { $null = Show-Message 'Aucun nouveau résultat à envoyer.'; return }
        $state.Text = "Fichier prêt :`r`n$zip`r`n`r`nGlisse-le dans la page du projet."
        Start-Process explorer.exe "/select,`"$zip`""
        if ($settings.page -and $settings.page.StartsWith('https://')) { Start-Process $settings.page }
    }
    catch { $null = Show-Message "La préparation a échoué : $($_.Exception.Message)" 'OK' 'Error' }
})

$form.add_FormClosing({
    param($origin, $closing)
    if (-not $script:session) { return }
    if ((Show-Message 'Des parties sont en cours. Les arrêter et fermer ?' 'YesNo' 'Question') -ne 'Yes') { $closing.Cancel = $true; return }
    Complete-Session 'Arrêté.'
})

try { $null = $form.ShowDialog() }
finally {
    if ($script:session) { Stop-Session $script:session }
    Set-Awake $false
    $lock.Dispose()
}
