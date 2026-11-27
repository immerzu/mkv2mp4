#Requires -Version 7
<#
    mkv2mp4-gui.ps1 - Oberflaeche: links die eingelesenen MKV-Dateien,
    rechts die erzeugten MP4-Dateien. Remux, kein Neukodieren.

    Start: Doppelklick auf mkv2mp4-gui.cmd oder
           pwsh -NoProfile -File mkv2mp4-gui.ps1 [-Ordner "Z:\..."]
#>
[CmdletBinding()]
param([string]$Ordner, [switch]$Autostart)

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
. (Join-Path $PSScriptRoot 'mkv2mp4-lib.ps1')
Test-Mkv2Mp4Werkzeuge

[System.Windows.Forms.Application]::EnableVisualStyles()

$script:abbrechen = $false
$script:laeuft = $false
$script:logZeilen = [System.Collections.Generic.List[string]]::new()

function Add-LogZeile([string]$Text) { $script:logZeilen.Add($Text) }

function Get-StatusFarbe([string]$Status) {
    switch ($Status) {
        'OK' { return [System.Drawing.Color]::DarkGreen }
        'Fehler' { return [System.Drawing.Color]::Firebrick }
        'übersprungen' { return [System.Drawing.Color]::DarkGoldenrod }
        'abgebrochen' { return [System.Drawing.Color]::DimGray }
        'läuft...' { return [System.Drawing.Color]::DarkBlue }
        default { return [System.Drawing.Color]::Black }
    }
}

# ---------------------------------------------------------------- Fenster

$form = New-Object System.Windows.Forms.Form
$form.Text = 'MKV nach MP4 - verlustfrei umpacken'
$form.Size = New-Object System.Drawing.Size(1180, 680)
$form.MinimumSize = New-Object System.Drawing.Size(980, 560)
$form.StartPosition = 'CenterScreen'
$form.Font = New-Object System.Drawing.Font('Segoe UI', 9)

$lblOrdner = New-Object System.Windows.Forms.Label
$lblOrdner.Text = 'Quellordner:'
$lblOrdner.Location = New-Object System.Drawing.Point(12, 14)
$lblOrdner.AutoSize = $true
$form.Controls.Add($lblOrdner)

$txtOrdner = New-Object System.Windows.Forms.TextBox
$txtOrdner.Location = New-Object System.Drawing.Point(100, 11)
$txtOrdner.Size = New-Object System.Drawing.Size(940, 24)
$txtOrdner.Anchor = 'Top,Left,Right'
if ($Ordner) { $txtOrdner.Text = $Ordner }
$form.Controls.Add($txtOrdner)

$btnDurchsuchen = New-Object System.Windows.Forms.Button
$btnDurchsuchen.Text = 'Durchsuchen...'
$btnDurchsuchen.Location = New-Object System.Drawing.Point(1050, 10)
$btnDurchsuchen.Size = New-Object System.Drawing.Size(110, 26)
$btnDurchsuchen.Anchor = 'Top,Right'
$form.Controls.Add($btnDurchsuchen)

$chkUnterordner = New-Object System.Windows.Forms.CheckBox
$chkUnterordner.Text = 'Unterordner einbeziehen'
$chkUnterordner.Checked = $true
$chkUnterordner.Location = New-Object System.Drawing.Point(100, 42)
$chkUnterordner.AutoSize = $true
$form.Controls.Add($chkUnterordner)

$chkLoeschen = New-Object System.Windows.Forms.CheckBox
$chkLoeschen.Text = 'Quelle nach erfolgreicher Prüfung löschen'
$chkLoeschen.Location = New-Object System.Drawing.Point(300, 42)
$chkLoeschen.AutoSize = $true
$form.Controls.Add($chkLoeschen)

$chkUeberschreiben = New-Object System.Windows.Forms.CheckBox
$chkUeberschreiben.Text = 'Vorhandene MP4 überschreiben'
$chkUeberschreiben.Location = New-Object System.Drawing.Point(610, 42)
$chkUeberschreiben.AutoSize = $true
$form.Controls.Add($chkUeberschreiben)

