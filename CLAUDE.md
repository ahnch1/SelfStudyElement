# SelfStudy

초등 1~2학년 자습 프로그램. C#, .NET 8, WinForms. 기획: doc/self-study-program.md

## 구조

- SelfStudy.Core (net8.0): UI 무관 로직
  - Vocab/: WordDictionary(국어 사전: 가나다 순, 여러 학년에 있는 낱말은 하나만, 찾기 = 낱말 같음 → 시작 → 포함 → 한자 → 뜻풀이), WordEntry(낱말 · 품사 Pos · 뜻풀이 Senses · 학년 · 번호 No, Meaning = 첫 뜻, QuizMeaning = 낱말이 들어 있지 않은 첫 뜻 → 그런 뜻이나 한자가 있어야 퀴즈. 한자 · 훈음 · 발음 · 예문 · 교재는 파일에 있을 때만, HunHanja = 뜻이 같은 한자 (Char · Reading → Hun · Sound)), WordBook(kice_dict.json 읽기), WordDeck(순서대로/무작위, 끝에서 처음으로, JumpRandom = 단어장 처음 열 때 무작위 낱말), WordQuiz(방식 WordQuizMode: 낱말→뜻 · 뜻→낱말 · 섞어서(+한자→낱말), AnswerText = 낱말→뜻 은 뜻, 초성→낱말(CreateInitials: 한글 2~5글자, 오답 = 글자 수 같고 초성 다름 · 첫 초성 같은 것 먼저), 보기 4개)
  - Arithmetic/: TimesTable(구구단 줄 · 같은 수 더하기), MathOptions(연산 · 자릿수 · 표시 방식 · 받아올림 · 문제 수), ProblemGenerator(기획서 4.2 규칙), MathProblem, MathSession(채점 · 힌트 · 넘어가기 기록, Go 이전/다음, MoveNext = 안 끝난 다음 문제, IsFinished = 모두 맞힘/넘어감)
  - Hint/: HintBuilder(구슬 힌트 단계 = 설명 문구 + 구슬 배치), SceneBuilder, BeadScene(BeadItem: Id · 종류 · 색 역할 · 구역 · 자리 · 상태 · 번호 · MergeTo · From)
  - Hanja/: HanjaEntry(한자 · 대표음 sound · 급수 level · 대표훈음 reading · 부수 · 부수 밖 획수 · 총획 · 음표 long), HanjaLevel(급수 두 자리: 앞 = 급수, 뒤 2 = Ⅱ, 0x = 특급, 12 = 2급 인명·지명용, 코드 클수록 쉬움), HanjaQuiz(한 급수에서 10문제, 방식 HanjaQuizMode: 한자→대표음 또는 뜻(HanjaToSoundOrMeaning) · 뜻·음→한자(ReadingToHanja) · 섞어서(한자→훈음 · 훈음→한자 · 한자→소리), MeaningText = 훈음에서 소리를 뺀 뜻, 보기 4개 서로 다름, 오답은 같은 급수 먼저 → 사전 전체, ReadingText = 첫 훈음에서 음표 · [ ] 뺌), HanjaStage(한자 공부 단계: 급수 단계 다음에 천자문 단계 하나 (1000자 차례대로, 배정한자 밖 글자는 독음만), Code = 급수 코드 / 천자문 1001), HanjaDictionary(대표음 → 쉬운 급수 순, FindAny = 호환 한자도 NFKC 로 맞춰 찾기 (사전의 金 · 不 등은 호환 한자), OfExam = 그 급수에서 새로 배우는 한자만 (2급은 12 포함), 검색: 한자 → 음 → 초성 → 훈 같음 → 훈 시작 → 훈음 포함)
  - Classics/: PhraseBook(천자문 · 명심보감 · 사자성어 JSON 읽기, 찾기 = 독음 시작 → 한자 → 독음 포함 → 초성 → 뜻 · 글자 풀이 · 묶음), PhraseEntry(묶음 · 한자 · 독음 · 뜻 · note, 한자와 독음은 띄어쓰기 자리가 같음 → Letters 글자마다 소리), PhraseLayout(카드 글자 칸 줄 나누기), IdiomQuiz(사자성어 퀴즈: 한자·한글→뜻 · 한자→뜻 · 뜻→사자성어(보기 = 한글\n한자) · 섞어서, 오답은 같은 주제 먼저)
  - Records/: StudyRecord(외운 낱말, 수학 · 퀴즈 기록, 마지막 수학 설정, 오늘의 학습 Tasks, 오답 노트 WrongNotes, RecordRound, 별 Stars = 날짜별 장부(지우지 않음): 수학 · 퀴즈 문제를 한 번에 맞히면 하나씩 (AddStars, 퀴즈는 맞힐 때마다 · 그만두어도 남음), TotalStars = 시작 화면 왼쪽 위, 예전 파일은 남은 기록에서 만듦), RecordStore(JSON, 임시 파일 후 바꿔치기)
    - StudyTask: 오늘의 학습 하나 = 세트 (수학 · 오답 노트 풀기). 같은 세트 = 같은 종류 · 같은 설정 (IsSameSet), 설정을 바꾸면 따로 기록, 덮어쓰기(OverwriteTask) = 같은 기록을 새 문제로 처음부터 (MathLogs · 오답 노트는 남김). Pending = 다음 판 문제, 판마다 Rounds 에 기록, 한 번에 맞히지 못한 문제를 모두 맞힐 때까지 반복 → 완료. 점수 = 첫 판 한 번에 맞힌 비율
    - WrongNote: 한 학습에서 같은 문제를 2판(RepeatThreshold) 이상 한 번에 못 맞히면 오답 노트에. 오답 노트 풀기에서 한 번에 맞히면 익힘(Mastered), 다시 계속 틀리면 연습 중
  - Text/Korean: 은/는, 우리말 수 세기, 초성(Initials) / Feedback: 칭찬 · 다시 해 보기 문구
