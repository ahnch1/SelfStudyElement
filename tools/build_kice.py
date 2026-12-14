"""
KICE 어휘 사전(reference/kice_dict.json) 만들기: doc/Data/KICE Reading Inventory.pdf 의 부록
'학년별 어휘' 표 (PDF 163~263쪽: 번호 · 어휘 · 품사 · 뜻풀이, 1학년 416 · 2학년 329 · 3학년 239 · 4학년 88 · 5학년 8개).

PDF 는 글자 레이어가 없는 스캔본 → Windows 내장 기능으로 읽음 (설치할 것 없음)
  1. tools/ocr_pdf.ps1    쪽을 그림으로 (Windows.Data.Pdf) + 한국어 OCR (Windows.Media.Ocr) → 단어 위치 tsv
  2. 표의 줄 = 어휘 칸 아래 파란 선 (그림에서 찾음), 칸 = 가로 위치
  3. 어휘 칸은 잘라 여러 크기로 다시 OCR (tools/ocr_images.ps1) → 다수결
  4. 뜻풀이는 줄마다 잘라 다시 OCR (tools/kice_lines.py: 파란 번호 표시로 뜻 나누기 · 다수결)
  5. tools/kice_fixes.json: 그림을 보고 고친 어휘 · 품사 · 뜻 ("쪽-줄": {...}, 어휘는 1080개 모두 그림과 대조함), 뜻 줄 ("lines": {"쪽-줄_줄번호": 글})

사용: python tools/build_kice.py           (OCR 은 doc/Data/kice_ocr 에 저장해 두고 다시 쓰지 않음, 새로 하려면 그 폴더를 지움)
결과: reference/kice_dict.json, 확인할 것: doc/Data/kice_ocr/review.txt
"""
import json
import os
import re
import subprocess
import sys

from PIL import Image, ImageOps

import build_word_hanja
import kice_lines

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PDF = os.path.join(ROOT, "doc", "Data", "KICE Reading Inventory.pdf")
CACHE = os.path.join(ROOT, "doc", "Data", "kice_ocr")
OUT = os.path.join(ROOT, "reference", "kice_dict.json")
FIXES = os.path.join(ROOT, "tools", "kice_fixes.json")
FIRST, LAST = 163, 263
WIDTH = 2400  # 쪽 그림 너비 (칸 위치는 이 너비 기준)

# 칸 가로 범위 (WIDTH 기준)
COL_NO, COL_WORD, COL_POS, COL_MEAN = (240, 400), (405, 705), (712, 990), (995, 2200)
POS_NAMES = ["명사", "대명사", "수사", "동사", "형용사", "관형사", "부사", "감탄사", "조사", "의존 명사", "보조 동사", "보조 형용사", "품사 없음"]


def run_ps(script, *args):
    subprocess.run(["powershell", "-ExecutionPolicy", "Bypass", "-File", os.path.join(ROOT, "tools", script), *args], check=True,
                   stdout=subprocess.DEVNULL)


def ocr_pages():
    if os.path.exists(os.path.join(CACHE, f"p{LAST:03d}.tsv")):
        return
    print("쪽 OCR ...")
    run_ps("ocr_pdf.ps1", PDF, str(FIRST), str(LAST), CACHE, str(WIDTH), "-png")


def row_lines(png):
    """어휘 칸 아래 파란 선의 y (표 머리 아래 선부터)"""
    im = Image.open(png).convert("RGB")
    px = im.load()
    ys, prev = [], None
    for y in range(150, im.height - 150):
        vals = [px[x, y] for x in range(430, 690, 10)]
        if sum(1 for (r, g, b) in vals if b > 150 and r < 150 and b - r > 40) >= 20:
            if prev is None or y - prev > 3:
                ys.append(y)
            prev = y
    # 표 머리 = 위가 연보라로 칠해진 선 → 그 아래부터가 줄
    for i, y in enumerate(ys):
        r, g, b = px[550, y - 30]
        if 180 < r < 215 and b > 215:
            return ys[i:]
    return []


def read_words(tsv):
    words = []
    with open(tsv, encoding="utf-8") as f:
        for line in f:
            parts = line.rstrip("\n").split("\t")
            if len(parts) == 5:
                x, y, w, h = map(int, parts[:4])
                words.append((x, y, w, h, parts[4]))
    return words