$btnStart = New-Object System.Windows.Forms.Button
$btnStart.Text = 'Start'
$btnStart.Location = New-Object System.Drawing.Point(12, 72)
$btnStart.Size = New-Object System.Drawing.Size(130, 34)
$form.Controls.Add($btnStart)

$btnAbbrechen = New-Object System.Windows.Forms.Button
$btnAbbrechen.Text = 'Abbrechen'
$btnAbbrechen.Location = New-Object System.Drawing.Point(150, 72)
$btnAbbrechen.Size = New-Object System.Drawing.Size(130, 34)
$btnAbbrechen.Enabled = $false
$form.Controls.Add($btnAbbrechen)

$lblZaehler = New-Object System.Windows.Forms.Label
$lblZaehler.Text = '0 / 0'
$lblZaehler.Location = New-Object System.Drawing.Point(1030, 82)
$lblZaehler.Size = New-Object System.Drawing.Size(130, 20)
$lblZaehler.TextAlign = 'MiddleRight'
$lblZaehler.Anchor = 'Top,Right'
$form.Controls.Add($lblZaehler)

$bar = New-Object System.Windows.Forms.ProgressBar
$bar.Location = New-Object System.Drawing.Point(12, 114)
$bar.Size = New-Object System.Drawing.Size(1146, 18)
$bar.Anchor = 'Top,Left,Right'
$form.Controls.Add($bar)

$lblLinks = New-Object System.Windows.Forms.Label
$lblLinks.Text = 'Eingelesen (MKV): 0'
$lblLinks.Location = New-Object System.Drawing.Point(12, 142)
$lblLinks.Size = New-Object System.Drawing.Size(558, 20)
$lblLinks.Font = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Bold)
$form.Controls.Add($lblLinks)

$lblRechts = New-Object System.Windows.Forms.Label
$lblRechts.Text = 'Ausgabe (MP4): 0'
$lblRechts.Location = New-Object System.Drawing.Point(582, 142)
$lblRechts.Size = New-Object System.Drawing.Size(576, 20)
$lblRechts.Anchor = 'Top,Left,Right'
$lblRechts.Font = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Bold)
$form.Controls.Add($lblRechts)

$listeMkv = New-Object System.Windows.Forms.ListView
$listeMkv.Location = New-Object System.Drawing.Point(12, 164)
$listeMkv.Size = New-Object System.Drawing.Size(558, 410)
$listeMkv.Anchor = 'Top,Bottom,Left'
$listeMkv.View = 'Details'
$listeMkv.FullRowSelect = $true
$listeMkv.GridLines = $true
$listeMkv.HideSelection = $false
[void]$listeMkv.Columns.Add('MKV-Datei', 410)
[void]$listeMkv.Columns.Add('Status', 120)
$form.Controls.Add($listeMkv)

$listeMp4 = New-Object System.Windows.Forms.ListView
$listeMp4.Location = New-Object System.Drawing.Point(582, 164)
$listeMp4.Size = New-Object System.Drawing.Size(576, 410)
$listeMp4.Anchor = 'Top,Bottom,Left,Right'
$listeMp4.View = 'Details'
$listeMp4.FullRowSelect = $true
$listeMp4.GridLines = $true
$listeMp4.HideSelection = $false
[void]$listeMp4.Columns.Add('MP4-Datei', 430)
[void]$listeMp4.Columns.Add('Größe', 110)
$form.Controls.Add($listeMp4)

$lblStatus = New-Object System.Windows.Forms.Label
$lblStatus.Text = 'Bereit.'
$lblStatus.Location = New-Object System.Drawing.Point(12, 584)
$lblStatus.Size = New-Object System.Drawing.Size(1146, 24)
$lblStatus.Anchor = 'Bottom,Left,Right'
$form.Controls.Add($lblStatus)

# ---------------------------------------------------------------- Aktionen

