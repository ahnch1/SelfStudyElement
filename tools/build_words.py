"""
단어장(setting/words.json) 만들기: doc/Data 의 교재 PDF에서 학습 단어만 뽑음.

  준비: pdftotext (poppler) 로 각 PDF를 UTF-8 텍스트로 (스크립트가 직접 실행)
  사용: python tools/build_words.py [pdftotext 경로]

교재별로 학습 단어가 있는 곳 (소개말 · 머리말 · 지문은 쓰지 않음)
  교과 속 어휘 (국어 · 사회 · 과학 · 통합교과)  책 끝의 '색인'
      과학 3~4학년은 색인 글꼴이 깨져 단원 머리말 목록 사용 (SCIENCE_34)
  꼼알어휘                                     머리말의 학습 어휘 35개 + '낱말 뜻 알기'의 뜻과 예문 (KKOMAL)
  알맹이 (기본 1·2, 심화 1·2)                   '오늘의 읽기 규칙' 낱말 /발음/ 중 기본형 낱말만 (ALMAENGI)
  한글이 트이는 동시 (자음편)                    자음별 '글자를 따라 쓰고 읽어봅시다'의 연습 낱말 (DONGSI)
제외
  2023 초등 어휘싹 1~6학년: 글자 레이어가 없는 스캔본이라 텍스트 추출 불가
  한글이 트이는 동시 (받침편): 연습 낱말이 밑줄로만 표시되어 텍스트로 구분 불가

중복은 띄어쓰기를 무시하고 비교해 처음 나온 것(낮은 학년)만 남김.
tools/word_details.json 에 있는 낱말은 한자 · 훈음 · 뜻 · 예문을 그 내용으로 채움.
"""
import json
import os
import re
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, "doc", "Data")
OUT = os.path.join(ROOT, "setting", "words.json")
DETAILS = os.path.join(ROOT, "tools", "word_details.json")

# (파일 이름, 학년, 출처 표시)  학년 범위 교재는 낮은 학년. 순서 = 중복일 때 우선순위
INDEX_BOOKS = [
    ("교과 속 어휘 국어, 1~2학년", 1, "교과 속 어휘 국어 1~2학년"),
    ("교과 속 어휘 통합교과, 1~2학년", 1, "교과 속 어휘 통합교과 1~2학년"),
    ("교과 속 어휘 국어, 3~4학년", 3, "교과 속 어휘 국어 3~4학년"),
    ("교과 속 어휘 사회, 3~4학년", 3, "교과 속 어휘 사회 3~4학년"),
    ("교과 속 어휘 국어, 5~6학년", 5, "교과 속 어휘 국어 5~6학년"),
    ("교과 속 어휘 사회, 5-6학년", 5, "교과 속 어휘 사회 5~6학년"),
    ("교과 속 어휘 과학, 5~6학년", 5, "교과 속 어휘 과학 5~6학년"),
]

# 과학 3~4학년: 단원 머리말 목록 ("철과 플라스틱"처럼 묶인 것은 나눔, "여러살이 식물"은 머리말 오타라 뺌)
SCIENCE_34 = """물체 물질 철 플라스틱 나무 고무 자석 나침반 자기력 동물 아가미 지느러미 모방 적응 흙 풍화 침식 식물 풀
이끼 수생식물 지층 암석 퇴적암 화석 |물질의 상태| 고체 액체 기체 부피 진동 소리 |소리의 세기| |소리의 높낮이| 소음 측정 무게
수평 용수철 곤충 알 애벌레 번데기 성충 탈바꿈 |동물의 한살이| 화산 지진 화강암 현무암 혼합물 |혼합물의 분리| 거름 거름장치
증발 |식물의 한살이| 뿌리 줄기 잎 꽃 열매 씨 |한해살이 식물| |여러해살이 식물| 물 얼음 수증기 응결 |물의 상태 변화| 가열
|빛의 직진| 투명 불투명 그림자 |빛의 반사| 거울 지구 달 육지 바다 공기 지표면 |물의 순환|"""