def in_col(word, col):
    cx = word[0] + word[2] / 2
    return col[0] <= cx < col[1]


def normalize_pos(text):
    """「동사」「보조동사」 → "동사 · 보조 동사" (품사 이름이 아니면 그대로 → 확인 목록)"""
    names = sorted(((n.replace(" ", ""), n) for n in POS_NAMES), key=lambda x: -len(x[0]))
    parts = [re.sub(r"[^가-힣]", "", t) for t in re.split(r"[」』]", text)]
    found = []
    for t in filter(None, parts):
        # 앞의 뜻 묶음 표시 [ I ] [ II ] 를 OCR 이 '니' '대' 로 읽음 → 끝이 품사 이름이면 그 이름만
        found.append(next((n for key, n in names if t.endswith(key)), t))
    return " · ".join(found)


def variants(crop):
    """어휘 칸 OCR 을 여러 번 (Windows OCR 은 짧은 낱말 하나만 있으면 자주 틀림 → 여러 그림으로 읽고 다수결)"""
    def scale(img, k):
        return img.resize((int(img.width * k), int(img.height * k)), Image.LANCZOS)
    dark = crop.point(lambda v: 0 if v < 180 else 255)
    return {"x1": crop, "x2": scale(crop, 2), "x3": scale(crop, 3), "x4": scale(crop, 4), "b1": dark, "b2": scale(dark, 2)}


VARIANTS = ["x1", "x2", "x3", "x4", "b1", "b2"]


def context_line():
    """줄 OCR 에 붙일 잘 읽히는 줄 = 195쪽 8째 줄 '쪽지' 의 둘째 뜻 (kice_lines.CONTEXT_TEXT)"""
    png = os.path.join(CACHE, "p195.png")
    ys = row_lines(png)
    lines = kice_lines.cell_lines(Image.open(png).convert("RGB"), (COL_MEAN[0], ys[7] + 3, COL_MEAN[1], ys[8] - 3))
    line = lines[1][1]
    return kice_lines.tight(line.resize((line.width * 2, line.height * 2), Image.LANCZOS))


def read_tab(path):
    with open(path, encoding="utf-8") as f:
        return dict(line.rstrip("\n").split("\t", 1) for line in f if "\t" in line)


