"""
한자마다 그 한자가 쓰인 낱말 예시: reference/hanja_words.json {"敎": [["교실", "敎室"], ["교사", "敎師"], …], …}

원본: 국립국어원 한국어기초사전 전체 내려받기 (JSON) → doc/Data/krdict/*.json (저장소에 넣지 않음).
  라이선스 CC BY-SA 2.0 KR → 결과 파일도 같은 라이선스, 앱 도움말 › 정보에 출처 표시.

  - 낱말 = 표제어 단위 '단어', 품사 명사, 원어가 모두 한자이고 글자 수가 낱말과 같은 것 (한 음절 = 한 한자)
  - 한자는 reference/hanja.json 에 있는 것만 (호환 한자는 NFKC 로 맞춤, 표기는 hanja.json 글자로)
  - 그 한자를 그 자리에서 대표음 (또는 두음 법칙 · 다른 훈음의 음) 으로 읽는 낱말
  - 순서: 어휘 등급 (초급 → 중급 → 고급 → 없음) → 두 글자 먼저 → 다른 글자들이 쉬운 급수 → 가나다
  - 한자마다 COUNT 개까지
사용: py tools/build_hanja_words.py
"""
import glob
import json
import os
import sys
import unicodedata

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "doc", "Data", "krdict")
HANJA = os.path.join(ROOT, "reference", "hanja.json")
OUT = os.path.join(ROOT, "reference", "hanja_words.json")
COUNT = 4
LEVELS = {"초급": 0, "중급": 1, "고급": 2}


def feats(f):
    f = f if isinstance(f, list) else [f]
    return {x["att"]: x["val"] for x in f if isinstance(x, dict)}


def is_hanja(ch):
    return unicodedata.name(ch, "").startswith("CJK")


def entries():
    """한국어기초사전 표제어 → (낱말, 원어, 등급 순서)"""
    files = sorted(glob.glob(os.path.join(SRC, "*.json")))
    if not files:
        sys.exit(f"한국어기초사전 JSON 이 없어요: {SRC}")
    for path in files:
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
        for e in data["LexicalResource"]["Lexicon"]["LexicalEntry"]:
            info = feats(e.get("feat", []))
            if info.get("lexicalUnit") != "단어" or info.get("partOfSpeech") != "명사":
                continue
            origin = info.get("origin", "").strip()
            lemma = e.get("Lemma")
            lemma = lemma[0] if isinstance(lemma, list) else lemma
            word = feats(lemma["feat"]).get("writtenForm", "").strip()
            if not origin or len(origin) != len(word) or len(word) < 2:
                continue
            if not all(is_hanja(c) for c in origin) or not all("가" <= c <= "힣" for c in word):
                continue
            yield word, origin, LEVELS.get(info.get("vocabularyLevel"), 3)


def sounds(h):
    """그 한자의 음들 (훈음마다 끝 낱말) + 두음 법칙 꼴 (례 → 예, 력 → 역, 로 → 노 …)"""
    out = set()
    for part in h["reading"].split("|"):
        tokens = part.replace("(:)", "").replace(":", "").split()
        if tokens:
            out.add(tokens[-1])
    out.add(h["sound"])
    return out | {initial_rule(s) for s in out}


def initial_rule(s):
    """두음 법칙: 첫소리 ㄹ → ㄴ/ㅇ, ㄴ → ㅇ (ㅣ · ㅑ 계열 앞)"""
    if not s or not "가" <= s[0] <= "힣":
        return s
    code = ord(s[0]) - 0xAC00
    cho, jung, jong = code // 588, (code % 588) // 28, code % 28
    y_vowels = {2, 3, 6, 7, 12, 17, 20}  # ㅑ ㅒ ㅕ ㅖ ㅛ ㅠ ㅣ
    if cho == 5:  # ㄹ
        cho = 11 if jung in y_vowels else 2
    elif cho == 2 and jung in y_vowels:  # ㄴ
        cho = 11
    return chr(0xAC00 + cho * 588 + jung * 28 + jong) + s[1:]


def main():
    with open(HANJA, encoding="utf-8") as f:
        hanja = json.load(f)
    by_char = {}
    for h in hanja:
        by_char.setdefault(unicodedata.normalize("NFKC", h["char"]), h)
    level = {k: -int(h["level"] or 0) for k, h in by_char.items()}  # 작을수록 쉬움

    found = {}  # 한자 → {(낱말, 원어): 순서 열쇠}
    for word, origin, rank in entries():
        norm = unicodedata.normalize("NFKC", origin)
        if not all(c in by_char for c in norm):
            continue
        shown = "".join(by_char[c]["char"] for c in norm)
        others = sum(level[c] for c in norm)
        for i, c in enumerate(norm):
            if word[i] not in sounds(by_char[c]):
                continue
            key = (rank, len(word), others - level[c], word)
            pairs = found.setdefault(by_char[c]["char"], {})
            if (word, shown) not in pairs or key < pairs[(word, shown)]:
                pairs[(word, shown)] = key

    result = {}
    for h in hanja:  # hanja.json 순서
        pairs = found.get(h["char"])
        if pairs:
            result[h["char"]] = [list(p) for p, _ in sorted(pairs.items(), key=lambda x: x[1])[:COUNT]]

    with open(OUT, "w", encoding="utf-8") as f:
        f.write("{\n")
        f.write(",\n".join(f" {json.dumps(k, ensure_ascii=False)}: {json.dumps(v, ensure_ascii=False)}" for k, v in result.items()))
        f.write("\n}\n")
    print(f"예시 낱말이 있는 한자 {len(result)} / {len(hanja)} → {OUT}")


if __name__ == "__main__":
    sys.exit(main())