# 색인에서 줄이 나뉘거나 쪽수 · 숫자가 섞여 깨진 항목 고치기 (None = 뺌)
INDEX_FIX = {
    "사람이나 사물의 성질이나 모양을": "사람이나 사물의 성질이나 모양을 나타내는 말",
    "나타내는 말": None,
    "0 1 방언": "방언",
    "글쓴이이나 인물의 마음 짐작하기": "글쓴이나 인물의 마음 짐작하기",  # 원문 오타
    "3.1절": "3·1절",
    ".1절": "3·1절",
    "불교(절, 탑, 불상)": "불교",
    "교과 속 어휘": None,
}

# 꼼알어휘 (학년 표시 없음 → 3학년): 낱말, 뜻, 예문 ('낱말 뜻 알기'에서)
KKOMAL = [
    ("구분하다", "기준에 따라 전체를 몇 개로 나누다.", "청팀과 백팀으로 구분하다."),
    ("적절하다", "꼭 알맞다.", ""),
    ("관련되다", "서로 연결되어 가까운 관계에 있다.", "이번 전시회에는 환경 문제와 관련된 작품이 전시되어 있습니다."),
    ("추측하다", "어떤 것을 바탕으로 짐작하여 생각하다.", ""),
    ("짐작하다", "어림잡아 생각하다.", "나는 친구의 마음이 어떤지 짐작할 수 없다."),
    ("조사하다", "자세히 살펴보거나 찾아보다.", ""),
    ("해결하다", "문제를 풀거나 일을 처리하다.", ""),
    ("계획", "앞으로 할 일에 대해 미리 생각하여 세운 내용", ""),
    ("실천하다", "생각한 것을 실제로 행하다.", ""),
    ("주의하다", "마음에 새겨 두고 조심하다.", ""),
    ("유의하다", "마음에 새겨 두어 조심하며 관심을 가지다.", "건강에 유의하다."),
    ("비교하다", "둘 이상의 사물을 맞대어 살피다.", ""),
    ("공통점", "둘 이상 사이에서 모두 같거나 통하는 점", ""),
    ("자료", "연구나 조사의 바탕이 되는 재료", "다양한 자료를 수집하다."),
    ("활용하다", "충분히 잘 이용하다.", "인터넷을 다양하게 활용하고 있다."),
    ("제시하다", "말이나 글로 나타내어 보이게 하다.", ""),
    ("의견", "어떤 일에 대한 생각", ""),
    ("이유", "어떤 결과에 이르게 된 까닭", "반대하는 이유가 있었다."),
    ("토의하다", "어떤 일을 검토하고 의논하다.", "환경 문제에 대해 토의하다."),
    ("의논하다", "서로 의견을 주고받다.", ""),
    ("목적", "이루려고 하는 일", "목적을 이루다."),
    ("고려하다", "생각하고 헤아려 보다.", "사정을 고려하다."),
    ("예상하다", "어떤 일이 일어나기 전에 미리 생각하다.", "그림을 보고 학습 내용을 예상했다."),
    ("결과", "", ""),
    ("분류하다", "종류에 따라 나누다.", "옷을 계절에 따라 분류해서 옷장에 넣었어요."),
    ("개발하다", "더 쓸모 있게 만들다.", "관광지로 개발하다."),
    ("보존하다", "잘 보호하고 지켜서 남기다.", ""),
    ("방안", "일을 처리하거나 해결하여 나갈 방법이나 계획", ""),
    ("일정하다", "크기, 모양, 시간 등이 하나로 정해져 있다.", ""),
    ("공정하다", "어느 쪽으로 치우치지 않고 올바르다.", "내 손으로 공정한 세상을 만들어요."),
    ("조절하다", "적당하게 맞추다.", ""),
    ("영향", "어떤 일에 의해 다른 일이 생기거나 달라지는 것", ""),
    ("효과", "목적을 가진 행동에 의한 좋은 결과", ""),
    ("토론하다", "어떤 문제에 대하여 여러 사람이 각각 의견을 내세워 말하다.", "토론할 때는 지켜야 할 규칙과 절차가 있어."),
    ("관점", "사물을 관찰할 때, 생각하는 태도나 방향", ""),
]

