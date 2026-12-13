# SelfStudy v0.5 - 6번 '동물 친구들 튜터' 전체 UI 리소스 가이드 (v2)

홈 화면 + 오늘의 수학 연습(인트로) + 수학 풀이 화면까지 모두 통합된 테마 리소스 구성입니다.

## 1. assets/ 폴더 파일 목록 (총 9종 투명 PNG)
이전 턴과 이번 턴에 생성된 투명 PNG 이미지를 아래 이름으로 `assets/` 폴더에 저장하세요.

### [홈 화면 리소스 - 기존 5종]
- `assets/mascot_puppy.png` — 국어 단어장 강아지 (권장 140x140px)
- `assets/mascot_rabbit.png` — 수학 연습 토끼 기본형 (권장 140x140px / 풀이 화면 말풍선 옆 110x110px)
- `assets/mascot_owl.png` — 한자 사전 부엉이 (권장 140x140px)
- `assets/icon_star.png` — 별 보상 / 오늘의 학습 버튼 아이콘 (권장 24~32px)
- `assets/icon_paw.png` — 학습 달력 출석 도장 (권장 20~24px)

### [수학 인트로 & 풀이 화면 추가 리소스 - 신규 4종]
- `assets/mascot_rabbit_cheer.png` — 연필 들고 응원하는 토끼 (수학 인트로 화면 & 정답 축하 연출용, 권장 130x130px)
- `assets/icon_marble.png` — 구슬 힌트 버튼 아이콘 및 구슬 세기(수 모형) 그래픽 (권장 24~32px)
- `assets/icon_wrong_note.png` — 오답 노트 버튼 아이콘 (권장 24x24px)
- `assets/icon_settings.png` — 설정 바꾸기 버튼 아이콘 (권장 24x24px)

## 2. 화면별 적용 포인트
- **오늘의 수학 연습 (`math_intro_screen`)**:
  - 상단 설명 줄(`덧셈 · 한 자리 · ...`)을 파스텔 하늘색 알약 배지(`summary_pill`)로 감싸 가독성을 높였습니다.
  - 주요 액션(`시작하기 ▶`, `이어 하기`)은 둥글고 도톰한 3D 느낌의 테두리(`border`)를 주어 클릭감을 강화했습니다.
- **수학 문제 풀이 (`math_solve_screen`)**:
  - 하단 안내 문구(`일의 자리부터 써 봐요.`)를 토끼 튜터의 말풍선(`speech_bubble`)으로 변경해 아이가 튜터에게 직접 안내받는 느낌을 줍니다.
  - `힌트 보기 (구슬)` 버튼과 구슬 힌트 팝업 모두 `icon_marble.png`를 공통으로 사용할 수 있습니다.
