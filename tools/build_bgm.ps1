<#
  배경 음악 만들기: doc/BGM 의 원본 mp3 (1시간 · 192~320kbps · 저장소에 넣지 않음)를
  배경 음악에 맞게 작게 (MP3 64kbps 모노 44.1kHz, 1시간 약 29MB) 다시 인코딩해 assets/bgm 에 넣음 (저장소에 넣음).
  Windows 내장 Media Foundation (WinRT MediaTranscoder) 사용 → 따로 설치할 것 없음.
  doc/BGM/Menu.mp3 → assets/bgm/menu.mp3 (메뉴 화면), doc/BGM/Progress.mp3 → assets/bgm/progress.mp3 (학습 중)
  실행: powershell -ExecutionPolicy Bypass -File tools/build_bgm.ps1   (스크립트는 UTF-8 BOM 유지)
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'doc\BGM'
$dst = Join-Path $root 'assets\bgm'
New-Item -ItemType Directory -Force $dst | Out-Null

Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
[void][Windows.Media.Transcoding.MediaTranscoder, Windows.Media.Transcoding, ContentType = WindowsRuntime]
[void][Windows.Media.MediaProperties.MediaEncodingProfile, Windows.Media.MediaProperties, ContentType = WindowsRuntime]

$ext = [System.WindowsRuntimeSystemExtensions].GetMethods()
$asTaskOp = $ext | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
$asTaskProgress = $ext | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' } | Select-Object -First 1
function Await($op, [type]$result) { $t = $asTaskOp.MakeGenericMethod($result).Invoke($null, @($op)); $t.Wait(-1) | Out-Null; $t.Result }
function AwaitProgress($op) { $t = $asTaskProgress.MakeGenericMethod([double]).Invoke($null, @($op)); $t.Wait(-1) | Out-Null }

$profile = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp3([Windows.Media.MediaProperties.AudioEncodingQuality]::Low)
$profile.Audio.Bitrate = 64000
$profile.Audio.ChannelCount = 1
$profile.Audio.SampleRate = 44100

$transcoder = New-Object Windows.Media.Transcoding.MediaTranscoder
$folder = Await ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($dst)) ([Windows.Storage.StorageFolder])
foreach ($pair in @(@('Menu.mp3', 'menu.mp3'), @('Progress.mp3', 'progress.mp3'))) {
    $in = Join-Path $src $pair[0]
    if (-not (Test-Path $in)) { Write-Warning "없음: $in"; continue }
    $inFile = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($in)) ([Windows.Storage.StorageFile])
    $outFile = Await ($folder.CreateFileAsync($pair[1], [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
    $prepared = Await ($transcoder.PrepareFileTranscodeAsync($inFile, $outFile, $profile)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
    if (-not $prepared.CanTranscode) { throw "인코딩할 수 없어요: $($pair[0]) ($($prepared.FailureReason))" }
    AwaitProgress ($prepared.TranscodeAsync())
    $mb = [math]::Round((Get-Item (Join-Path $dst $pair[1])).Length / 1MB, 1)
    Write-Host "$($pair[1]) ($mb MB)"
}