# 알맹이: 읽기 규칙 낱말 중 기본형(조사 · 어미가 붙지 않은 것)만. 발음은 PDF에서 읽음
ALMAENGI = [
    ("알맹이 기본1_3학년1학기", 3, "알맹이 읽기 기본 1 (3학년)",
     "나뭇잎 색연필 담요 꽃잎 감각적 폭죽 첫날 꽃망울 앞마당 이튿날 축구 공작새 식물 국물 국민 어떻게 얼음골 암탉 붉다 읽다 "
     "육지 물속 햇빛 속도 활동 발상 평가 식당 일상 역사 옷감 많다 먹보 나뭇가지 잇달아 막대기 역할 옛날 심각성 약속 박수 않다 끓다"),
    ("알맹이 기본2_3학년2학기", 3, "알맹이 읽기 기본 2 (3학년)",
     "손가락 극장 몸짓 윷가락 납작 많이 그렇지만 좋다 쌓다 식사 직접 국가 설날 쥐불놀이 달님 줄넘기 놓다 신라 천리 대관령 "
     "현장체험학습 전통민속관 할아버지 귓속말 악기 관람 원래 난로 전라도"),
    ("알맹이 심화1_4학년1학기", 4, "알맹이 읽기 심화 1 (4학년)",
     "욕심 국화 장점 오랫동안 학급 깨끗이 확인 박물관 퇴적물 습관 경복궁 삼겹살 앞뒤 밀집 국제 텃밭 특징 돋보기 급식 볼거리 "
     "특색 답사 물고기 욕조 전통음악 두레놀이 한살이 깊이 학교 학생 불법 협동 점자 업적 밥맛 학자 문자 목구멍 어린이 없다 "
     "접시 접종 밤길 곧장 바닷가"),
    ("알맹이 심화2_4학년2학기", 4, "알맹이 읽기 심화 2 (4학년)",
     "작가 곡식 목장 놀이 용돈 택배 혹시 낙하산 독후감 공식적 적절 쌓이다 손바닥 햇볕 직장 식혜 울음 힙합 급히 곧바로 쇠붙이 "
     "같이 굳이 맏이 복도 연어구이 인기 백록담 꼭대기 땅속 출전 통증 졸업 문득 인권 앞문 얼음 높이 사용법 절제 이렇게"),
]

# 동시 자음편: 자음별 연습 문장에서 그 자음으로 시작하는 연습 낱말 (감탄사 '하하 호호 히히'는 뺌)
DONGSI = ("아우 우유 여우 기린 군고구마 구름빵 노란색 눈인사 눈사람 두둥실 더듬이 도토리 로봇 리본 라면 무지개 무엇 무 비누 "
          "바구니 사진 새 사과 지렁이 조약돌 장다리꽃 친척집 첨벙첨벙 콜록콜록 키 코 타조 털보 태권도 폭죽 펄럭펄럭 헐레벌떡 호랑이")


def pdf_text(pdftotext, name):
    """PDF → UTF-8 텍스트 (보기 좋게 칸을 맞춘 -layout)"""
    with tempfile.TemporaryDirectory() as tmp:
        out = os.path.join(tmp, "out.txt")
        subprocess.run([pdftotext, "-enc", "UTF-8", "-layout", os.path.join(DATA, name + ".pdf"), out],
                       check=True, stderr=subprocess.DEVNULL)  # 한국어 CMap 없음 경고는 결과와 무관
        with open(out, encoding="utf-8", errors="replace") as f:
            return f.read()


def index_words(text):
    """책 끝 '색인' ~ 판권(발행일) 사이: 칸 사이가 두 칸 이상 띄어져 있으므로 그것으로 나누고 쪽수를 뗌"""
    lines = text.split("\n")
    start = max(i for i, l in enumerate(lines) if l.strip() == "색인")
    end = next((i for i in range(start, len(lines)) if "발행일" in lines[i]), len(lines))
    words = []
    for line in lines[start + 1:end]:
        if "스스로 배우는" in line or "초등학교" in line:
            continue
        for part in re.split(r"\s{2,}", line):
            part = re.sub(r"[㉠-㉭]", "", part).strip()
            # 앞뒤에 붙은 쪽수 ("11, 13 무궁화", "반점 41") 떼기. 낱말 안의 숫자(5대양, 1인당)는 둠
            part = re.sub(r"^[,.]?\s*(\d+\s*,\s*)*\d+\s+(?=\S)", "", part)
            part = re.sub(r"(?<=[가-힣)])\s+\d+$", "", part).strip()
            if part in INDEX_FIX:
                part = INDEX_FIX[part]
            if part and re.search(r"[가-힣]", part):
                words.append(part)
    return words


