<#
  UI 리소스 만들기: doc/UI 의 원본(2048px 투명 PNG, *.png.png, 저장소에 넣지 않음)을 줄여
  공용 리소스 폴더 assets/ui 에 넣음 (저장소에 넣음). 테마 색 doc/UI/theme_animal_tutor_v2.json 도 assets/ui/theme.json 으로 복사.
  assets/ui 를 쓰는 곳: Windows (SelfStudy.Gui 임베디드 리소스), Android (SelfStudy.Android Resources)

  사용: powershell -ExecutionPolicy Bypass -File tools/build_assets.ps1
  크기: 마스코트 512px, 아이콘 128px (화면에서 마스코트 110~200dp · 아이콘 24~40dp, 안드로이드 xxhdpi 대비 여유)
#>
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'doc\UI'
$dst = Join-Path $root 'assets\ui'
New-Item -ItemType Directory -Force $dst | Out-Null

function Resize([string]$from, [string]$to, [int]$size) {
    $img = [Drawing.Image]::FromFile($from)
    try {
        $bmp = New-Object Drawing.Bitmap $size, $size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.DrawImage($img, 0, 0, $size, $size)
        $g.Dispose()
        $bmp.Save($to, [Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
    }
    finally { $img.Dispose() }
}

foreach ($f in Get-ChildItem $src -Filter '*.png.png') {
    $name = $f.Name -replace '\.png\.png$', '.png'
    $size = if ($name -like 'mascot_*') { 512 } else { 128 }
    Resize $f.FullName (Join-Path $dst $name) $size
    "$name ($size px)"
}
Copy-Item (Join-Path $src 'theme_animal_tutor_v2.json') (Join-Path $dst 'theme.json') -Force
'theme.json'
