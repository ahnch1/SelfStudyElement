<#
  한자 사전(reference/hanja.json) 만들기: doc/Data 의 배정한자 엑셀(xls)에서 '배정한자' 탭을 읽음.

  준비: Microsoft Excel 설치 (COM 으로 xls 를 읽음)
  사용: powershell -ExecutionPolicy Bypass -File tools/build_hanja.ps1 [xls 경로]

  엑셀 열: 대표음 | 급수 | 한자 | 대표훈음 | 부수 | 획수(부수 밖) | 총획 | 음표
  급수 두 자리: 앞자리 = 급수 번호 (0 = 특급), 뒷자리 = 분별 번호 (2 = Ⅱ)
      예: 30 = 3급, 32 = 3급Ⅱ, 12 = 2급 신습 중 인명 · 지명용 350자
  음표: ':' = 긴소리, '(:)' = 길게도 짧게도 소리 남, '' = 짧은 소리
  순서: 엑셀 그대로 (대표음 가나다 순, 같은 음은 쉬운 급수부터)
#>
param([string]$Xls = (Join-Path $PSScriptRoot '..\doc\Data\배정한자 전체 대표훈음 부수 음표 명기본(xls).xls'))

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'reference\hanja.json'
$Xls = (Resolve-Path $Xls).Path

function Esc([string]$s) { $s.Trim().Replace('\', '\\').Replace('"', '\"') }

$excel = New-Object -ComObject Excel.Application
$excel.DisplayAlerts = $false
try {
    $wb = $excel.Workbooks.Open($Xls, 0, $true)
    $v = $wb.Worksheets.Item('배정한자').UsedRange.Value2
    $wb.Close($false)
}
finally { $excel.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($excel) }

$header = (1..8 | ForEach-Object { $v[1, $_] }) -join '|'
if ($header -ne '대표음|급수|한자|대표훈음|부수|획수|총획|음표') { throw "열 이름이 달라요: $header" }

$lines = New-Object System.Collections.Generic.List[string]
for ($r = 2; $r -le $v.GetLength(0); $r++) {
    $char = "$($v[$r, 3])".Trim()
    if ($char -eq '') { continue }
    $level = ([int]"$($v[$r, 2])").ToString('00')   # 숫자로 읽혀도 두 자리로
    $lines.Add(('  {{"char": "{0}", "sound": "{1}", "level": "{2}", "reading": "{3}", "radical": "{4}", "strokes": {5}, "totalStrokes": {6}, "long": "{7}"}}' -f
        (Esc $char), (Esc "$($v[$r, 1])"), $level, (Esc "$($v[$r, 4])"), (Esc "$($v[$r, 5])"),
        [int]"$($v[$r, 6])", [int]"$($v[$r, 7])", (Esc "$($v[$r, 8])")))
}

$json = "[`n" + ($lines -join ",`n") + "`n]`n"
[IO.File]::WriteAllText($out, $json, (New-Object Text.UTF8Encoding $false))
"한자 $($lines.Count)자 → $out"