def pronunciations(text):
    """'색연필 /생년필/' → {색연필: 생년필} (레이아웃 때문에 낀 띄어쓰기는 지움)"""
    result = {}
    for m in re.finditer(r"([가-힣][가-힣 ]{0,10}?[가-힣])\s*/([가-힣 ]+)/", text):
        result.setdefault(m.group(1).replace(" ", ""), m.group(2).replace(" ", ""))
    return result


def main():
    pdftotext = sys.argv[1] if len(sys.argv) > 1 else "pdftotext"
    with open(DETAILS, encoding="utf-8") as f:
        details = {w["word"]: w for w in json.load(f)}

    entries, seen = [], {}

    def add(word, grade, source, meaning="", example="", pronunciation=None):
        key = word.replace(" ", "")
        if key in seen:  # 중복: 앞 항목에 비어 있는 뜻 · 예문 · 발음만 채움
            e = seen[key]
            e["meaning"] = e["meaning"] or meaning
            e["example"] = e["example"] or example
            if pronunciation and pronunciation != word:
                e.setdefault("pronunciation", pronunciation)
            return
        e = {"word": word, "hanja": None, "meaning": meaning, "example": example, "grade": grade}
        if pronunciation and pronunciation != word:
            e["pronunciation"] = pronunciation
        d = details.get(word)
        if d:
            e.update({k: d[k] for k in ("hanja", "reading") if d.get(k)})
            e["meaning"] = meaning or d.get("meaning", "")
            e["example"] = example or d.get("example", "")
        e["source"] = source
        seen[key] = e
        entries.append(e)

    for w in DONGSI.split():
        add(w, 1, "한글이 트이는 동시 (자음편)")
    texts = {name: pdf_text(pdftotext, name) for name, _, _ in INDEX_BOOKS}
    for name, grade, source in INDEX_BOOKS[:2]:
        for w in index_words(texts[name]):
            add(w, grade, source)
    for name, grade, source in INDEX_BOOKS[2:4]:
        for w in index_words(texts[name]):
            add(w, grade, source)
    for w in re.findall(r"\|([^|]+)\||(\S+)", SCIENCE_34):
        add(w[0] or w[1], 3, "교과 속 어휘 과학 3~4학년")
    for name, grade, source, words in ALMAENGI[:2]:
        pron = pronunciations(pdf_text(pdftotext, name))
        for w in words.split():
            add(w, grade, source, pronunciation=pron.get(w))
    for w, meaning, example in KKOMAL:
        add(w, 3, "꼼꼼하게 알아가는 어휘", meaning, example)
    for name, grade, source, words in ALMAENGI[2:]:
        pron = pronunciations(pdf_text(pdftotext, name))
        for w in words.split():
            add(w, grade, source, pronunciation=pron.get(w))
    for name, grade, source in INDEX_BOOKS[4:]:
        for w in index_words(texts[name]):
            add(w, grade, source)

    # 교재 순서는 그대로, 교재 안에서는 가나다순 (색인은 여러 단이 섞여 읽히므로)
    order = {}
    for e in entries:
        order.setdefault(e["source"], len(order))
    entries.sort(key=lambda e: (order[e["source"]], e["word"]))

    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("[\n" + ",\n".join("  " + json.dumps(e, ensure_ascii=False) for e in entries) + "\n]\n")
    by_source = {}
    for e in entries:
        by_source[e["source"]] = by_source.get(e["source"], 0) + 1
    print(f"{len(entries)}개 → {OUT}")
    for s, n in by_source.items():
        print(f"  {n:4d}  {s}")


if __name__ == "__main__":
    main()
