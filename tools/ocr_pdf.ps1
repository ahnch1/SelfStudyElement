param([string]$pdf, [int]$first, [int]$last, [string]$outDir, [int]$width = 2400, [switch]$png)
# PDF 쪽을 그림으로 그리고 (Windows.Data.Pdf) 한국어 OCR (Windows.Media.Ocr) → 쪽마다 줄 단위 텍스트 + 단어 위치(tsv)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
[void][Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime]
[void][Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
[void][Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics, ContentType = WindowsRuntime]
[void][Windows.Storage.Streams.InMemoryRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
[void][Windows.Globalization.Language, Windows.Globalization, ContentType = WindowsRuntime]
$ext = [System.WindowsRuntimeSystemExtensions].GetMethods()
$asTaskOp = $ext | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select -First 1
$asTaskAct = $ext | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' } | Select -First 1
function Await($op, [type]$t) { $task = $asTaskOp.MakeGenericMethod($t).Invoke($null, @($op)); $task.Wait(-1) | Out-Null; $task.Result }
function AwaitAction($op) { $task = $asTaskAct.Invoke($null, @($op)); $task.Wait(-1) | Out-Null }
New-Item -ItemType Directory -Force $outDir | Out-Null
$file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($pdf)) ([Windows.Storage.StorageFile])
$doc = Await ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($file)) ([Windows.Data.Pdf.PdfDocument])
"pages: $($doc.PageCount)"
$engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage((New-Object Windows.Globalization.Language 'ko'))
if ($last -gt $doc.PageCount) { $last = $doc.PageCount }
for ($p = $first; $p -le $last; $p++) {
    $page = $doc.GetPage($p - 1)
    $stream = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
    $opt = New-Object Windows.Data.Pdf.PdfPageRenderOptions
    $opt.DestinationWidth = $width
    AwaitAction ($page.RenderToStreamAsync($stream, $opt))
    if ($png) {
        $bytes = New-Object byte[] $stream.Size
        $stream.Seek(0)
        $reader = New-Object Windows.Storage.Streams.DataReader ($stream.GetInputStreamAt(0))
        [void](Await ($reader.LoadAsync([uint32]$stream.Size)) ([uint32])); $reader.ReadBytes($bytes)
        [IO.File]::WriteAllBytes((Join-Path $outDir ("p{0:D3}.png" -f $p)), $bytes)
    }
    $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $bmp = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
    $result = Await ($engine.RecognizeAsync($bmp)) ([Windows.Media.Ocr.OcrResult])
    $sb = New-Object Text.StringBuilder
    foreach ($line in $result.Lines) {
        foreach ($w in $line.Words) { $r = $w.BoundingRect; [void]$sb.AppendLine(("{0}`t{1}`t{2}`t{3}`t{4}" -f [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height, $w.Text)) }
    }
    [IO.File]::WriteAllText((Join-Path $outDir ("p{0:D3}.tsv" -f $p)), $sb.ToString(), (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText((Join-Path $outDir ("p{0:D3}.txt" -f $p)), (($result.Lines | % { $_.Text }) -join "`n"), (New-Object Text.UTF8Encoding $false))
    $page.Dispose()
    "page $p : $($result.Lines.Count) lines"
}
