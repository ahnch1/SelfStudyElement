# SelfStudy 자습 프로그램: 작업 정리 (v0.9)

초등 1~2학년이 혼자 공부하는 프로그램입니다. Windows(WinForms)와 안드로이드 태블릿에서 같은 기능이 돌아갑니다.

- 저장소: `ahnch1/SelfStudyElement`, 브랜치 `feature/self-study-app` (main 에는 아직 합치지 않음)
- 기획서: `doc/self-study-program.md`. 프로젝트 규칙과 구조는 `CLAUDE.md` 에 있으니 새 작업 전에 먼저 읽기
- 대화와 문서는 한국어

---

## 1. 기술 구성

| 프로젝트 | 대상 | 역할 |
|---|---|---|
| `src/SelfStudy.Core` | net8.0 | UI 와 무관한 로직 (단어 · 수학 · 힌트 · 한자 · 기록). Windows 전용 API · System.Drawing 금지 |
| `src/SelfStudy.Gui` | net8.0-windows | WinForms 화면 |
| `src/SelfStudy.Windows` | WinExe | `selfstudy.exe` (메뉴 · 화면 전환) |
| `src/SelfStudy.Android` | net10.0-android | 안드로이드 화면 (Core 를 그대로 씀, 이름공간 `SelfStudy.Droid`, 별도 솔루션 `SelfStudy.Android.sln`) |
| `tests/SelfStudy.Core.Tests` | xUnit | 테스트 86개 |

- 규칙: 파일당 300줄 이하, UI 와 로직 분리, 피드백 문구는 긍정적으로, 한 화면에 한 문제
- 버전은 `Directory.Build.props` 한 곳에서 관리합니다. 지금 `Version` 0.9, `AndroidVersionCode` 9이고, 버전을 올릴 때 둘을 함께 올립니다.

## 2. 빌드 · 실행

