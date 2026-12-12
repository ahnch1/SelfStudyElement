# SelfStudy

초등 1~2학년 자습 프로그램. C#, .NET 8, WinForms. 기획: doc/self-study-program.md

## 구조

- SelfStudy.Core (net8.0): UI 무관 로직
  - Vocab/: WordEntry(낱말 · 한자 · 훈음 reading · 발음 pronunciation · 뜻 · 예문 · 학년 · 교재 source. 뜻이 없는 낱말도 있음 → 뜻·한자 있는 것만 퀴즈), WordBook(words.json 읽기), WordDeck(순서대로/무작위, 끝에서 처음으로), WordQuiz(뜻→낱말, 한자→낱말, 보기 4개)
  - Arithmetic/: MathOptions(연산 · 자릿수 · 표시 방식 · 받아올림 · 문제 수), ProblemGenerator(기획서 4.2 규칙), MathProblem, MathSession(채점 · 힌트 · 넘어가기 기록)
  - Hint/: HintBuilder(구슬 힌트 단계 = 설명 문구 + 구슬 배치), SceneBuilder, BeadScene(BeadItem: Id · 종류 · 색 역할 · 구역 · 자리 · 상태 · 번호 · MergeTo · From)
  - Records/: StudyRecord(외운 낱말, 수학 · 퀴즈 기록, 마지막 수학 설정), RecordStore(JSON, 임시 파일 후 바꿔치기)
  - Text/Korean: 은/는, 우리말 수 세기 / Feedback: 칭찬 · 다시 해 보기 문구
- SelfStudy.Gui (net8.0-windows): 화면
  - Common/: StudyPage(화면 하나, INavigator로 전환), AppServices(단어장 · 기록), Ui(큰 버튼 · 라벨 · 배치)
  - Home/HomePage, Vocab/(VocabPage · WordCardView · VocabQuizPage), Arithmetic/(MathSetupPage · MathPlayPage · ProblemView: 가로식 · 세로식 · NumberPad · MathResultPage)
  - Hint/: HintForm(단계 넘기기 · 자동 재생 · 다시 보기), BeadCanvas(애니메이션), BeadLayout(구역 배치, 단위 = 구슬 지름), BeadPainter
  - AppBranding(창 제목 "화면 - SelfStudy v버전" · 아이콘), Theme(색 · 글꼴, 한자 글꼴은 Noto Serif KR → 바탕)
- SelfStudy.Windows (WinExe, selfstudy.exe): Program, Shell/MainForm(메뉴 · 화면 전환), AboutForm(도움말 › 정보, F1), AppIcon(app.ico = doc/Data/smiling_study_book_01.ico, 리소스), AppPaths
  - exe 옆 setting\words.json (솔루션 루트 setting 복사, 단어장), records\study.json (학습 기록), logs\error.log
- tests/SelfStudy.Core.Tests: xUnit

## 단어장 (setting/words.json)

- tools/build_words.py 로 doc/Data 교재 PDF에서 학습 단어만 뽑아 만듦 (python tools/build_words.py <pdftotext 경로>, 직접 고치지 말고 스크립트를 고친 뒤 다시 생성)
  - 교과 속 어휘: 책 끝 색인 (과학 3~4학년은 단원 머리말), 꼼알어휘: 학습 어휘 35개 + 뜻 · 예문, 알맹이: 읽기 규칙 낱말 중 기본형 + 발음, 동시 자음편: 연습 낱말
  - 제외: 어휘싹 1~6학년(스캔본, 글자 추출 불가 → OCR 필요), 동시 받침편(연습 낱말이 밑줄로만 표시)
  - 띄어쓰기 무시 중복 제거(낮은 학년 우선), 학년 범위 교재는 낮은 학년
  - tools/word_details.json: 손으로 쓴 한자 · 훈음 · 뜻 · 예문 (같은 낱말이 교재에 있으면 채워 넣음)
- pdftotext 는 -enc UTF-8 필수 (기본 인코딩이면 한글이 빠짐)

## 규칙

- *.Core 는 net8.0 (Windows 전용 API·System.Drawing 금지) → 다른 플랫폼에서 그대로 재사용
- *.Gui 는 net8.0-windows. UI 프레임워크가 바뀌어도 Gui 층만 교체
- 힌트 단계는 Core(HintBuilder)에서 데이터로 만들고, Gui는 같은 Id 구슬을 움직여 애니메이션만 함. 마지막 단계의 남은 구슬 = 정답 (테스트가 모든 문제를 검사)
- 피드백 문구는 긍정적인 말투, 한 화면에 한 문제
- 버전 · 패키지 버전은 Directory.Build.props 한 곳에서 관리
- 파일당 300줄 이하, UI와 로직 분리
- doc/Data 의 PDF는 저장소에 넣지 않음 (.gitignore)

## 빌드/검증

- dotnet build SelfStudy.sln (구성: Debug · Release · Build, 예: dotnet build -c Build → bin\Build\)
- dotnet test tests/SelfStudy.Core.Tests
- VS2022: SelfStudy.sln 열고 시작 프로젝트 SelfStudy.Windows
- VSCode: F5 (SelfStudy (Debug) / SelfStudy (Build)), 빌드 Ctrl+Shift+B

## 진행 상황 (기획서 7장)

- 1~5단계 완료: 단어 카드(한자 유무), 한 자리 · 두 자리 덧셈 · 뺄셈, 가로식 · 세로식(받아올림 메모 칸), 구슬 힌트(받아올림 · 받아내림 포함)
- 6단계 일부: 학습 기록, 효과음(시스템 소리), 단어 퀴즈, 틀린 문제 다시 풀기 / 남음: TTS

## 주의

- 사용자 대화는 한국어