function Get-OrdnerAuswahl {
    $d = New-Object System.Windows.Forms.FolderBrowserDialog
    $d.Description = 'Ordner mit MKV-Dateien wählen'
    $d.ShowNewFolderButton = $false
    if ($d.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { return $d.SelectedPath }
    return $null
}

$btnDurchsuchen.Add_Click({
    $p = Get-OrdnerAuswahl
    if ($p) { $txtOrdner.Text = $p }
})

$btnAbbrechen.Add_Click({
    if ($script:laeuft) {
        $script:abbrechen = $true
        $lblStatus.Text = 'Wird abgebrochen...'
    }
})

$form.Add_FormClosing({
    param($sender, $e)
    if ($script:laeuft) {
        $e.Cancel = $true
        $script:abbrechen = $true
    }
})

$btnStart.Add_Click({
    if ($script:laeuft) { return }
    $ordner = $txtOrdner.Text.Trim()
    if (-not $ordner -or -not (Test-Path -LiteralPath $ordner -PathType Container)) {
        [void][System.Windows.Forms.MessageBox]::Show('Bitte einen vorhandenen Ordner wählen.', 'mkv2mp4',
            'OK', 'Warning')
        return
    }

    $dateien = @(Get-ChildItem -LiteralPath $ordner -Recurse:$chkUnterordner.Checked -File -Filter '*.mkv' |
        Sort-Object FullName)
    if ($dateien.Count -eq 0) {
        [void][System.Windows.Forms.MessageBox]::Show('Keine MKV-Dateien gefunden.', 'mkv2mp4', 'OK', 'Information')
        return
    }

    if ($chkLoeschen.Checked) {
        $antwort = [System.Windows.Forms.MessageBox]::Show(
            ("Quelldateien werden nach bestandener Prüfung gelöscht (" + $dateien.Count + " Datei(en)). Fortfahren?"),
            'mkv2mp4', 'YesNo', 'Warning')
        if ($antwort -ne 'Yes') { return }
    }

    $listeMkv.Items.Clear()
    $listeMp4.Items.Clear()
    $script:logZeilen.Clear()
    $script:abbrechen = $false
    $script:laeuft = $true
    $btnStart.Enabled = $false
    $btnDurchsuchen.Enabled = $false
    $chkLoeschen.Enabled = $false
    $chkUeberschreiben.Enabled = $false
    $chkUnterordner.Enabled = $false
    $btnAbbrechen.Enabled = $true

    $bar.Maximum = $dateien.Count
    $bar.Value = 0
    $lblZaehler.Text = '0 / ' + $dateien.Count
    $lblLinks.Text = 'Eingelesen (MKV): ' + $dateien.Count
    $lblRechts.Text = 'Ausgabe (MP4): 0'

    $logPfad = Join-Path $ordner ('mkv2mp4-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
    Add-LogZeile ('mkv2mp4 GUI - ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
    Add-LogZeile ('Ordner: ' + $ordner)
    Add-LogZeile ('Dateien: ' + $dateien.Count)
    Add-LogZeile ''

    # Links alle Quellen eintragen, Status "wartet"
    $index = 0
    foreach ($f in $dateien) {
        $index++
        $rel = $f.FullName.Substring($ordner.Length).TrimStart('\')
        $it = New-Object System.Windows.Forms.ListViewItem($rel)
        $it.SubItems.Add('wartet') | Out-Null
        $it.ForeColor = [System.Drawing.Color]::Black
        [void]$listeMkv.Items.Add($it)
        $it.Tag = $f.FullName
    }

    $ok = 0; $uebersprungen = 0; $fehler = 0; $mp4Anzahl = 0
    $nr = 0

    foreach ($f in $dateien) {
        $nr++
        $itMkv = $listeMkv.Items[$nr - 1]
        $dst = [System.IO.Path]::ChangeExtension($f.FullName, '.mp4')
        $mp4Name = [System.IO.Path]::GetFileName($dst)

        if ($script:abbrechen) {
            $itMkv.SubItems[1].Text = 'abgebrochen'
            $itMkv.ForeColor = Get-StatusFarbe 'abgebrochen'
            continue
        }

        $lblStatus.Text = ('Verarbeite ' + $nr + ' von ' + $dateien.Count + ': ' + $itMkv.Text)
        $lblZaehler.Text = ($nr - 1).ToString() + ' / ' + $dateien.Count
        $itMkv.SubItems[1].Text = 'läuft...'
        $itMkv.ForeColor = Get-StatusFarbe 'läuft...'
        $listeMkv.EnsureVisible($nr - 1)
        [System.Windows.Forms.Application]::DoEvents()

        # Vorhandene MP4: rechts anzeigen, links als übersprungen markieren
        if ((Test-Path -LiteralPath $dst) -and -not $chkUeberschreiben.Checked) {
            $itMkv.SubItems[1].Text = 'übersprungen'
            $itMkv.ForeColor = Get-StatusFarbe 'übersprungen'
            $itOut = New-Object System.Windows.Forms.ListViewItem($mp4Name)
            $itOut.SubItems.Add((Format-Mkv2Mp4Groesse (Get-Item -LiteralPath $dst).Length) + ' (vorhanden)') | Out-Null
            $itOut.ForeColor = Get-StatusFarbe 'übersprungen'
            [void]$listeMp4.Items.Add($itOut)
            $listeMp4.EnsureVisible($listeMp4.Items.Count - 1)
            $mp4Anzahl++
            $lblRechts.Text = 'Ausgabe (MP4): ' + $mp4Anzahl
            Add-LogZeile ('[' + $nr + '/' + $dateien.Count + '] ' + $itMkv.Text + ' - uebersprungen')
            $uebersprungen++
            $bar.Value = $nr
            [System.Windows.Forms.Application]::DoEvents()
            continue
        }

        $zielVorhanden = Test-Path -LiteralPath $dst
        try {
            $probe = Get-Mkv2Mp4Probe $f.FullName
            $test = Test-Mkv2Mp4Kompatibel $probe
            if (-not $test.Ok) { throw $test.Grund }

            $t0 = Get-Date
            $psi = [System.Diagnostics.ProcessStartInfo]::new()
            $psi.FileName = $script:Mkv2Mp4Ffmpeg
            foreach ($a in @('-nostdin', '-hide_banner', '-loglevel', 'error',
                    '-i', $f.FullName, '-map', '0:v:0', '-map', '0:a', '-c', 'copy',
                    '-map_metadata', '0', '-movflags', '+faststart', '-y', $dst)) {
                $psi.ArgumentList.Add($a) | Out-Null
            }
            $psi.UseShellExecute = $false
            $psi.CreateNoWindow = $true
            $psi.RedirectStandardError = $true
            $psi.RedirectStandardOutput = $true
            $proc = [System.Diagnostics.Process]::Start($psi)
            $errTask = $proc.StandardError.ReadToEndAsync()
            $outTask = $proc.StandardOutput.ReadToEndAsync()
            while (-not $proc.HasExited) {
                [System.Windows.Forms.Application]::DoEvents()
                if ($script:abbrechen) {
                    try { $proc.Kill() } catch { }
                    break
                }
                Start-Sleep -Milliseconds 120
            }
            $proc.WaitForExit()
            $code = $proc.ExitCode
            $sekunden = [Math]::Round(((Get-Date) - $t0).TotalSeconds, 1)

            if ($script:abbrechen) {
                if (-not $zielVorhanden -and (Test-Path -LiteralPath $dst)) {
                    Remove-Item -LiteralPath $dst -Force -ErrorAction SilentlyContinue
                }
                $itMkv.SubItems[1].Text = 'abgebrochen'
                $itMkv.ForeColor = Get-StatusFarbe 'abgebrochen'
                Add-LogZeile ('[' + $nr + '/' + $dateien.Count + '] ' + $itMkv.Text + ' - abgebrochen')
                continue
            }

            if ($code -ne 0 -or -not (Test-Path -LiteralPath $dst)) {
                throw ('ffmpeg endete mit Code ' + $code + ' ' + $errTask.Result)
            }

            $a = Get-Mkv2Mp4VideoCheck $f.FullName
            $b = Get-Mkv2Mp4VideoCheck $dst
            if ($null -eq $a -or $null -eq $b) { throw 'Prüfung nicht möglich' }
            if ($a.Pakete -ne $b.Pakete) { throw ('Videopakete weichen ab: ' + $a.Pakete + ' -> ' + $b.Pakete) }
            if ([Math]::Abs($a.Dauer - $b.Dauer) -gt 0.5) { throw ('Dauer weicht ab: ' + $a.Dauer + ' -> ' + $b.Dauer) }

            $groesse = Format-Mkv2Mp4Groesse (Get-Item -LiteralPath $dst).Length
            $itMkv.SubItems[1].Text = 'OK'
            $itMkv.ForeColor = Get-StatusFarbe 'OK'

            $itOut = New-Object System.Windows.Forms.ListViewItem($mp4Name)
            $itOut.SubItems.Add($groesse) | Out-Null
            $itOut.ForeColor = [System.Drawing.Color]::DarkGreen
            [void]$listeMp4.Items.Add($itOut)
            $listeMp4.EnsureVisible($listeMp4.Items.Count - 1)
            $mp4Anzahl++
            $lblRechts.Text = 'Ausgabe (MP4): ' + $mp4Anzahl
            Add-LogZeile ('[' + $nr + '/' + $dateien.Count + '] ' + $itMkv.Text + ' - OK, ' + $groesse + ', ' + $sekunden + ' s')

            if ($chkLoeschen.Checked) {
                Remove-Item -LiteralPath $f.FullName -Force
                Add-LogZeile '   Quelle geloescht'
            }
            $ok++
        }
        catch {
            if (-not $zielVorhanden -and (Test-Path -LiteralPath $dst)) {
                Remove-Item -LiteralPath $dst -Force -ErrorAction SilentlyContinue
            }
            $itMkv.SubItems[1].Text = 'Fehler'
            $itMkv.ForeColor = Get-StatusFarbe 'Fehler'
            $itMkv.ToolTipText = $_.Exception.Message
            Add-LogZeile ('[' + $nr + '/' + $dateien.Count + '] ' + $itMkv.Text + ' - FEHLER: ' + $_.Exception.Message)
            $fehler++
        }

        $bar.Value = $nr
        $lblZaehler.Text = $nr.ToString() + ' / ' + $dateien.Count
        [System.Windows.Forms.Application]::DoEvents()
    }

    $script:laeuft = $false
    $btnStart.Enabled = $true
    $btnDurchsuchen.Enabled = $true
    $chkLoeschen.Enabled = $true
    $chkUeberschreiben.Enabled = $true
    $chkUnterordner.Enabled = $true
    $btnAbbrechen.Enabled = $false

    $summe = 'Fertig: ' + $ok + ' umgewandelt, ' + $uebersprungen + ' übersprungen, ' + $fehler + ' Fehler.'
    if ($script:abbrechen) { $summe = 'Abgebrochen. ' + $summe }
    $lblStatus.Text = $summe
    Add-LogZeile ''
    Add-LogZeile $summe
    Add-LogZeile ('Protokoll: ' + $logPfad)
    $script:logZeilen | Set-Content -LiteralPath $logPfad -Encoding utf8

    [void][System.Windows.Forms.MessageBox]::Show(
        ($summe + "`n`nProtokoll:`n" + $logPfad), 'mkv2mp4',
        'OK', $(if ($fehler -gt 0) { 'Warning' } else { 'Information' }))
})

$form.Add_Shown({
    $form.Activate()
    if ($Autostart) { $btnStart.PerformClick() }
})

[void]$form.ShowDialog()