- SelfStudy.Gui (net8.0-windows): 화면
  - Common/: StudyPage(화면 하나, INavigator로 전환), AppServices(단어장 · 기록), Ui(큰 버튼 · 라벨 · 배치)
  - Home/HomePage, Vocab/(VocabPage · WordCardView 낱말 = 위 고정 자리 · 한 줄 맞춤, 오른쪽 HunHanjaPanel = 뜻이 같은 한자 ◀ ▶ 한 글자씩 · VocabQuizPage), Hanja/(HanjaLevelPage 한자 공부 = 단계(급수 · 천자문 1000자) 칸 목록(HanjaGridView) + 카드 · 마지막 단계 기억(StudyRecord.LastHanjaLevel), HanjaQuizPage 그 단계 퀴즈 (퀴즈 풀기 버튼 → ChoiceForm 으로 방식 고르기), IdiomQuizPage 사자성어 퀴즈 (사자성어 퀴즈 버튼 → 방식 고르기), HanjaPage 사전 모드: 검색창 · 급수 까지 고르기 · 왼쪽 HanjaListView 가상 목록 · 오른쪽 HanjaCardView), Arithmetic/(MathSetupPage 지금 세트(설정 + 그 기록) 시작 · 이어 하기 · 달력에서 세트 고르기(MathSetForm), MathStarter 같은 세트면 덮어쓰기 / 새 기록으로 물음(Common/ChoiceForm), MathSettingsForm · MathOptionsGrid 같은 크기 버튼 표, MathPlayPage(StudyTask 필수, ◀ 이전 · 다음 ▶ 으로 문제 이동(맞힌 문제는 답 표시), ProgressDots 오른쪽 진행 표시 = 지금 위치 · 누르면 이동, 모두 맞히거나 넘어가면 RecordRound) · ProblemView: 가로식 · 세로식 · NumberPad · MathResultPage), Today/(TodayPage 날짜별 오늘의 학습 · WrongNotePage 오답 노트 · StudyCalendarView 시작 화면 오른쪽 위 달력: 초록 완료 · 주황 진행중, 날짜 누르면 그날 학습)
  - Hint/: HintForm(단계 넘기기 · 자동 재생 · 다시 보기), BeadCanvas(애니메이션), BeadLayout(구역 배치, 단위 = 구슬 지름), BeadPainter
  - AppBranding(창 제목 "화면 - SelfStudy v버전" · 아이콘), Theme(색 · 글꼴 · ButtonStyle · SubjectStyle, 한자 글꼴은 Noto Serif KR → 바탕), ThemeSpec(theme.json 읽기) · Assets(임베디드 그림)
  - Common/RoundButton(둥근 입체 버튼, Ui.Button 이 모두 이걸 만듦, 바탕색 → Theme.StyleFor: 회색 = 베이지 돌아가기), ThemeControls(PaintedControl 투명 바탕 · ImageBox · PillLabel 알약 배지 · SpeechBubble 말풍선 · FooterBanner 아래 띠), StudyPage.Decorated(바탕 발자국 · 별 무늬)
  - Dictionary/: 사전 모드 (시작 화면 사전 카드). DictionaryTabs(맨 위 탭: 한자 사전 · 구구단 · 국어 사전 · 천자문 · 명심보감 · 사자성어, 마지막 사전 기억), TimesTablePage · TimesTableView(2~9단 · 곱셈표), KoreanDictPage(단어장 검색 + WordCardView), PhraseDictPage(천자문 · 명심보감 · 사자성어 한 화면: 묶음 고르기 · 검색 · 목록 · PhraseCardView 글자 칸(한자 + 훈음) · 독음 · 뜻 · 글자 풀이, AppServices.Phrases 로 처음 쓸 때 읽음)
  - Home/SubjectCard: 마스코트 과목 카드 (국어 단어장 · 수학 연습 · 한자 공부 · 사전)
