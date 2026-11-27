# mkv2mp4-lib.ps1 - gemeinsame Funktionen fuer mkv2mp4.ps1 und mkv2mp4-gui.ps1.
# Wird per Dot-Sourcing geladen; definiert keine Oberflaeche.

$script:Mkv2Mp4Ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
$script:Mkv2Mp4Ffprobe = (Get-Command ffprobe -ErrorAction SilentlyContinue).Source
$script:Mkv2Mp4VideoOk = @('h264', 'hevc', 'mpeg4', 'av1', 'vp9')
$script:Mkv2Mp4AudioOk = @('aac', 'ac3', 'eac3', 'mp3', 'alac', 'opus', 'flac')

function Test-Mkv2Mp4Werkzeuge {
    if (-not $script:Mkv2Mp4Ffmpeg -or -not $script:Mkv2Mp4Ffprobe) {
        throw 'ffmpeg/ffprobe nicht im PATH gefunden.'
    }
}

function Get-Mkv2Mp4Probe([string]$Datei) {
    $json = & $script:Mkv2Mp4Ffprobe -v error `
        -show_entries 'stream=index,codec_type,codec_name,width,height:format=duration' -of json $Datei
    if ($LASTEXITCODE -ne 0) { throw 'ffprobe konnte die Datei nicht lesen.' }
    $json | ConvertFrom-Json
}

function Get-Mkv2Mp4VideoCheck([string]$Datei) {
    $json = & $script:Mkv2Mp4Ffprobe -v error -select_streams v:0 -count_packets `
        -show_entries 'stream=nb_read_packets,codec_name,width,height' `
        -show_entries 'format=duration' -of json $Datei
    if ($LASTEXITCODE -ne 0) { return $null }
    $p = $json | ConvertFrom-Json
    [pscustomobject]@{
        Pakete = [int]$p.streams[0].nb_read_packets
        Dauer  = [double]$p.format.duration
        Codec  = [string]$p.streams[0].codec_name
        Breite = [int]$p.streams[0].width
        Hoehe  = [int]$p.streams[0].height
    }
}

function Format-Mkv2Mp4Groesse([long]$Bytes) {
    $e = 'B', 'KB', 'MB', 'GB', 'TB'; $i = 0; $v = [double]$Bytes
    while ($v -ge 1024 -and $i -lt 4) { $v /= 1024; $i++ }
    if ($i -eq 0) { return "$Bytes B" }
    return ('{0:N1} {1}' -f $v, $e[$i])
}

# Prueft, ob Video- und Tonspuren ohne Neukodierung in MP4 passen.
function Test-Mkv2Mp4Kompatibel($Probe) {
    $video = @($Probe.streams | Where-Object codec_type -eq 'video')
    $audio = @($Probe.streams | Where-Object codec_type -eq 'audio')
    $subs = @($Probe.streams | Where-Object codec_type -eq 'subtitle')

    if ($video.Count -eq 0) { return @{ Ok = $false; Grund = 'keine Videospur' } }
    if ($script:Mkv2Mp4VideoOk -notcontains $video[0].codec_name) {
        return @{ Ok = $false; Grund = ("Videocodec '" + $video[0].codec_name + "' passt nicht in MP4") }
    }
    $unpassend = @($audio | Where-Object { $script:Mkv2Mp4AudioOk -notcontains $_.codec_name })
    if ($unpassend.Count -gt 0) {
        return @{ Ok = $false; Grund = ("Tonspur-Codec '" + $unpassend[0].codec_name + "' passt nicht in MP4") }
    }
    return @{
        Ok     = $true
        Grund  = ''
        Video  = $video[0]
        Audio  = $audio.Count
        Subs   = $subs.Count
    }
}