- Windows: `dotnet build SelfStudy.sln -c Build` (결과: `bin\Build\`)
- 테스트: `dotnet test tests/SelfStudy.Core.Tests`
- 안드로이드 개발용 빌드: `dotnet build src/SelfStudy.Android`. 기기에 바로 설치·실행하려면 `-t:Run`
- 태블릿 설치용 APK: `dotnet publish src/SelfStudy.Android -c Release`
  - 결과: `src\SelfStudy.Android\bin\Release\net10.0-android\publish\com.selfstudy.app-Signed.apk`
  - Debug APK 는 파일만 옮겨 설치하면 앱이 꺼질 수 있으니 쓰지 않습니다.
  - 지금은 디버그 키로 서명되어 있어 Play 스토어에는 올릴 수 없습니다.
- 안드로이드에 필요한 것: `dotnet workload android`, JDK 17 (Microsoft OpenJDK), Android SDK platform 36
- 에뮬레이터: 이 PC는 하드웨어 가속이 없어 사실상 쓸 수 없었습니다. 실제 태블릿에 설치해 확인합니다.

## 3. 기능 (Windows · 안드로이드 같음)

**시작 화면**
- 과목 카드: 국어 단어장 · 수학 연습 · 한자 공부 · 사전
- 오른쪽 위 달력: 초록 = 완료, 주황 = 진행중. 날짜를 누르면 그날의 학습이 열립니다.

**국어 단어장**
- 단어 카드: 낱말, 품사, 번호를 붙인 뜻풀이, 학년
- 외웠어요 / 모르겠어요 표시
- 뜻 → 낱말 퀴즈. 낱말이 뜻풀이에 그대로 들어 있으면 그 뜻은 건너뛰고, 설명 문장은 빼고 첫 문장만 보여 줍니다.
- 초성 퀴즈: 한글 2~5글자 낱말. 오답 보기는 글자 수가 같고 초성이 다른 낱말로, 첫 초성이 같은 낱말을 먼저 넣습니다.

**수학 연습**
- 덧셈 · 뺄셈, 자릿수, 가로식 · 세로식(받아올림 메모 칸), 숫자 키패드
- 구슬 힌트 애니메이션: 힌트 단계는 Core 의 HintBuilder 가 데이터로 만들고, 마지막 단계에 남은 구슬이 정답입니다(테스트가 모든 문제를 검사).
- ◀ 이전 · 다음 ▶ 으로 문제 이동, 오른쪽 진행 표시로 지금 위치 확인
- 설정은 설정 › 수학 연습 설정 창에서 합니다(같은 크기 버튼 표).

**오늘의 학습** (지금은 수학만)
- 한 세트 = 같은 설정의 학습 하나
- 판마다 결과를 기록하고, 한 번에 못 맞힌 문제만 모두 맞힐 때까지 반복합니다. 점수는 첫 판 기준입니다.
- 달력에서 세트를 골라 이어 하기가 됩니다.
- 같은 세트를 다시 하면 "덮어쓰기 / 새 기록으로"를 묻습니다.

**오답 노트**
- 한 학습에서 같은 문제를 2판 이상 한 번에 못 맞히면 저장됩니다.
- 오답 노트 풀기에서 한 번에 맞히면 '익혔어요'로 바뀝니다.

**한자 공부**
- 급수 단위 칸 목록과 카드: 부수, 획수, 총 획수, 음표, 훈음
- 마지막으로 본 급수를 기억합니다.

**사전 모드** (탭으로 오감)
- 한자 사전: 대표음 순, 검색, 급수 범위 고르기
- 구구단: 2~9단과 곱셈표
- 국어 사전: 가나다 순, 낱말 · 뜻풀이 검색

**공통**
- 테마 '동물 친구들 튜터': 둥근 입체 버튼, 마스코트, 바탕 무늬
- 배경 음악: 메뉴 화면 = menu, 학습 화면 = progress. 설정에서 켜고 끕니다.

## 4. 데이터와 만드는 도구

데이터 파일은 직접 고치지 않습니다. 고칠 것을 스크립트나 fixes 파일에 적고 다시 만듭니다.

| 파일 | 내용 | 만드는 방법 |
|---|---|---|
| `reference/kice_dict.json` | 국어 단어장 = KICE 읽기 검사지 부록 '초등학교 기초 어휘' 1,080개 (1학년 416 · 2학년 329 · 3학년 239 · 4학년 88 · 5학년 8, **6학년은 PDF에 없음**). 항목: `word · pos · grade · no · senses` | `python tools/build_kice.py` |
| `reference/hanja.json` | 한자 사전 5,978자 (배정한자 엑셀) | `powershell -ExecutionPolicy Bypass -File tools/build_hanja.ps1` (Excel 필요) |
| `assets/ui/*` | 테마 그림 · theme.json · 안드로이드 아이콘 | `tools/build_assets.ps1` (원본: doc/UI) |
| `assets/bgm/*.mp3` | 배경 음악 (64kbps 모노, 각 약 27MB) | `tools/build_bgm.ps1` (원본: doc/BGM) |

**KICE 사전을 만드는 방법** (PDF 가 글자 없는 스캔본이라 Windows 내장 OCR 을 씁니다. 따로 설치할 것은 없습니다.)

1. `tools/ocr_pdf.ps1`: PDF 쪽을 그림으로 그리고 한국어 OCR 을 합니다. PDF 경로는 절대 경로로 줘야 합니다.
2. 표의 줄은 어휘 칸 아래 파란 선으로 찾습니다.
3. 어휘 칸은 여러 크기로 다시 읽어 다수결로 고릅니다. 1,080개를 모두 그림과 대조했고, 고친 것은 `tools/kice_fixes.json` 에 있습니다.
4. 뜻풀이는 `tools/kice_lines.py` 가 처리합니다.
   - 줄마다 잘라 읽습니다. 짧은 줄은 OCR 이 자주 틀려서, 잘 읽히는 줄(195쪽 '쪽지'의 둘째 뜻)을 앞에 붙여 읽은 뒤 떼어 냅니다.
   - 여러 그림으로 읽어 다수결로 고릅니다.
   - 파란 번호 표시는 테두리까지 지우고 읽고, 줄 맨 앞이 파랗면 새 뜻으로 나눕니다.
   - 그림을 보고 고친 줄은 `kice_fixes.json` 의 `"lines"` 에 있습니다.
5. 중간 결과는 `doc/Data/kice_ocr` 에 저장되고 저장소에는 넣지 않습니다. 이 폴더를 지우면 OCR 을 다시 합니다(약 15분).
6. 확인할 목록은 `doc/Data/kice_ocr/review.txt` 에 나옵니다.

**저장소에 넣지 않는 것**: doc/Data 의 PDF · xls, doc/UI 원본 그림, doc/BGM 원본, `dist/` (APK)

## 5. 실행 파일 옆 폴더

- `reference\kice_dict.json`, `reference\hanja.json`: 참고 자료 (사전, 읽기 전용)
- `log\study.json`: 학습 진행 · 오답 노트 기록 (예전 `records\study.json` 은 처음 실행할 때 log 로 복사). 임시 파일에 쓴 뒤 바꿔치기해서 저장합니다.
- `log\error.log`
- `bgm\`
- 안드로이드는 참고 자료를 Assets/reference 에서 읽고, 기록은 `FilesDir/log/study.json` 에 저장합니다.

## 6. 커밋 기록

| 커밋 | 내용 |
|---|---|
| 33d57b8 | KICE 기초 어휘로 단어장 교체 (OCR), v0.9 |
| 2584805 | 급수별 한자 공부, 사전 모드 (한자 · 구구단 · 국어), 초성 퀴즈, 안드로이드 앱 아이콘 |
| 4d3bd8f | Windows 전 화면을 안드로이드로 이식 |
| 64b613a | 달력 세트 고르기 · 덮어쓰기, 배경 음악, 안드로이드 빌드 안내 |
| f5b5a22 | 안드로이드 프로젝트 기본 구성 |
| 609e845 | 동물 친구들 테마, 이전 · 다음 문제 이동 |
| 6c67c07 | 한자 사전, 오늘의 학습 · 오답 노트, 학습 달력, v0.5 |
| 91b8b24 | 앱 기본 기능, 교재에서 단어 목록 만들기 (이후 폐기) |

## 7. 알려진 점 · 남은 일

**데이터**
- KICE 부록에는 6학년이 없습니다.
- 책에 품사가 낱말과 안 맞게 인쇄된 곳이 10개쯤 있습니다(정확하다 「명사」 등). 책 그대로 두었습니다.
- 길게 설명하는 뜻풀이 몇 개에는 줄바꿈 자리 빈칸이 남아 있습니다(예: "산화되 지").
- KICE 에는 한자가 없어서 국어 "한자 → 낱말" 퀴즈는 나오지 않습니다.
- 부수 글자가 배정한자에 없는 경우(宀 · 隹 등)에는 부수 훈음이 표시되지 않습니다.

**남은 일**
- 오늘의 학습에 국어 단어장 · 한자를 더하기 (지금은 수학만)
- TTS (기획서 6단계)
- 안드로이드 화면을 실제 기기에서 확인하기, v0.9 APK 만들기
- 출시용 서명 키, main 브랜치에 합치기
