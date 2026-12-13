"""KICE 뜻풀이 칸 → 줄 그림 → 여러 그림으로 OCR → 다수결 (build_kice.py 가 씀)

Windows OCR 은 짧은 한 줄을 자주 엉뚱하게 읽음 (책을 읽음 → 大H으 이으).
줄마다 확대 · 굵게 · 흑백 그림을 만들어 읽고, 가장 많이 나온 글 (같으면 더 한글다운 글)을 고름.
파란 글자 (뜻 번호 「1」 [2] [ I ], 참고 표시)는 지우고 읽음 → 줄 맨 앞이 파랗면 새 뜻.
"""
import os
import re

import numpy as np
from PIL import Image, ImageFilter, ImageOps

VARIANTS = ["p2", "pb", "pk", "s2", "x2"]
# 짧은 줄 앞에 잘 읽히는 줄을 붙이면 Windows OCR 이 훨씬 잘 읽음 → 붙인 글은 읽은 뒤 뗌
CONTEXT_TEXT = "어떤 내용의 글을 적은 종이쪽."
GOOD = re.compile(r"[가-힣0-9 .,'‘’“”~·\-()…:;?!/%a-zA-Z²《》〈〉]")


def blue_mask(rgb, grow=0):
    """파란 글자 픽셀 (grow 만큼 넓힘: 흐린 테두리까지 지워야 OCR 이 찌꺼기를 읽지 않음)"""
    a = rgb.astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mask = (b - r > 35) & (b > 110)
    if grow:
        img = Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(grow * 2 + 1))
        mask = np.array(img) > 0
    return mask


def cell_lines(page_rgb, box):
    """칸 → [(새 뜻인가, 줄 그림 L)] (파란 글자는 흰색으로)"""
    cell = np.array(page_rgb.crop(box))
    blue = blue_mask(cell)
    gray = np.array(Image.fromarray(cell).convert("L"))
    dark = (gray < 170) | blue
    rows = dark.sum(1) > 0
    segs, start = [], None
    for y, v in enumerate(list(rows) + [False]):
        if v and start is None:
            start = y
        elif not v and start is not None:
            if y - start > 8:
                segs.append((start, y))
            start = None
    gray[blue_mask(cell, grow=3)] = 255
    out = []
    for s, e in segs:
        black = np.where(((gray[s:e] < 170) & ~blue[s:e]).sum(0) > 0)[0]
        if len(black) == 0:
            continue
        marked = bool(blue[s:e, :black[0]].sum() > 30)  # 검은 글자보다 앞에 파란 번호 → 새 뜻
        line = Image.fromarray(gray).crop((max(0, black[0] - 10), max(0, s - 6), black[-1] + 10, min(gray.shape[0], e + 6)))
        out.append((marked, line))
    return out


def tight(img):
    box = img.point(lambda v: 255 if v < 200 else 0).getbbox()
    return img.crop(box) if box else img


def joined(parts):
    h = max(p.height for p in parts)
    canvas = Image.new("L", (sum(p.width for p in parts) + 40 * (len(parts) - 1), h), 255)
    x = 0
    for p in parts:
        canvas.paste(p, (x, h - p.height))
        x += p.width + 40
    return ImageOps.expand(canvas, border=40, fill=255)


def variants(line, context):
    """context = CONTEXT_TEXT 줄 그림 (2배)"""
    x2 = tight(line.resize((line.width * 2, line.height * 2), Image.LANCZOS))
    bold = x2.filter(ImageFilter.MinFilter(3))
    binary = x2.point(lambda v: 0 if v < 200 else 255)
    return {
        "p2": joined([context, x2]), "pb": joined([context, bold]), "pk": joined([context, binary]),
        "s2": joined([context, x2, context]), "x2": joined([x2]),
    }


def unwrap(name, text):
    """붙인 CONTEXT_TEXT 떼기 (못 찾으면 버림)"""
    if name == "x2":
        return text
    m = re.search(r"종이쪽\.?\s*", text)
    if not m:
        return ""
    text = text[m.end():]
    if name == "s2":
        k = text.rfind("어떤")
        text = text[:k] if k >= 0 else ""
    return text


def quality(text):
    """한글다운 정도 (0~1): 한글 · 숫자 · 문장 부호가 아닌 글자, '-으' '-느' 로 끝나는 조각(받침을 빠뜨린 읽기)이 적을수록 높음"""
    if not text:
        return 0.0
    plain = re.sub(r"\([^()]*\)", "", text)  # 괄호 안 한자 풀이는 셈하지 않음
    if not plain:
        return 1.0
    good = len(GOOD.findall(plain)) / len(plain)
    toks = plain.split()
    broken = sum(1 for t in toks if re.search(r"[으느]$", t) and t != "어느") / max(1, len(toks))
    return good - 0.5 * broken