- SelfStudy.Windows (WinExe, selfstudy.exe): Program, Shell/MainForm(메뉴: 파일 · 오늘의 학습(Ctrl+T, 최상위) · 설정(수학 연습 설정 · 오답 노트) · 도움말, 화면 전환, 설정 바뀌면 StudyPage.OnSettingsChanged), AboutForm(도움말 › 정보, F1), AppIcon(app.ico = doc/Data/smiling_study_book_01.ico, 리소스), AppPaths
  - exe 옆 폴더 구성 (AppPaths): reference\ = 참고 자료 (솔루션 루트 reference 복사: kice_dict.json 단어장 · hanja.json 한자 사전, 읽기 전용), log\ = 기록 (실행 중 생성: study.json 학습 진행 · 오답 노트, error.log). 예전 records\study.json 이 있고 log\study.json 이 없으면 시작할 때 log 로 복사(RecordStore.MigrateLegacy)
- SelfStudy.Android (net10.0-android, .NET for Android, 솔루션 SelfStudy.Android.sln): Core 를 그대로 쓰고 화면만 안드로이드 뷰로
  - 이름공간 SelfStudy.Droid (SelfStudy.Android 로 하면 Android.* 를 가림). Windows Gui 와 같은 화면 · 같은 이름으로 옮김 (Home · Vocab · Hanja · Arithmetic · Hint · Today · Dictionary)
  - MainActivity: 위 막대(처음 화면 · 오늘의 학습 · 설정 ▾ = 수학 연습 설정 · 오답 노트 · 배경 음악 · 정보) + Page 바꿔 끼우기, 뒤로 가기 = Page.OnBack → 처음 화면, 가로 고정
  - Common/: Ui(크기 = Windows 1200×800 기준 숫자 × 기기 배율 Ui.S, 글자 = Windows 포인트 Ui.Pt), AppTheme(theme.json), RoundButton · ThemeViews(PillLabel · SpeechBubble · FooterBanner · DecorDrawable) · TableView(표) · Dialogs(창 · 묻기) · BgmPlayer(MediaPlayer) · AppData(Assets/reference/ 의 kice_dict.json · hanja.json, 기록 FilesDir/log/study.json — Windows 의 reference · log 와 같은 구성, 예전 FilesDir/records 는 log 로 복사)
  - Hint/BeadLayout 은 Windows 와 같은 코드 (System.Drawing.PointF), BeadCanvas 는 구슬 단위 → px 로 바꿔 그림
  - reference/*.json → AndroidAsset (Assets/reference/), assets/ui/theme.json → AndroidAsset, assets/ui/*.png → drawable-nodpi (Resource.Drawable.mascot_rabbit 등)
  - 버전: Directory.Build.props 의 Version → 표시 버전, AndroidVersionCode → 버전 코드 (올릴 때 함께)
  - Release 트리밍 partial + Core 는 루트로 보존 (System.Text.Json 리플렉션)
- tests/SelfStudy.Core.Tests: xUnit

## 단어장 (reference/kice_dict.json)

- KICE 읽기 검사지 (doc/Data/KICE Reading Inventory.pdf) 부록 '초등학교 기초 어휘' (PDF 163~263쪽): 1학년 416 · 2학년 329 · 3학년 239 · 4학년 88 · 5학년 8 = 1080개 (6학년은 없음). 항목 = 낱말 · 품사 pos · 학년 · 학년 안 번호 no · 뜻풀이 senses
- tools/build_kice.py 로 만듦 (직접 고치지 말고 tools/kice_fixes.json 에 고친 것을 적고 다시 생성). PDF 는 스캔본 → Windows 내장 OCR (tools/ocr_pdf.ps1 · ocr_images.ps1, 설치할 것 없음), 중간 결과 doc/Data/kice_ocr (저장소에 넣지 않음, 지우면 다시 OCR)
  - 표의 줄 = 어휘 칸 아래 파란 선. 어휘 칸은 여러 크기로 다시 읽어 다수결, 1080개 모두 그림과 대조해 kice_fixes.json 에 고침
  - 뜻풀이 (tools/kice_lines.py): 줄마다 잘라 읽음. 짧은 줄은 Windows OCR 이 자주 틀림 → 잘 읽히는 줄(195쪽 '쪽지' 둘째 뜻)을 앞에 붙여 읽고 뗌, 여러 그림으로 다수결. 파란 번호 표시(「1」 [2] [ I ])는 지우고 읽고, 줄 맨 앞이 파랗면 새 뜻
  - 확인할 것: doc/Data/kice_ocr/review.txt (품사 이름이 아닌 것, 한글답지 않은 뜻 줄)
  - 품사가 낱말과 안 맞는 곳(정확하다 「명사」 등)은 책에 그렇게 인쇄된 것 → 그대로 둠
- 뜻이 같은 한자 hunHanja [{char, reading}]: tools/build_word_hanja.py (py tools/build_word_hanja.py, build_kice.py 가 끝에 부름). 훈이 낱말인 배정한자 (hanja.json 에 있는 것만), 동사 · 형용사는 관형형으로 맞춤 (가다 → 갈, 가깝다 → 가까울, 크다 → 큰, ㅂ · ㄷ · ㅅ · ㅎ 불규칙), 쉬운 급수 먼저. 소리만 같은 것(달다 ↔ 달 月)은 tools/word_hanja_fixes.json exclude 에 적어 뺌. 235개 낱말
- 이전 단어장(words.json · build_words.py · word_details.json, 교재 색인)은 폐기

## 한자 사전 (reference/hanja.json · hanja_words.json)

- tools/build_hanja.ps1 로 doc/Data/배정한자 전체 대표훈음 부수 음표 명기본(xls).xls 의 '배정한자' 탭에서 만듦 (Excel COM 필요, 직접 고치지 말고 다시 생성)
  - powershell -ExecutionPolicy Bypass -File tools/build_hanja.ps1 (스크립트는 UTF-8 BOM 유지: PS 5.1 이 BOM 없으면 CP949 로 읽음)
- 5978자. 급수별 읽기 범위 글자 수는 엑셀 일러두기 표와 같음 (특급Ⅱ만 표 4918, 데이터 4650 → 데이터 기준, 테스트가 검사)
- 낱말 예 reference/hanja_words.json {"敎": [["교실","敎室"], …]} (Core HanjaExamples, HanjaDictionary.Examples 에 넣음, 없으면 빈 예시): py tools/build_hanja_words.py
  - 원본 국립국어원 한국어기초사전 전체 내려받기 JSON → doc/Data/krdict/ (저장소에 넣지 않음). CC BY-SA 2.0 KR → 결과도 같은 라이선스, 도움말 › 정보에 출처 (HanjaExamples.Credit)
  - 명사 · 원어가 모두 한자 · 글자 수 같음 · 그 자리를 그 음(두음 법칙 포함)으로 읽음, 쉬운 어휘 등급 → 두 글자 → 다른 글자 급수 쉬움 순, 한자마다 4개. 8급~5급은 모두 있음 (2731자)
  - 보이는 곳: 한자 카드 표 '낱말 예' (두 개씩 한 줄, 좁으면 뺌), 단어 카드 한자 칸 (두 개)

## 천자문 · 명심보감 · 사자성어 (reference/cheonjamun.json · myeongsimbogam.json · sajaseongeo.json)

- 형식 {title, source, noteLabel, items: [{group, hanja, reading, meaning, note}]}, hanja 와 reading 의 띄어쓰기 마디 글자 수가 같아야 함 (테스트가 검사)
- 천자문: py tools/build_cheonjamun.py (위키문헌 '번역:천자문', 원문 · 번역 모두 퍼블릭 도메인, 원본은 doc/Data/wikisource/ 에 내려받음 · 저장소에 넣지 않음). 125줄 1000자, 중국 글자꼴은 우리 글자꼴로 (為 → 爲 등), 각주는 note. 직접 고치지 말고 다시 생성
- 명심보감 (68구절) · 사자성어 (147개, 주제 7개): 직접 쓴 파일 (원문은 퍼블릭 도메인, 독음 · 풀이 · 글자 풀이는 직접 씀) → json 을 바로 고침
- Android: AndroidAsset 으로 Assets/reference/ 에, AppData.Phrases

## UI 테마 ('동물 친구들 튜터', doc/UI)

- doc/UI/README_v2.md · theme_animal_tutor_v2.json · 목표 화면(Main.webp · Math.png · Mathwork.png) · 원본 그림(*.png.png, 2048px)
- tools/build_assets.ps1: 원본을 줄여(마스코트 512px · 아이콘 128px, 사전 카드 mascot_dic.png) 공용 폴더 assets/ui 에 넣고, doc/UI/Appicon.png → 안드로이드 앱 아이콘(Resources/mipmap-*: appicon · 적응형 foreground 76% · background 가장자리 색), 테마 json 을 assets/ui/theme.json 으로 복사. assets/ui 는 저장소에 넣음 (Windows Gui 임베디드 + Android 공용), doc/UI 원본 그림은 넣지 않음
- 색은 Theme 에서 theme.json 경로로 읽음 (없으면 같은 기본값). 글꼴은 추천 글꼴(주아 · 나눔스퀘어라운드 · 카페24 써라운드) 중 설치된 것 → 맑은 고딕
- 레이아웃 표(Ui.Stack · CenteredRow)는 투명 → 바탕 무늬가 보임. 새 그리기 컨트롤은 PaintedControl 을 상속

## 배경 음악 (doc/BGM)

- tools/build_bgm.ps1: doc/BGM 원본(Menu.mp3 · Progress.mp3, 1시간, 저장소에 넣지 않음)을 MP3 64kbps 모노로 다시 인코딩해 assets/bgm/menu.mp3 · progress.mp3 (저장소에 넣음, 각 약 27MB). Windows 내장 Media Foundation 사용 (ffmpeg 필요 없음)
- 빌드 때 exe 옆 bgm\ 로 복사 (build/AppFiles.targets). Gui/Common/BgmPlayer: MCI 반복 재생, 곡을 바꾸면 이전 곡은 멈춰 두고 돌아오면 이어서, 창을 내리면 멈춤
- 화면마다 StudyPage.Music: 기본 Menu, 학습 중(MathPlayPage · VocabPage · VocabQuizPage) = Progress. 설정 › 배경 음악 으로 켜기 · 끄기 (StudyRecord.MusicOff)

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
- Android (자세히: 기획서 9장): dotnet build src/SelfStudy.Android (APK: bin/Debug/net10.0-android/com.selfstudy.app-Signed.apk), 기기 실행 -t:Run, 출시 dotnet publish -c Release (aab)
  - 필요: dotnet workload android, JDK 17 (Microsoft OpenJDK), Android SDK (%LOCALAPPDATA%\Android\Sdk, platform 36). VSCode 작업 android: build · run · release
  - Windows 솔루션(SelfStudy.sln)에는 넣지 않음 → Windows 빌드에 Android 도구가 필요 없음

## 진행 상황 (기획서 7장)

- 1~5단계 완료: 단어 카드(한자 유무), 한 자리 · 두 자리 덧셈 · 뺄셈, 가로식 · 세로식(받아올림 메모 칸), 구슬 힌트(받아올림 · 받아내림 포함)
- 6단계 일부: 학습 기록, 효과음(시스템 소리), 단어 퀴즈, 틀린 문제 다시 풀기 / 남음: TTS
- 오늘의 학습: 수학만 (모두 맞힐 때까지 판마다 기록, 오답 노트). 국어 단어장 · 한자는 아직
- 한자: 한자 공부(급수 단위 칸 목록 · 카드 · 급수 퀴즈: 한자→뜻·음 / 뜻·음→한자 / 섞어서), 사전 모드 › 한자 사전 (검색 · 급수 까지 목록 · 카드). 사전 모드에 구구단 · 국어 사전(단어장 검색) · 천자문 · 명심보감 · 사자성어도. 부수 훈음은 부수 글자가 배정한자에 있을 때만 (宀 · 隹 등은 없음)

## 주의

- 사용자 대화는 한국어