def main():
    ocr_pages()
    fixes = json.load(open(FIXES, encoding="utf-8")) if os.path.exists(FIXES) else {}
    crops = os.path.join(CACHE, "crops")
    os.makedirs(crops, exist_ok=True)
    os.makedirs(os.path.join(CACHE, "words"), exist_ok=True)
    linedir = os.path.join(CACHE, "lines")
    os.makedirs(linedir, exist_ok=True)
    context = context_line()
    rows, grade = [], 0
    for p in range(FIRST, LAST + 1):
        tsv = os.path.join(CACHE, f"p{p:03d}.tsv")
        png = os.path.join(CACHE, f"p{p:03d}.png")
        words = read_words(tsv)
        page_text = " ".join(w[4] for w in words)
        m = re.search(r"([1-6])학년\s*\(", page_text)
        if m:
            grade = int(m.group(1))
        lines = row_lines(png)
        if len(lines) < 2 or grade == 0:
            continue
        rgb = Image.open(png).convert("RGB")
        im = rgb.convert("L")
        for i in range(len(lines) - 1):
            top, bottom = lines[i], lines[i + 1]
            cell = [w for w in words if top < w[1] + w[3] / 2 < bottom]
            no = "".join(w[4] for w in cell if in_col(w, COL_NO))
            if not any(in_col(w, COL_WORD) or in_col(w, COL_POS) or in_col(w, COL_MEAN) for w in cell):
                continue
            key = f"{p}-{i + 1}"
            crop = im.crop((COL_WORD[0], top + 4, COL_WORD[1], bottom - 4))
            crop.save(os.path.join(CACHE, "words", f"{key}.png"))
            for name, img in variants(crop).items():
                ImageOps.expand(img, border=40, fill=255).save(os.path.join(crops, f"{key}_{name}.png"))
            if rows and rows[-1]["page"] == p:
                rows[-1]["last"] = False
            rows.append({
                "key": key, "page": p, "grade": grade, "no": no, "first": not rows or rows[-1]["page"] != p, "last": True,
                "page_word": "".join(w[4] for w in cell if in_col(w, COL_WORD)),
                "pos": normalize_pos("".join(w[4] for w in cell if in_col(w, COL_POS))),
                "lines": [(key, j, m) for j, m in enumerate(kice_lines.save_variants(
                    kice_lines.cell_lines(rgb, (COL_MEAN[0], top + 3, COL_MEAN[1], bottom - 3)), key, linedir, context))],
            })
    crop_txt = os.path.join(CACHE, "crops.txt")
    if not os.path.exists(crop_txt):
        print("어휘 칸 OCR ...")
        run_ps("ocr_images.ps1", crops, crop_txt)
    line_txt = os.path.join(CACHE, "lines.txt")
    if not os.path.exists(line_txt):
        print("뜻풀이 줄 OCR ...")
        run_ps("ocr_images.ps1", linedir, line_txt)
    line_ocr = read_tab(line_txt)
    crop_ocr = {}
    with open(crop_txt, encoding="utf-8") as f:
        for line in f:
            name, _, text = line.rstrip("\n").partition("\t")
            crop_ocr[name] = text.replace(" ", "")

    # 쪽 끝에서 잘려 다음 쪽으로 이어진 줄 (번호가 앞 줄과 같음) → 뜻을 앞 줄에 붙임
    #   번호는 줄 가운데에 있어 한쪽에만 보임 → 쪽 마지막 줄에 번호가 없으면 다음 쪽 첫 줄과 합침
    for r in rows:
        r["allv"] = [crop_ocr.get(f"{r['key']}_{v}", "") for v in VARIANTS] + [r["page_word"]]
        votes = [v for v in r["allv"] if re.fullmatch(r"[가-힣]+", v)] or [v for v in r["allv"] if v] or [""]
        r["votes"] = votes
        r["word"] = max(set(votes), key=lambda v: (votes.count(v), -r["allv"].index(v)))
    merged = []
    for r in rows:
        prev = merged[-1] if merged else None
        if prev and prev["grade"] == r["grade"] and r["page"] == prev["page"] + 1 and r["first"] and prev["last"] \
                and (not prev["no"] or not r["no"] or prev["no"] == r["no"]) \
                and (prev["word"] == r["word"] or not prev["word"] or not r["word"]):
            prev["lines"] += r["lines"]
            prev["no"] = prev["no"] or r["no"]
            prev["page_word"] = prev["page_word"] or r["page_word"]
            prev["pos"] = prev["pos"] or r["pos"]
            prev["word"] = prev["word"] or r["word"]
            prev["last"] = r["last"]
            continue
        merged.append(r)
    rows = merged

    review, entries = [], []
    counters = {}
    for r in rows:
        allv, votes, word = r["allv"], r["votes"], r["word"]
        fix = fixes.get(r["key"], {})
        word = fix.get("word", word)
        pos = fix.get("pos", r["pos"])
        sens, doubtful = kice_lines.senses(r["lines"], line_ocr, fixes.get("lines"))
        sens = fix.get("senses", sens)
        counters[r["grade"]] = counters.get(r["grade"], 0) + 1
        problems = []
        if not pos or any(x not in POS_NAMES for x in pos.split(" · ")):
            problems.append(f"품사 '{pos}'")
        if not sens:
            problems.append("뜻 없음")
        if not re.fullmatch(r"[가-힣 ]+", word):
            problems.append(f"글자 '{word}'")
        if r["no"] != str(counters[r["grade"]]) and r["no"]:
            problems.append(f"번호 {r['no']} (차례 {counters[r['grade']]})")
        if doubtful and "senses" not in fix:
            problems += [f"뜻 {k}_{j:02d} '{t}'" for k, j, t in doubtful]
        if problems:
            review.append(f"{r['key']}\t{r['grade']}학년 {counters[r['grade']]}\t{word}\t" + " / ".join(problems))
        entries.append({"word": word, "pos": pos, "grade": r["grade"], "no": counters[r["grade"]], "senses": sens, "key": r["key"]})

    with open(os.path.join(CACHE, "review.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(review) + "\n")
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(entries, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"{len(entries)}개 → {OUT}  (학년별 {dict(sorted(counters.items()))}, 확인할 것 {len(review)}개)")
    build_word_hanja.main()  # 뜻이 같은 한자 (hunHanja)


if __name__ == "__main__":
    sys.exit(main())
