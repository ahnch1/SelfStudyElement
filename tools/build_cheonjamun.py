"""
천자문: reference/cheonjamun.json  {"title", "source", "items": [{"group", "hanja", "reading", "meaning", "note"}]}

원본: 위키문헌 '번역:천자문' (https://ko.wikisource.org/wiki/번역:천자문)
  원문 = 퍼블릭 도메인 (PD-old-100), 번역 = 번역자가 퍼블릭 도메인으로 공개 (PD-자작) → 자유롭게 씀.
  처음 실행 때 내려받아 doc/Data/wikisource/cheonjamun.wiki 에 두고 (저장소에 넣지 않음), 지우면 다시 받음.

  - 한 항목 = 여덟 글자 두 구 (天地玄黃 宇宙洪荒), 125개 = 1000자
  - 각주(<ref>)는 뜻풀이에서 빼서 note 로
  - group = 몇 번째 묶음 (1묶음~13묶음: 열 항목씩)
  - 중국 · 일본 글자꼴은 우리 배정한자 글자꼴로 (為 → 爲, 青 → 靑 …: KOREAN_FORMS), 호환 한자는 NFKC 로
사용: py tools/build_cheonjamun.py
"""
import json
import os
import re
import sys
import unicodedata
import urllib.parse
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CACHE = os.path.join(ROOT, "doc", "Data", "wikisource", "cheonjamun.wiki")
OUT = os.path.join(ROOT, "reference", "cheonjamun.json")
PAGE = "번역:천자문"


def download():
    params = urllib.parse.urlencode({"action": "parse", "page": PAGE, "prop": "wikitext", "format": "json", "formatversion": "2"})
    req = urllib.request.Request("https://ko.wikisource.org/w/api.php?" + params, headers={"User-Agent": "SelfStudyBuilder/1.0"})
    with urllib.request.urlopen(req, timeout=60) as r:
        text = json.load(r)["parse"]["wikitext"]
    os.makedirs(os.path.dirname(CACHE), exist_ok=True)
    with open(CACHE, "w", encoding="utf-8") as f:
        f.write(text)
    return text


def source():
    if os.path.exists(CACHE):
        with open(CACHE, encoding="utf-8") as f:
            return f.read()
    return download()


KOREAN_FORMS = dict(p for p in "即卽 啟啓 恆恒 敕勅 既旣 晚晩 為爲 舉擧 迴廻 鉴鑑 隸隷 青靑 顛顚 緜綿 皋皐 笋筍 妍姸".split())


def korean_form(text):
    return "".join(KOREAN_FORMS.get(c, c) for c in unicodedata.normalize("NFKC", text))


REF = re.compile(r"<ref[^>]*>(.*?)</ref>", re.S)


def clean(s):
    s = re.sub(r"\{\{[^{}|]*\|([^{}]*)\}\}", r"\1", s)  # {{틀|내용}} → 내용
    s = re.sub(r"\[\[(?:[^|\]]*\|)?([^\]]*)\]\]", r"\1", s)
    s = re.sub(r"'{2,}", "", s)
    s = re.sub(r"\s+([,.])", r"\1", s)
    return re.sub(r"\s+", " ", s).strip()


def parse(text):
    """표의 행: | 원문 / |rowspan=2| 번역 / | 독음 (행 구분 |-)"""
    rows = [r.strip() for r in text.split("\n|-")]
    items = []
    i = 0
    while i < len(rows):
        m = re.search(r"lang\|zh\|([^}]*)\}", rows[i])
        if not m:
            i += 1
            continue
        hanja = korean_form(re.sub(r"\s+", " ", m.group(1)).strip())
        trans = ""
        t = re.search(r"rowspan=2\s*\|(.*)", rows[i], re.S)
        if t:
            trans = t.group(1)
        reading = rows[i + 1].lstrip("|").strip() if i + 1 < len(rows) else ""
        reading = REF.sub("", reading).split("\n")[0].strip()
        notes = [clean(n) for n in REF.findall(trans)]
        meaning = clean(REF.sub("", trans))
        items.append({"hanja": hanja, "reading": clean(reading), "meaning": meaning, "note": " / ".join(notes)})
        i += 2
    return items


def main():
    items = parse(source())
    chars = "".join(x["hanja"].replace(" ", "") for x in items)
    if len(items) != 125 or len(chars) != 1000:
        sys.exit(f"천자문 항목 {len(items)}개 · {len(chars)}자 (125개 · 1000자여야 함)")
    for n, x in enumerate(items):
        x["group"] = f"{n // 10 + 1}묶음"
        if len(x["reading"].replace(" ", "")) != 8:
            print(f"독음 글자 수 확인: {x['hanja']} / {x['reading']}")
        if not x["meaning"]:
            print(f"뜻풀이 없음: {x['hanja']}")
    data = {
        "title": "천자문",
        "source": "위키문헌 번역:천자문 (원문 · 번역 퍼블릭 도메인)",
        "items": [{k: x[k] for k in ("group", "hanja", "reading", "meaning", "note") if x[k]} for x in items],
    }
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"{OUT}: {len(items)}개")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
