<#
  UI 리소스 만들기: doc/UI 의 원본(2048px 투명 PNG, *.png.png, 저장소에 넣지 않음)을 줄여
  공용 리소스 폴더 assets/ui 에 넣음 (저장소에 넣음). 테마 색 doc/UI/theme_animal_tutor_v2.json 도 assets/ui/theme.json 으로 복사.
  assets/ui 를 쓰는 곳: Windows (SelfStudy.Gui 임베디드 리소스), Android (SelfStudy.Android Resources)

  사용: powershell -ExecutionPolicy Bypass -File tools/build_assets.ps1
  크기: 마스코트 512px, 아이콘 128px (화면에서 마스코트 110~200dp · 아이콘 24~40dp, 안드로이드 xxhdpi 대비 여유)
  사전 카드 그림: doc/UI/mascot_dict.png (투명 바탕, 없으면 예전 mascot_dic.png) → assets/ui/mascot_dic.png
  안드로이드 앱 아이콘: doc/UI/Appicon.png (둥근 네모 그림, 바깥은 투명) →
    src/SelfStudy.Android/Resources/mipmap-*/appicon.png (예전 방식 48dp),
    appicon_foreground.png (적응형 108dp: 그림 둘레 투명 여백을 잘라 76% 크기로 가운데 → 동그란 아이콘에서도 별 · 글자가 보임) · appicon_background.png (그림 가장자리 색)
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
$dic = @('mascot_dict.png', 'mascot_dic.png') | ForEach-Object { Join-Path $src $_ } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($dic) { Resize $dic (Join-Path $dst 'mascot_dic.png') 512; 'mascot_dic.png (512 px)' }

# 안드로이드 앱 아이콘
$appIcon = Join-Path $src 'Appicon.png'
if (Test-Path $appIcon) {
    $res = Join-Path $root 'src\SelfStudy.Android\Resources'
    $img = [Drawing.Bitmap]::FromFile($appIcon)
    try {
        # 투명하지 않은 부분 (둥근 네모)의 테두리 상자
        $w = $img.Width; $h = $img.Height; $minX = $w; $minY = $h; $maxX = 0; $maxY = 0
        for ($y = 0; $y -lt $h; $y += 4) { for ($x = 0; $x -lt $w; $x += 4) {
            if ($img.GetPixel($x, $y).A -gt 200) { if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }; if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y } } } }
        $box = New-Object Drawing.Rectangle $minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1)
        $edge = $img.GetPixel([int]($minX + $box.Width * 0.5), [int]($minY + $box.Height * 0.04))
        foreach ($d in @(@('mdpi', 1.0), @('hdpi', 1.5), @('xhdpi', 2.0), @('xxhdpi', 3.0), @('xxxhdpi', 4.0))) {
            $dir = Join-Path $res ("mipmap-" + $d[0]); $k = [double]$d[1]
            $legacy = [int](48 * $k); $full = [int](108 * $k)
            foreach ($job in @(@('appicon.png', $legacy, 'legacy'), @('appicon_foreground.png', $full, 'fore'), @('appicon_background.png', $full, 'back'))) {
                $size = [int]$job[1]
                $bmp = New-Object Drawing.Bitmap $size, $size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
                $g = [Drawing.Graphics]::FromImage($bmp)
                $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                switch ($job[2]) {
                    'legacy' { $g.DrawImage($img, 0, 0, $size, $size) }
                    'fore' { $s2 = $size * 0.76; $o = ($size - $s2) / 2; $g.DrawImage($img, (New-Object Drawing.RectangleF $o, $o, $s2, $s2), $box, [Drawing.GraphicsUnit]::Pixel) }
                    'back' { $g.Clear([Drawing.Color]::FromArgb(255, $edge.R, $edge.G, $edge.B)) }
                }
                $g.Dispose(); $bmp.Save((Join-Path $dir $job[0]), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
            }
        }
        "app icon (mipmap, background $($edge.R),$($edge.G),$($edge.B))"
    }
    finally { $img.Dispose() }
}

Copy-Item (Join-Path $src 'theme_animal_tutor_v2.json') (Join-Path $dst 'theme.json') -Force
'theme.json'