def clean(text):
    text = re.sub(r"\s+", " ", text).strip()
    text = re.sub(r"^[^가-힣0-9'‘(]+\s*", "", text)          # 지운 파란 번호의 찌꺼기: 」」 · 」- · •
    text = re.sub(r"^-?하\s+(?=[가-힣])", "", text) if text.startswith("-하 ") else text
    text = re.sub(r"^하 (?=[가-힣])", "", text)
    text = re.sub(r"^[가-힣]{1,2} ?- (?=[가-힣])", "", text)  # 「1」 → '기-' 같은 찌꺼기
    for bad, good in (("人l", "시"), ("人h", "사"), ("[데", "떼"), ("oh(", "아("), ("RepubIic", "Republic"), ("도세島", "도서(島"), ("0.6~11기압", "0.6~1.1기압")):
        text = text.replace(bad, good)  # 자주 틀리는 글자
    text = re.sub(r"(?<=[가-힣])!(?=[가-힣]| [가-힣])", "", text)  # 셋!째 · 성립된! 고조선
    text = text.replace("•", "·").replace("(,", "(")
    text = re.sub(r"\s+([.,])", r"\1", text)
    text = re.sub(r"(?<=[가-힣])(?:01|이|0l|다이) +'", lambda m: "다'" if m.group(0).startswith("다이") else "'", text) \
        if re.search(r"'[^']*(?:01|이|0l) +'", text) else text   # '자식01 '→'자식이 ' 로 읽힘
    # '서다01[1]「2」' → '서다' (동음이의어 번호 뒤 따옴표까지는 파란 번호 찌꺼기)
    text = re.sub(r"'([가-힣]+)0[1-9][^'가-힣]{0,14}'", r"'\1'", text)
    text = re.sub(r"'([가-힣]+)0[1-9][^'가-힣]{0,14}$", r"'\1'", text)
    text = re.sub(r"(?<=[가-힣])0[1-9](?=\W|$)", "", text)  # 자식01 → 자식 (사전 동음이의어 번호)
    # 따옴표 안쪽 빈칸 (지운 파란 번호 자리): 홀수 번째 = 여는 따옴표, 짝수 번째 = 닫는 따옴표
    text = re.sub(r"[‘’`]", "'", text)
    # 따옴표 안 낱말 뒤 찌꺼기 (지운 파란 번호 테두리): '바꾸이다 내」' → '바꾸이다'
    text = re.sub(r"'([가-힣]+(?: [가-힣]+)*?[?!.]?)(?:0[1-9])?[^가-힣'?!.]{0,6}(?: [^가-힣'?!. ]{1,3})?\s*'", r"'\1'", text)
    # 한자와 로마자가 섞인 괄호 = 잘못 읽은 한자 (예: (JiI.豊樂)) → 뺌
    text = re.sub(r"\s?\([^()]*[A-Za-z][^()]*[一-鿿][^()]*\)|\s?\([^()]*[一-鿿][^()]*[A-Za-z][^()]*\)", "", text)
    parts = text.split("'")
    if len(parts) % 2 == 1:
        text = "".join(p if i == 0 else ("'" + (p.lstrip() if i % 2 else p)) for i, p in enumerate(parts))
        text = re.sub(r"\s+'(?=[가-힣.,]|$)", lambda m: "'" if text[:m.start()].count("'") % 2 else m.group(0), text)
    return text


def vote(texts):
    """여러 OCR 결과 → (고른 글, 한글다운 정도)"""
    texts = [clean(t) for t in texts if t and t.strip()]
    if not texts:
        return "", 0.0
    norm = lambda t: t.replace(" ", "").rstrip(".")
    counts = {}
    for t in texts:
        counts.setdefault(norm(t), []).append(t)
    # 한글다운 글이 하나라도 있으면 그중에서 다수결 (틀린 읽기가 더 많을 때가 있음)
    best = max(counts.values(), key=lambda ts: (max(quality(t) for t in ts) >= 0.95, len(ts), max(quality(t) for t in ts)))
    pick = max(best, key=lambda t: (quality(t), t.endswith("."), t.count(" ")))
    return pick, quality(pick)


def save_variants(lines, key, folder, context):
    """줄 그림들을 folder/{key}_{줄}_{모양}.png 로 → [새 뜻인가]"""
    marks = []
    for j, (marked, line) in enumerate(lines):
        marks.append(marked)
        for name, img in variants(line, context).items():
            img.save(os.path.join(folder, f"{key}_{j:02d}_{name}.png"))
    return marks


WRAPPED = re.compile(r"0[1-9]|(으로써|으로|로써|로|을|를|은|는|이|가|에서|에게|에|의|와|과|도|만)(?=[\s.,]|$)")


def senses(lines, ocr, fixes=None):
    """[(칸 key, 줄 번호, 새 뜻인가)] + 줄 OCR → 뜻 목록, 의심스러운 줄 [(key, 줄, 글)].
    fixes = {"쪽-줄_줄번호": 고친 글} (그림을 보고 고친 줄, '+' 로 시작하면 앞 줄에 띄우지 않고 붙임)"""
    result, doubtful = [], []
    for key, j, marked in lines:
        name = f"{key}_{j:02d}"
        if fixes and name in fixes:
            text, q = fixes[name], 1.0
        else:
            text, q = vote([unwrap(v, ocr.get(f"{name}_{v}", "")) for v in VARIANTS])
        if q < 0.95:
            doubtful.append((key, j, text))
        if not text:
            continue
        if result and not marked:
            # 낱말 가운데에서 줄이 바뀐 것 (… 양식 / 으로) → 띄우지 않고 붙임
            glue = text.startswith("+") or WRAPPED.match(text)
            result[-1] += text.lstrip("+") if glue else " " + text
        else:
            result.append(text.lstrip("+"))
    return [clean(x) for x in result], doubtful
