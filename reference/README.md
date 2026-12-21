# reference

exe 옆 `reference\` 로 복사되는 참고 자료 폴더 (읽기 전용 사전 데이터). 학습 기록 · 오답 노트는 여기가 아니라 실행 중 만들어지는 `log\` 에 저장 (이 README는 복사하지 않음).

- kice_dict.json: 단어장 = KICE 읽기 검사지 초등학교 기초 어휘 1080개 (tools/build_kice.py 로 생성)
- hanja.json: 한자 사전 (tools/build_hanja.ps1 로 생성)
- kice_dict.json 의 hunHanja: 낱말과 뜻이 같은 한자 (tools/build_word_hanja.py 로 생성)
- hanja_words.json: 한자마다 그 한자가 쓰인 낱말 예 (tools/build_hanja_words.py 로 생성).
  원본 = 국립국어원 한국어기초사전 (https://krdict.korean.go.kr), 크리에이티브 커먼즈 저작자표시-동일조건변경허락 2.0 대한민국 (CC BY-SA 2.0 KR).
  이 파일도 같은 라이선스로 배포. 앱 도움말 › 정보에 출처 표시
- cheonjamun.json: 천자문 125줄 1000자 (tools/build_cheonjamun.py 로 생성). 원본 = 위키문헌 번역:천자문 (원문 · 번역 퍼블릭 도메인)
- myeongsimbogam.json: 명심보감 68구절 (원문 퍼블릭 도메인, 독음 · 풀이는 직접 씀, 직접 고치는 파일)
- sajaseongeo.json: 사자성어 147개 (뜻풀이 · 글자 풀이는 직접 씀, 직접 고치는 파일)
