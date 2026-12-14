"""
단어장 낱말에 뜻이 같은 한자 붙이기: reference/kice_dict.json 의 낱말마다 훈이 그 낱말인 한자를
reference/hanja.json (급수별 배정한자) 에서 찾아 "hunHanja": [{"char": "木", "reading": "나무 목"}] 로 넣음.

  - 명사 등: 훈 = 낱말 (나무 → 나무 목 木, 눈 → 눈 목 目 · 눈 설 雪)
  - 동사 · 형용사: 훈은 '-ㄹ/을' · '-ㄴ/은' 꼴 → 낱말을 그 꼴로 바꿔 맞춤
    (가다 → 갈 去, 가깝다 → 가까울 近, 먹다 → 먹을 食, 크다 → 큰 大, 듣다 → 들을 聞, 공부하다 → 공부할)
  - 훈음이 여럿이면 (降 = 내릴 강 | 항복할 항) 맞은 훈음만, 음표(:)는 뺌
  - 순서: 쉬운 급수 먼저 (코드가 클수록 쉬움), 같은 급수는 hanja.json 순서
  - 소리만 같고 뜻이 다른 것 (달다 ↔ 달 月, 팔다 ↔ 팔 臂) 은 tools/word_hanja_fixes.json 의 exclude 에 적어 뺌
    ("exclude": {"낱말": "빼는 한자들"})
다시 만들어도 같은 결과 (이미 있는 hunHanja 는 지우고 다시 넣음). tools/build_kice.py 가 끝에 부름.

사용: py tools/build_word_hanja.py
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORDS = os.path.join(ROOT, "reference", "kice_dict.json")
HANJA = os.path.join(ROOT, "reference", "hanja.json")
FIXES = os.path.join(ROOT, "tools", "word_hanja_fixes.json")

BASE, JONG_COUNT = 0xAC00, 28
RIEUL, BIEUP, DIGEUT, SIOT, HIEUT, NIEUN = 8, 17, 7, 19, 27, 4


def split_syl(ch):
    """음절 → (받침 없는 음절, 받침 번호). 한글 음절이 아니면 None"""
    code = ord(ch) - BASE
    if not 0 <= code < 11172:
        return None
    return chr(BASE + code - code % JONG_COUNT), code % JONG_COUNT


def with_jong(open_syl, jong):
    return chr(ord(open_syl) + jong)


BIEUP_VERBS = {"돕", "굽", "눕", "줍", "깁"}  # ㅂ 불규칙 동사 (형용사는 대부분 ㅂ 불규칙: 가깝다 → 가까울)


def modifier_forms(word, adjective):
    """
    동사 · 형용사의 관형형 후보. 훈은 '-ㄹ/을' 꼴 (갈, 먹을), 형용사는 '-ㄴ/은' 꼴도 (큰, 작은, 긴).
    받침 규칙 + ㅂ · ㄷ · ㅅ · ㅎ 불규칙 (ㅂ · ㅎ 은 형용사만, ㅂ 동사는 BIEUP_VERBS)
    """
    if not word.endswith("다") or len(word) < 2:
        return set()
    stem = word[:-1]
    head, last = stem[:-1], stem[-1]
    parts = split_syl(last)
    if parts is None:
        return set()
    open_syl, jong = parts
    rl = set()  # -ㄹ/을 꼴
    n = set()   # -ㄴ/은 꼴 (형용사만)
    if jong == 0:  # 가 → 갈, 크 → 큰
        rl.add(head + with_jong(open_syl, RIEUL))
        n.add(head + with_jong(open_syl, NIEUN))
    elif jong == RIEUL:  # 놀 → 놀, 길 → 긴
        rl.add(stem)
        n.add(head + with_jong(open_syl, NIEUN))
    else:
        rl.add(stem + "을")  # 먹을
        n.add(stem + "은")   # 작은
        if jong == BIEUP and (adjective or last in BIEUP_VERBS):  # 가깝 → 가까울 · 가까운
            rl.add(head + open_syl + "울")
            n.add(head + open_syl + "운")
        elif jong == DIGEUT:  # 듣 → 들을 (묻다 · 걷다는 두 뜻이라 규칙 · 불규칙 모두)
            rl.add(head + with_jong(open_syl, RIEUL) + "을")
        elif jong == SIOT:  # 짓 → 지을
            rl.add(head + open_syl + "을")
            n.add(head + open_syl + "은")
        elif jong == HIEUT and adjective:  # 파랗 → 파랄 · 파란 (놓다 · 넣다 · 좋다는 규칙)
            rl.add(head + with_jong(open_syl, RIEUL))
            n.add(head + with_jong(open_syl, NIEUN))
    return rl | (n if adjective else set())


def candidates(entry):
    word = entry["word"].replace(" ", "")
    out = {word}
    pos = entry.get("pos") or ""
    if "동사" in pos or "형용사" in pos:
        out |= modifier_forms(word, "형용사" in pos)
    return out


PAREN = re.compile(r"\([^)]*\)|\[[^\]]*\]")


def readings(h):
    """한자의 훈음들 → [(훈 낱말들, 보여 줄 훈음)]. 예: '틈/겨를 가:' → ({'틈', '겨를'}, '틈/겨를 가')"""
    out = []
    for part in h["reading"].split("|"):
        shown = part.replace("(:)", "").replace(":", "").strip()
        tokens = shown.split()
        if len(tokens) < 2:
            continue
        hun = PAREN.sub("", " ".join(tokens[:-1]))
        words = {w.replace(" ", "") for w in re.split(r"[/,]", hun) if w.strip()}
        out.append((words, shown))
    return out


def main():
    with open(WORDS, encoding="utf-8") as f:
        entries = json.load(f)
    with open(HANJA, encoding="utf-8") as f:
        hanja = json.load(f)

    index = {}  # 훈 낱말 → [(쉬움 순서, 차례, 한자, 훈음)]
    for i, h in enumerate(hanja):
        for words, shown in readings(h):
            for w in words:
                index.setdefault(w, []).append((-int(h["level"] or 0), i, h["char"], shown))

    with open(FIXES, encoding="utf-8") as f:
        exclude = json.load(f)["exclude"]

    found = 0
    for e in entries:
        e.pop("hunHanja", None)
        hits = sorted({x for c in candidates(e) for x in index.get(c, [])})
        seen, picks = set(exclude.get(e["word"], "")), []
        for _, _, ch, shown in hits:
            if ch not in seen:
                seen.add(ch)
                picks.append({"char": ch, "reading": shown})
        if picks:
            e["hunHanja"] = picks
            found += 1

    with open(WORDS, "w", encoding="utf-8") as f:
        json.dump(entries, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"뜻이 같은 한자가 있는 낱말 {found} / {len(entries)} → {WORDS}")


if __name__ == "__main__":
    sys.exit(main())
