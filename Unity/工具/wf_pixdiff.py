#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_pixdiff.py - 同分辨率稳定截图逐像素对拍（差异热图 / mask / 可选 SSIM）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_pixdiff.py diff <oracle.png> <replica.png> \
      --out-dir <dir> [--mask mask.json] [--ignore "x,y,w,h;x2,y2,w2,h2"] [--tol 8] [--ssim]
  python -I -X utf8 D:/4/Unity/工具/wf_pixdiff.py selftest

口径：
  * 只接受同尺寸；不同尺寸明确报错（不自动缩略/对齐）。
  * 两图转 RGBA；双方 alpha 全 255 时按 RGB 比较，否则按 RGBA（含 alpha 通道）比较。
  * 每像素每通道 abs(o-r)；mean_abs_diff / rmse / max_diff 单位 0..255；RGB 按 0.299/0.587/0.114 转灰度做 SSIM。
  * --tol（默认 8）：某像素任一比较通道绝对差 > tol 记为一个超阈像素；over_threshold_pixels==0 判 EQUAL。
    阈值内微差不是 0 色差，mean/rmse/max 仍如实报告。PSNR 在 rmse==0 时为无穷（JSON null + psnr_infinite=true）。
  * mask.json: {"ignore_rects":[[left,top,width,height],...]} 像素坐标；越界自动裁剪。--ignore 用
    "x,y,w,h"；多矩形用分号分隔（也接受同一串 8/12… 个整数按 4 个一组）。mask 与 CLI 合并。
  * 热图 heatmap.png：暗化 replica 底图；差异越大越红（强度 sqrt(clamp(max|diff|/tol))，tol=0 时按最大差归一），
    被忽略矩形染暗蓝且不参与任何指标。SSIM 用本地 7x7 均匀窗口（积分图）；无 numpy 时用纯 Python 降采样兜底。
  * 输出：<out-dir>/heatmap.png、diff.json、report.md。默认生成报告即退出 0（即使 DIFF）；--fail-on-diff 时 DIFF 退出 1。
"""
from __future__ import annotations

import argparse
import datetime as _dt
import json
import math
import os
import sys
import tempfile

try:
    from PIL import Image, ImageChops, ImageDraw, ImageStat, ImageFilter
except Exception as _e:  # pragma: no cover
    Image = None
    _PIL_IMPORT_ERROR = _e

try:
    import numpy as _np
except Exception:  # pragma: no cover - 环境无 numpy 时走纯 PIL/Python
    _np = None

SCHEMA = "wf-pixdiff/1"
DEFAULT_TOL = 8.0
DEFAULT_GRID = 32
DEFAULT_TOP = 10
DEFAULT_SSIM_WINDOW = 7


class PixDiffError(ValueError):
    pass


def _need_pil():
    if Image is None:
        raise PixDiffError("需要 Pillow（PIL）: %s" % _PIL_IMPORT_ERROR)


def utc_now():
    return _dt.datetime.now(_dt.timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z")


def write_json(path, obj):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=2, allow_nan=False)
        f.write("\n")


def is_num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


# ------------------------------------------------------------------ 输入/坐标
def load_rgba(path):
    _need_pil()
    if not os.path.isfile(path):
        raise PixDiffError("图片不存在: %s" % path)
    try:
        with Image.open(path) as im:
            im.load()
            return im.convert("RGBA")
    except Exception as e:
        raise PixDiffError("图片读取失败 %s: %s" % (path, e))


def choose_channels(rgba_o, rgba_r):
    """双方都不含透明像素 -> RGB（3 通道）；否则 RGBA（4 通道，原始 alpha 参与差）。"""
    for im in (rgba_o, rgba_r):
        try:
            lo, hi = im.getchannel("A").getextrema()
        except Exception:
            return "RGBA"
        if lo != 255 or hi != 255:
            return "RGBA"
    return "RGB"


def _rect_int_list(v, where):
    if not isinstance(v, (list, tuple)) or len(v) != 4 or not all(is_num(x) for x in v):
        raise PixDiffError("%s 必须是 [x,y,w,h] 数值，实为 %r" % (where, v))
    out = []
    for x in v:
        if float(x) != int(x):
            raise PixDiffError("%s 必须是整数像素，实为 %r" % (where, v))
        out.append(int(x))
    return out


def normalize_rects(rects, width, height):
    """校验/裁剪 ignore 矩形；非法负宽高报错。返回 [x,y,w,h] 裁剪后列表。"""
    out = []
    for i, r in enumerate(rects or []):
        x, y, rw, rh = _rect_int_list(r, "ignore_rects[%d]" % i)
        if rw < 0 or rh < 0:
            raise PixDiffError("ignore_rects[%d] 宽高不能为负: %r" % (i, r))
        if rw == 0 or rh == 0:
            continue
        x0, y0 = max(0, x), max(0, y)
        x1, y1 = min(width, x + rw), min(height, y + rh)
        if x1 > x0 and y1 > y0:
            out.append([x0, y0, x1 - x0, y1 - y0])
    return out


def load_mask_rects(path):
    if not path:
        return []
    if not os.path.isfile(path):
        raise PixDiffError("mask 文件不存在: %s" % path)
    try:
        with open(path, "r", encoding="utf-8") as f:
            obj = json.load(f)
    except Exception as e:
        raise PixDiffError("mask JSON 解析失败 %s: %s" % (path, e))
    if not isinstance(obj, dict) or "ignore_rects" not in obj:
        raise PixDiffError('mask JSON 须为 {"ignore_rects":[[x,y,w,h],...]}')
    rects = obj["ignore_rects"]
    if not isinstance(rects, list):
        raise PixDiffError("mask.ignore_rects 必须是数组")
    out = []
    for i, r in enumerate(rects):
        out.append(_rect_int_list(r, "mask.ignore_rects[%d]" % i))
    return out


def parse_ignore_values(values):
    """--ignore 可重复；每个字符串支持 'x,y,w,h'、分号分隔多矩形、或 4 的倍数的整数串、或 JSON 数组。"""
    out = []
    for raw in values or []:
        s = str(raw).strip()
        if not s:
            continue
        if s.startswith("["):
            try:
                arr = json.loads(s)
            except Exception as e:
                raise PixDiffError("--ignore JSON 解析失败: %s" % e)
            if arr and all(is_num(x) for x in arr):
                arr = [arr]
            for i, r in enumerate(arr):
                out.append(_rect_int_list(r, "--ignore[%d]" % i))
            continue
        for part in s.split(";"):
            part = part.strip()
            if not part:
                continue
            toks = [t for t in part.replace(",", " ").split() if t]
            vals = []
            for t in toks:
                try:
                    iv = int(t, 0)
                except ValueError:
                    raise PixDiffError("--ignore 含非整数 %r（期望 x,y,w,h）" % t)
                vals.append(iv)
            if not vals or len(vals) % 4 != 0:
                raise PixDiffError("--ignore %r 整数个数 %d 不是 4 的倍数（每个矩形 x,y,w,h）" % (raw, len(vals)))
            for i in range(0, len(vals), 4):
                out.append(vals[i:i + 4])
    return out


# ------------------------------------------------------------------ 指标（numpy / 纯 PIL 两套实现）
def _final_metrics(total_sum, total_sq, max_diff, over, anydiff, n_eval, channels, total, ignored, tol):
    if n_eval <= 0:
        raise PixDiffError("mask 覆盖了全部像素，没有可比较区域")
    denom = n_eval * channels
    mean = total_sum / denom
    mse = total_sq / denom
    rmse = math.sqrt(mse)
    psnr = None if rmse <= 0.0 else 20.0 * math.log10(255.0 / rmse)
    return {
        "evaluated_pixels": int(n_eval), "ignored_pixels": int(ignored), "total_pixels": int(total), "channels": int(channels),
        "mean_abs_diff": float(mean), "rmse": float(rmse), "max_diff": int(max_diff),
        "over_threshold_pixels": int(over), "over_threshold_ratio": float(over) / float(n_eval) if n_eval else None,
        "any_diff_pixels": int(anydiff),
        "psnr_db": psnr, "psnr_infinite": psnr is None, "tolerance": float(tol),
    }


def compute_metrics_numpy(rgba_o, rgba_r, mode, norm_rects, tol):
    w, h = rgba_o.size
    a = _np.asarray(rgba_o.convert(mode), dtype=_np.int16)
    b = _np.asarray(rgba_r.convert(mode), dtype=_np.int16)
    diff = _np.abs(a - b).astype(_np.int16)
    mask = _np.ones((h, w), dtype=bool)
    for x, y, rw, rh in norm_rects:
        mask[y:y + rh, x:x + rw] = False
    n_eval = int(_np.count_nonzero(mask))
    if n_eval <= 0:
        raise PixDiffError("mask 覆盖了全部像素，没有可比较区域")
    channels = 3 if mode == "RGB" else 4
    de = diff[mask]
    total_sum = int(de.sum(dtype=_np.int64))
    total_sq = int((de.astype(_np.int64) ** 2).sum())
    max_diff = int(de.max())
    maxchan = diff.max(axis=2)
    over = int(_np.count_nonzero(mask & (maxchan > float(tol))))
    anydiff = int(_np.count_nonzero(mask & (maxchan > 0)))
    metrics = _final_metrics(total_sum, total_sq, max_diff, over, anydiff, n_eval, channels, w * h, w * h - n_eval, tol)
    return metrics, diff, mask


def _pil_threshold_band(band, tol):
    lut = [255 if v > tol else 0 for v in range(256)]
    return band.point(lut)


def compute_metrics_pillow(rgba_o, rgba_r, mode, norm_rects, tol):
    """无 numpy 的纯 Pillow/ImageStat 实现（与 numpy 路径同口径）。"""
    a = rgba_o.convert(mode)
    b = rgba_r.convert(mode)
    w, h = a.size
    diff_img = ImageChops.difference(a, b)
    bands = diff_img.split()
    mask = Image.new("L", (w, h), 255)
    drw = ImageDraw.Draw(mask)
    for x, y, rw, rh in norm_rects:
        drw.rectangle([x, y, x + rw - 1, y + rh - 1], fill=0)
    hist = mask.histogram()
    n_eval = int(hist[255])
    if n_eval <= 0:
        raise PixDiffError("mask 覆盖了全部像素，没有可比较区域")
    zero = Image.new("L", (w, h), 0)
    total_sum = 0
    total_sq = 0.0
    max_diff = 0
    maxchan = None
    anychan = None
    for band in bands:
        masked = Image.composite(band, zero, mask)
        st = ImageStat.Stat(masked)
        total_sum += int(round(st.sum[0]))
        total_sq += float(st.sum2[0])
        max_diff = max(max_diff, int(st.extrema[0][1]))
        thr = _pil_threshold_band(band, tol)
        maxchan = thr if maxchan is None else ImageChops.lighter(maxchan, thr)
        anyb = _pil_threshold_band(band, 0)
        anychan = anyb if anychan is None else ImageChops.lighter(anychan, anyb)
    over = int(Image.composite(maxchan, zero, mask).histogram()[255])
    anydiff = int(Image.composite(anychan, zero, mask).histogram()[255])
    metrics = _final_metrics(total_sum, total_sq, max_diff, over, anydiff, n_eval, len(bands), w * h, w * h - n_eval, tol)
    return metrics, diff_img, mask


def compute_metrics(rgba_o, rgba_r, mode, norm_rects, tol, backend="auto"):
    use_np = (_np is not None) if backend == "auto" else (backend == "numpy")
    if use_np:
        if _np is None:
            raise PixDiffError("backend=numpy 需要 numpy")
        return compute_metrics_numpy(rgba_o, rgba_r, mode, norm_rects, tol)
    return compute_metrics_pillow(rgba_o, rgba_r, mode, norm_rects, tol)


# ------------------------------------------------------------------ SSIM
def _clip01(v):
    return 0.0 if v < 0.0 else (1.0 if v > 1.0 else v)


def ssim_numpy(rgba_o, rgba_r, norm_rects, window=DEFAULT_SSIM_WINDOW):
    """灰度 7x7 均匀窗口局部 SSIM（积分图 O(N)）；mask 外的窗口中心不参与平均。"""
    if _np is None:
        raise PixDiffError("numpy SSIM 不可用")
    w, h = rgba_o.size

    # 与纯 Pillow/Python 兜底完全同口径：先合成白底 -> PIL 转 L（整数灰度），再转 float64 做积分图。
    # 这样两套后端的 SSIM 数值一致，不会因灰度量化方式不同而漂移。
    bg = Image.new("RGBA", (w, h), (255, 255, 255, 255))

    def gray(im):
        return _np.asarray(Image.alpha_composite(bg, im).convert("RGB").convert("L"), dtype=_np.float64)

    x = gray(rgba_o)
    y = gray(rgba_r)
    win = int(window)
    if win < 3:
        raise PixDiffError("SSIM window 必须 >=3")
    if win % 2 == 0:
        win -= 1
    if win > min(h, w):
        win = min(h, w) if min(h, w) % 2 == 1 else min(h, w) - 1
    if win < 3:
        raise PixDiffError("图像太小，无法做 SSIM 窗口（需 >=3x3）")

    def box_mean(xx):
        ii = _np.zeros((h + 1, w + 1), dtype=_np.float64)
        ii[1:, 1:] = _np.cumsum(_np.cumsum(xx, axis=0), axis=1)
        s = ii[win:, win:] - ii[:-win, win:] - ii[win:, :-win] + ii[:-win, :-win]
        return s / float(win * win)

    mu1 = box_mean(x)
    mu2 = box_mean(y)
    v1 = _np.maximum(box_mean(x * x) - mu1 * mu1, 0.0)
    v2 = _np.maximum(box_mean(y * y) - mu2 * mu2, 0.0)
    cov = box_mean(x * y) - mu1 * mu2
    c1 = (0.01 * 255.0) ** 2
    c2 = (0.03 * 255.0) ** 2
    smap = ((2.0 * mu1 * mu2 + c1) * (2.0 * cov + c2)) / ((mu1 * mu1 + mu2 * mu2 + c1) * (v1 + v2 + c2))
    mask = _np.ones((h, w), dtype=bool)
    for rx, ry, rw, rh in norm_rects:
        mask[ry:ry + rh, rx:rx + rw] = False
    half = win // 2
    centers = mask[half:h - half, half:w - half]
    # mask 口径：窗口覆盖的任一像素落在 ignore 内，则该窗口不计入 SSIM（避免边界漏入被忽略差异）
    bad_in_window = box_mean((~mask).astype(_np.float64)) > 1e-12
    centers = centers & (~bad_in_window)
    n_eval = int(_np.count_nonzero(centers))
    if n_eval <= 0:
        return {"value": None, "window": win, "backend": "numpy-box", "evaluated_centers": 0,
                "source_size": [w, h], "downscaled_to": None, "note": "no evaluated window centers"}
    val = float(smap[centers].mean())
    return {"value": _clip01(val) if val <= 1.0 else val, "window": win, "backend": "numpy-box",
            "evaluated_centers": n_eval, "source_size": [w, h], "downscaled_to": None}


def ssim_pure_python(rgba_o, rgba_r, norm_rects, window=DEFAULT_SSIM_WINDOW, max_dim=384):
    """无 numpy 兜底：Pillow 合成白底灰度（大图缩到 <=384），纯 Python 积分图 7x7 局部 SSIM。"""
    w0, h0 = rgba_o.size
    bg = Image.new("RGBA", (w0, h0), (255, 255, 255, 255))
    go = Image.alpha_composite(bg, rgba_o).convert("RGB").convert("L")
    gr = Image.alpha_composite(bg, rgba_r).convert("RGB").convert("L")
    mask_im = Image.new("L", (w0, h0), 255)
    drw = ImageDraw.Draw(mask_im)
    for rx, ry, rw, rh in norm_rects:
        drw.rectangle([rx, ry, rx + rw - 1, ry + rh - 1], fill=0)
    downscaled = None
    if max(w0, h0) > max_dim:
        sc = float(max_dim) / float(max(w0, h0))
        nw, nh = max(3, int(round(w0 * sc))), max(3, int(round(h0 * sc)))
        go = go.resize((nw, nh), Image.Resampling.BILINEAR)
        gr = gr.resize((nw, nh), Image.Resampling.BILINEAR)
        mask_im = mask_im.resize((nw, nh), Image.Resampling.NEAREST)
        downscaled = [nw, nh]
    w, h = go.size
    win = int(window)
    if win < 3:
        raise PixDiffError("SSIM window 必须 >=3")
    if win % 2 == 0:
        win -= 1
    if win > min(h, w):
        win = min(h, w) if min(h, w) % 2 == 1 else min(h, w) - 1
    if win < 3:
        raise PixDiffError("图像太小，无法做 SSIM 窗口（需 >=3x3）")
    xs = list(go.tobytes())
    ys = list(gr.tobytes())
    # 仅保留「整个 win×win 窗口都在 mask 外」的中心（与 numpy 路径同口径）
    safe_im = mask_im.filter(ImageFilter.MinFilter(win))
    mm = list(safe_im.tobytes())
    stride = w + 1
    size = (h + 1) * stride
    p1 = [0] * size
    p2 = [0] * size
    q1 = [0] * size
    q2 = [0] * size
    pq = [0] * size
    for r in range(h):
        ax = ay = axx = ayy = axy = 0
        base = r * w
        cur = (r + 1) * stride
        prev = r * stride
        for c in range(w):
            xv = xs[base + c]
            yv = ys[base + c]
            ax += xv
            ay += yv
            axx += xv * xv
            ayy += yv * yv
            axy += xv * yv
            p1[cur + c + 1] = p1[prev + c + 1] + ax
            q1[cur + c + 1] = q1[prev + c + 1] + ay
            p2[cur + c + 1] = p2[prev + c + 1] + axx
            q2[cur + c + 1] = q2[prev + c + 1] + ayy
            pq[cur + c + 1] = pq[prev + c + 1] + axy
    n = win * win
    c1 = (0.01 * 255.0) ** 2
    c2 = (0.03 * 255.0) ** 2
    half = win // 2
    total = 0.0
    cnt = 0
    last = w - win + 1
    lasty = h - win + 1
    for i in range(lasty):
        br = (i + win) * stride
        tr = i * stride
        mc = (i + half) * w + half
        for j in range(last):
            if mm[mc + j] == 0:
                continue
            a = br + j + win
            b = tr + j + win
            c = br + j
            d = tr + j
            sx = p1[a] - p1[b] - p1[c] + p1[d]
            sy = q1[a] - q1[b] - q1[c] + q1[d]
            mux = sx / n
            muy = sy / n
            sxx = (p2[a] - p2[b] - p2[c] + p2[d]) / n - mux * mux
            syy = (q2[a] - q2[b] - q2[c] + q2[d]) / n - muy * muy
            sxy = (pq[a] - pq[b] - pq[c] + pq[d]) / n - mux * muy
            if sxx < 0.0:
                sxx = 0.0
            if syy < 0.0:
                syy = 0.0
            val = ((2.0 * mux * muy + c1) * (2.0 * sxy + c2)) / ((mux * mux + muy * muy + c1) * (sxx + syy + c2))
            total += val
            cnt += 1
    if cnt == 0:
        return {"value": None, "window": win, "backend": "pure-python-box", "evaluated_centers": 0,
                "source_size": [w0, h0], "downscaled_to": downscaled, "note": "no evaluated window centers"}
    val = total / cnt
    return {"value": _clip01(val) if val <= 1.0 else val, "window": win, "backend": "pure-python-box",
            "evaluated_centers": cnt, "source_size": [w0, h0], "downscaled_to": downscaled}


def compute_ssim(rgba_o, rgba_r, norm_rects, window=DEFAULT_SSIM_WINDOW, backend="auto"):
    use_np = (_np is not None) if backend == "auto" else (backend == "numpy")
    if use_np:
        return ssim_numpy(rgba_o, rgba_r, norm_rects, window)
    return ssim_pure_python(rgba_o, rgba_r, norm_rects, window)


# ------------------------------------------------------------------ 热图 / top 矩形
def _heat_intensity_lut(scale):
    return [min(255, int(round(math.sqrt(max(0.0, v) / scale) * 255.0))) for v in range(256)]


def make_heatmap(rgba_o, rgba_r, mode, norm_rects, tol, metrics, out_path, diff_obj=None, backend="auto"):
    """暗化复刻底图 + 红热差异 + 忽略区域暗蓝；不写任何游戏数据。"""
    w, h = rgba_r.size
    bg = Image.new("RGBA", (w, h), (255, 255, 255, 255))
    base = Image.alpha_composite(bg, rgba_r).convert("RGB")
    dim = base.point(lambda v: int(v * 0.30))
    mask = Image.new("L", (w, h), 255)
    drw = ImageDraw.Draw(mask)
    for x, y, rw, rh in norm_rects:
        drw.rectangle([x, y, x + rw - 1, y + rh - 1], fill=0)
    ignored_mask = ImageChops.invert(mask)
    blue = Image.new("RGB", (w, h), (20, 35, 70))
    dim = Image.composite(blue, dim, ignored_mask)
    use_np = (_np is not None) if backend == "auto" else (backend == "numpy")
    if use_np:
        if diff_obj is None:
            a = _np.asarray(rgba_o.convert(mode), dtype=_np.int16)
            b = _np.asarray(rgba_r.convert(mode), dtype=_np.int16)
            diff_obj = _np.abs(a - b).astype(_np.int16)
        m = diff_obj.max(axis=2).astype(_np.int32)
        mm = mask_to_bool(norm_rects, w, h)
        m[~mm] = 0
        scale = float(tol) if tol > 0 else float(max(1, int(m.max()) if m.size else 1))
        try:
            lut = _np.array(_heat_intensity_lut(scale), dtype=_np.int32)
            inten_u8 = lut[_np.clip(m, 0, 255)].astype(_np.uint8)
            inten = Image.fromarray(inten_u8, mode="L")
        except Exception:
            inten = Image.new("L", (w, h), 0)
    else:
        if diff_obj is None:
            diff_obj = ImageChops.difference(rgba_o.convert(mode), rgba_r.convert(mode))
        bands = diff_obj.split()
        mband = bands[0]
        for b in bands[1:]:
            mband = ImageChops.lighter(mband, b)
        zero = Image.new("L", (w, h), 0)
        mband = Image.composite(mband, zero, mask)
        mx = mband.getextrema()[1]
        scale = float(tol) if tol > 0 else float(max(1, int(mx)))
        inten = mband.point(_heat_intensity_lut(scale))
    red = Image.new("RGB", (w, h), (255, 40, 40))
    out = Image.composite(red, dim, inten)
    out.save(out_path, format="PNG")
    return out


def mask_to_bool(norm_rects, width, height):
    if _np is None:
        return None
    mask = _np.ones((height, width), dtype=bool)
    for x, y, rw, rh in norm_rects:
        mask[y:y + rh, x:x + rw] = False
    return mask


def top_diff_rects_numpy(diff_np, eval_mask, tol, grid=DEFAULT_GRID, top=DEFAULT_TOP):
    """在固定 grid 像素瓦片上聚合，返回按差异总量排序的 top 差异矩形（简单 grid 法）。"""
    h, w = eval_mask.shape
    grid = max(1, int(grid))
    maxchan = diff_np.max(axis=2)
    rows = []
    for y0 in range(0, h, grid):
        y1 = min(h, y0 + grid)
        for x0 in range(0, w, grid):
            x1 = min(w, x0 + grid)
            ev = eval_mask[y0:y1, x0:x1]
            n = int(_np.count_nonzero(ev))
            if n <= 0:
                continue
            m = maxchan[y0:y1, x0:x1][ev]
            s = int(m.sum(dtype=_np.int64))
            if s <= 0:
                continue
            over = int(_np.count_nonzero(m > float(tol)))
            rows.append({"rect": [x0, y0, x1 - x0, y1 - y0], "sum_max_channel_diff": s,
                         "sum_abs_diff_all_channels": int(diff_np[y0:y1, x0:x1][ev].sum(dtype=_np.int64)),
                         "mean_abs_diff": float(diff_np[y0:y1, x0:x1][ev].mean()),
                         "max_diff": int(m.max()), "over_threshold_pixels": over,
                         "evaluated_pixels": n, "over_threshold_ratio": float(over) / float(n)})
    rows.sort(key=lambda r: (-r["sum_max_channel_diff"], -r["over_threshold_pixels"], -r["max_diff"], r["rect"][1], r["rect"][0]))
    return rows[:max(0, int(top))]


# ------------------------------------------------------------------ Markdown
def _fmt_num(v, nd=6):
    if v is None:
        return "—"
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, int):
        return str(v)
    return ("%%.%dg" % nd) % v


def render_markdown(res):
    L = []
    add = L.append
    m = res["metrics"]
    add("# 截图像素对拍报告 · %s" % res["verdict"])
    add("")
    add("- 生成：%s；schema %s" % (res["generated_utc"], res["schema"]))
    add("- oracle：`%s` (%dx%d)" % (res["oracle"]["path"], res["oracle"]["width"], res["oracle"]["height"]))
    add("- replica：`%s` (%dx%d)" % (res["replica"]["path"], res["replica"]["width"], res["replica"]["height"]))
    add("- 比较通道：%s；每通道阈 tol=%s（任一通道 |差|>tol 记超阈像素）；判定 **%s**" % (
        res["channels"], _fmt_num(res["tolerance"]), res["verdict"]))
    add("")
    add("## 指标（mask 外）")
    add("")
    add("| 指标 | 值 | 说明 |")
    add("| --- | ---: | --- |")
    psnr = "inf（两图逐通道完全一致）" if m["psnr_infinite"] else "%.4f dB" % m["psnr_db"]
    rows = [
        ("mean_abs_diff", _fmt_num(m["mean_abs_diff"], 8), "平均绝对色差（每通道每评估像素，0..255）"),
        ("rmse", _fmt_num(m["rmse"], 8), "均方根误差（0..255）"),
        ("max_diff", str(m["max_diff"]), "最大单通道绝对差"),
        ("over_threshold_pixels", str(m["over_threshold_pixels"]), "任一通道绝对差大于 %s 的像素数" % _fmt_num(res["tolerance"])),
        ("over_threshold_ratio", "%.6f%%" % (m["over_threshold_ratio"] * 100.0), "超阈像素 / 评估像素"),
        ("any_diff_pixels", str(m["any_diff_pixels"]), "任一通道存在非零差的像素数（不受 tol 影响）"),
        ("psnr_db", psnr, "PSNR；rmse=0 时为无穷，JSON psnr_db=null + psnr_infinite=true"),
        ("evaluated_pixels", str(m["evaluated_pixels"]), "mask 外参与统计的像素"),
        ("ignored_pixels", str(m["ignored_pixels"]), "ignore 矩形并集覆盖的像素"),
        ("total_pixels", str(m["total_pixels"]), "整图尺寸 w*h"),
    ]
    for a, b, c in rows:
        add("| %s | %s | %s |" % (a, b, c))
    add("")
    add("## mask / ignore")
    add("")
    if res["mask"]["ignore_rects_clipped"]:
        add("裁剪后的忽略矩形（left, top, width, height）：")
        add("")
        for r in res["mask"]["ignore_rects_clipped"]:
            add("- `[%d, %d, %d, %d]`" % tuple(r))
    else:
        add("无忽略区域。")
    add("")
    if res["mask"].get("file"):
        add("- mask 文件：`%s`（输入 %d 个矩形）" % (res["mask"]["file"], len(res["mask"].get("input_file_rects", []))))
    if res["mask"].get("cli_rects"):
        add("- CLI --ignore：%s" % json.dumps(res["mask"]["cli_rects"], ensure_ascii=False))
    add("")
    add("## SSIM")
    add("")
    if res.get("ssim") is None:
        add("未请求（加 `--ssim` 计算）。")
    else:
        s = res["ssim"]
        add("- 值：**%s**；backend=`%s`；window=%s；评估窗口数=%s；图尺寸=%s；降采样至=%s" % (
            _fmt_num(s.get("value"), 8), s.get("backend"), s.get("window"), s.get("evaluated_centers"),
            s.get("source_size"), s.get("downscaled_to") if s.get("downscaled_to") else "无（原分辨率）"))
        if s.get("note"):
            add("- 备注：%s" % s["note"])
        add("- 口径：RGB 按 0.299/0.587/0.114 转灰度（非不透明先合成白底）；本地均匀窗口均值/方差/协方差；仅窗口全部像素都在 mask 外才计入平均（不跨入忽略区）。1.0=局部结构一致。")
    add("")
    add("## Top 差异矩形（固定 %dpx 瓦片聚合）" % res.get("grid", DEFAULT_GRID))
    add("")
    tr = res.get("top_diff_rects") or []
    if not tr:
        add("无差异瓦片。" if res.get("top_diff_rects_available", True) else "当前无 numpy，未计算 top 瓦片（纯 PIL 兜底只出指标/热图）。")
    else:
        add("| # | rect [x,y,w,h] | 最大单通道差之和 | 平均绝对差 | 最大单通道差 | 超阈像素 | 评估像素 | 超阈占比 |")
        add("| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |")
        for i, r in enumerate(tr, 1):
            add("| %d | `%s` | %d | %.6g | %d | %d | %d | %.2f%% |" % (
                i, r["rect"], r["sum_max_channel_diff"], r["mean_abs_diff"], r["max_diff"],
                r["over_threshold_pixels"], r["evaluated_pixels"], r["over_threshold_ratio"] * 100.0))
    add("")
    add("## 产物")
    add("")
    add("- 热图：`%s`（暗化 replica 底图；红亮=有差异，sqrt(|Δ|/tol) 饱和；忽略区暗蓝）" % res["artifacts"]["heatmap"])
    add("- 机器结果：`%s`" % res["artifacts"]["json"])
    add("")
    add("注：像素差只定位与佐证，不等价于设计参数一致；先看热区，再回探针查该节点具体属性。")
    add("")
    return "\n".join(L)


# ------------------------------------------------------------------ 主流程
def diff_images(oracle_path, replica_path, out_dir, mask_path=None, ignore_values=None,
                tol=DEFAULT_TOL, want_ssim=False, grid=DEFAULT_GRID, top=DEFAULT_TOP,
                window=DEFAULT_SSIM_WINDOW, backend="auto", fail_on_diff=False):
    _need_pil()
    if not is_num(tol) or tol < 0:
        raise PixDiffError("--tol 必须是非负数值")
    rgba_o = load_rgba(oracle_path)
    rgba_r = load_rgba(replica_path)
    if rgba_o.size != rgba_r.size:
        raise PixDiffError("分辨率不一致，拒绝比较：oracle=%dx%d replica=%dx%d（不自动缩略/对齐，请用同尺寸同场景截图）" % (
            rgba_o.size[0], rgba_o.size[1], rgba_r.size[0], rgba_r.size[1]))
    w, h = rgba_o.size
    file_rects = load_mask_rects(mask_path)
    cli_rects = parse_ignore_values(ignore_values)
    norm = normalize_rects(file_rects + cli_rects, w, h)
    mode = choose_channels(rgba_o, rgba_r)
    use_np = (_np is not None) if backend == "auto" else (backend == "numpy")
    metrics, diff_obj, _mask_pil = compute_metrics(rgba_o, rgba_r, mode, norm, float(tol), backend="numpy" if use_np else "pil")
    os.makedirs(out_dir, exist_ok=True)
    out_abs = os.path.abspath(out_dir)
    heat_path = os.path.join(out_abs, "heatmap.png")
    make_heatmap(rgba_o, rgba_r, mode, norm, float(tol), metrics, heat_path, diff_obj=diff_obj, backend="numpy" if use_np else "pil")
    ssim_res = None
    if want_ssim:
        ssim_res = compute_ssim(rgba_o, rgba_r, norm, window=window, backend="numpy" if use_np else "pil")
    top_rects = []
    top_available = bool(use_np and _np is not None)
    if top_available:
        eval_mask = mask_to_bool(norm, w, h)
        top_rects = top_diff_rects_numpy(diff_obj, eval_mask, float(tol), grid=grid, top=top)
    passed = metrics["over_threshold_pixels"] == 0
    result = {
        "schema": SCHEMA, "generated_utc": utc_now(), "verdict": "EQUAL" if passed else "DIFF", "pass": passed,
        "oracle": {"path": os.path.abspath(oracle_path), "width": w, "height": h},
        "replica": {"path": os.path.abspath(replica_path), "width": w, "height": h},
        "channels": mode, "tolerance": float(tol),
        "metrics": metrics,
        "mask": {"file": os.path.abspath(mask_path) if mask_path else None, "input_file_rects": file_rects,
                 "cli_rects": cli_rects, "ignore_rects_clipped": norm},
        "ssim": ssim_res,
        "top_diff_rects": top_rects, "top_diff_rects_available": top_available, "grid": int(grid),
        "backend": "numpy" if use_np else "pillow-fallback",
        "artifacts": {"heatmap": heat_path, "json": os.path.join(out_abs, "diff.json"), "report": os.path.join(out_abs, "report.md")},
    }
    md = render_markdown(result)
    write_json(result["artifacts"]["json"], result)
    with open(result["artifacts"]["report"], "w", encoding="utf-8", newline="\n") as f:
        f.write(md)
    return result


# ------------------------------------------------------------------ selftest
def selftest():
    _need_pil()
    with tempfile.TemporaryDirectory(prefix="wf_pixdiff_selftest_") as td:
        w, h = 320, 180
        base = Image.new("RGB", (w, h))
        px = base.load()
        for y in range(h):
            for x in range(w):
                px[x, y] = ((x * 255) // (w - 1), (y * 255) // (h - 1), ((x + y) * 255) // (w + h - 2))
        p_base = os.path.join(td, "oracle.png")
        p_same = os.path.join(td, "replica_same.png")
        base.save(p_base)
        base.save(p_same)
        block = [100, 60, 40, 30]
        mod = base.copy()
        mp = mod.load()
        for y in range(block[1], block[1] + block[3]):
            for x in range(block[0], block[0] + block[2]):
                r, g, b = mp[x, y]
                mp[x, y] = (min(255, r + 60), max(0, g - 20), min(255, b + 10))
        p_mod = os.path.join(td, "replica_block.png")
        mod.save(p_mod)
        # 同图
        r_same = diff_images(p_base, p_same, os.path.join(td, "out_same"), tol=DEFAULT_TOL, want_ssim=True)
        ms = r_same["metrics"]
        assert ms["mean_abs_diff"] == 0.0 and ms["rmse"] == 0.0 and ms["max_diff"] == 0 and ms["over_threshold_pixels"] == 0
        assert ms["psnr_infinite"] and ms["psnr_db"] is None and r_same["verdict"] == "EQUAL" and r_same["top_diff_rects"] == []
        assert r_same["ssim"]["value"] is not None and abs(r_same["ssim"]["value"] - 1.0) < 1e-9, r_same["ssim"]
        assert os.path.isfile(r_same["artifacts"]["heatmap"]) and os.path.isfile(r_same["artifacts"]["json"]) and os.path.isfile(r_same["artifacts"]["report"])
        print("selftest[identical] PASS: mean_abs_diff=0 rmse=0 max=0 over=0 PSNR=inf SSIM=%.8f verdict=EQUAL；三产物已生成" % r_same["ssim"]["value"])

        # 局部改色块
        r_mod = diff_images(p_base, p_mod, os.path.join(td, "out_block"), tol=DEFAULT_TOL, want_ssim=True)
        mm = r_mod["metrics"]
        assert mm["max_diff"] == 60, mm
        assert mm["over_threshold_pixels"] == block[2] * block[3], mm
        assert mm["any_diff_pixels"] == block[2] * block[3]
        assert mm["ignored_pixels"] == 0 and mm["evaluated_pixels"] == w * h
        assert mm["mean_abs_diff"] > 0 and mm["rmse"] > 0 and mm["psnr_db"] is not None and mm["psnr_infinite"] is False
        assert r_mod["verdict"] == "DIFF" and r_mod["pass"] is False
        bx, by, bw, bh = block
        assert r_mod["ssim"]["value"] is not None and 0.0 < r_mod["ssim"]["value"] < 1.0, r_mod["ssim"]
        hits = [r for r in r_mod["top_diff_rects"] if r["over_threshold_pixels"] > 0]
        assert hits, r_mod["top_diff_rects"]
        for r in hits:
            tx, ty, tw, th = r["rect"]
            assert tx < bx + bw and tx + tw > bx and ty < by + bh and ty + th > by, r
        # 热图：同一像素基图纯色 -> 热区红色通道应显著升高
        hot = Image.open(r_mod["artifacts"]["heatmap"]).convert("RGB")
        assert hot.size == (w, h)
        cold_px = hot.getpixel((5, 5))
        hot_px = hot.getpixel((bx + 5, by + 5))
        assert hot_px[0] > 200 and hot_px[1] < 100 and hot_px[0] > cold_px[0] + 100, (cold_px, hot_px)
        print("selftest[local_block] PASS: rect=%s 改色 -> over_threshold_pixels=%d (=%dx%d) max_diff=%d mean=%.4f rmse=%.4f PSNR=%.2fdB SSIM=%.6f <1；top瓦片命中热区；heatmap热区RGB=%s" % (
            block, mm["over_threshold_pixels"], bw, bh, mm["max_diff"], mm["mean_abs_diff"], mm["rmse"], mm["psnr_db"], r_mod["ssim"]["value"], hot_px))

        # mask 覆盖差异区域 -> 0 差
        mask_path = os.path.join(td, "mask.json")
        with open(mask_path, "w", encoding="utf-8", newline="\n") as f:
            json.dump({"ignore_rects": [block]}, f)
        r_mask = diff_images(p_base, p_mod, os.path.join(td, "out_masked"), mask_path=mask_path, tol=DEFAULT_TOL)
        mk = r_mask["metrics"]
        assert mk["ignored_pixels"] == bw * bh and mk["evaluated_pixels"] == w * h - bw * bh
        assert mk["mean_abs_diff"] == 0.0 and mk["rmse"] == 0.0 and mk["max_diff"] == 0 and mk["over_threshold_pixels"] == 0
        assert mk["psnr_infinite"] and r_mask["verdict"] == "EQUAL" and r_mask["top_diff_rects"] == []
        assert r_mask["mask"]["ignore_rects_clipped"] == [block]
        print("selftest[mask] PASS: mask.json ignore_rects=%s -> ignored=%d evaluated=%d mean=0 over=0 verdict=EQUAL" % (block, mk["ignored_pixels"], mk["evaluated_pixels"]))

        # --ignore 分号/逗号解析 + 越界裁剪
        r_ign = diff_images(p_base, p_mod, os.path.join(td, "out_ignore"), ignore_values=["%d,%d,%d,%d" % tuple(block)], tol=DEFAULT_TOL)
        assert r_ign["metrics"]["mean_abs_diff"] == 0.0 and r_ign["verdict"] == "EQUAL"
        assert normalize_rects([[-5, -5, 10, 10], [w - 3, h - 3, 50, 50], [0, 0, 0, 5]], w, h) == [[0, 0, 5, 5], [w - 3, h - 3, 3, 3]]
        assert parse_ignore_values(["1,2,3,4;5,6,7,8", "10 20 30 40 50 60 70 80"]) == [[1, 2, 3, 4], [5, 6, 7, 8], [10, 20, 30, 40], [50, 60, 70, 80]]
        print("selftest[ignore-cli] PASS: --ignore 'x,y,w,h' 覆盖同一矩形后 diff=0；分号/8整数/越界裁剪解析正常")

        # 阈值内微差判等（+3 <= tol=8）
        subtle = base.copy()
        sp = subtle.load()
        for y in range(block[1], block[1] + block[3]):
            for x in range(block[0], block[0] + block[2]):
                r, g, b = sp[x, y]
                sp[x, y] = (min(255, r + 3), g, b)
        p_sub = os.path.join(td, "replica_subtle.png")
        subtle.save(p_sub)
        r_sub = diff_images(p_base, p_sub, os.path.join(td, "out_subtle"), tol=DEFAULT_TOL)
        sb = r_sub["metrics"]
        assert sb["max_diff"] == 3 and sb["over_threshold_pixels"] == 0 and sb["any_diff_pixels"] == bw * bh
        assert sb["mean_abs_diff"] > 0 and r_sub["verdict"] == "EQUAL" and r_sub["pass"] is True
        r_sub_strict = diff_images(p_base, p_sub, os.path.join(td, "out_subtle_tol2"), tol=2)
        assert r_sub_strict["metrics"]["over_threshold_pixels"] == bw * bh and r_sub_strict["verdict"] == "DIFF"
        print("selftest[tolerance] PASS: 色块 +3 通道差 -> 默认 tol=8 时 max_diff=3 over=0 verdict=EQUAL（mean_abs_diff=%.6f 如实非零）；tol=2 时 over=%d verdict=DIFF" % (
            sb["mean_abs_diff"], r_sub_strict["metrics"]["over_threshold_pixels"]))

        # 分辨率不同 -> 明确报错
        other = base.resize((321, 180))
        p_other = os.path.join(td, "other_size.png")
        other.save(p_other)
        try:
            diff_images(p_base, p_other, os.path.join(td, "out_bad"))
            raise AssertionError("尺寸不一致应抛 PixDiffError")
        except PixDiffError as e:
            assert "分辨率不一致" in str(e)
        print("selftest[size-mismatch] PASS: 320x180 vs 321x180 明确报错拒绝（不自动缩略对齐）")

        # 纯 Pillow 指标兜底（即使环境有 numpy 也强制跑 pil 路径对比）
        rgba_o = load_rgba(p_base)
        rgba_r = load_rgba(p_mod)
        mode = choose_channels(rgba_o, rgba_r)
        norm = normalize_rects([block], w, h)
        if _np is not None:
            mn, _, _ = compute_metrics(rgba_o, rgba_r, mode, norm, DEFAULT_TOL, backend="numpy")
            mp, _, _ = compute_metrics(rgba_o, rgba_r, mode, norm, DEFAULT_TOL, backend="pil")
            for k in ("mean_abs_diff", "rmse"):
                assert abs(mn[k] - mp[k]) < 1e-9, (k, mn[k], mp[k])
            for k in ("max_diff", "over_threshold_pixels", "any_diff_pixels", "evaluated_pixels", "ignored_pixels"):
                assert mn[k] == mp[k], (k, mn[k], mp[k])
            mn_m, _, _ = compute_metrics(rgba_o, rgba_r, mode, norm, DEFAULT_TOL, backend="numpy")
            s_np = compute_ssim(rgba_o, rgba_r, norm, backend="numpy")
            s_pil = compute_ssim(rgba_o, rgba_r, norm, backend="pil")
            assert s_np["value"] is not None and s_pil["value"] is not None and abs(s_np["value"] - s_pil["value"]) < 1e-9, (s_np, s_pil)
            print("selftest[pure-pillow-fallback] PASS: 强制 PIL 指标与 numpy 一致（mean/rmse 差 <1e-9；max/over/any/evaluated 全等）；纯 Python SSIM %.8f == numpy %.8f" % (
                s_pil["value"], s_np["value"]))
        else:
            print("selftest[no-numpy] PASS: 环境无 numpy，主路径已走纯 Pillow 指标 + 纯 Python SSIM 兜底")
        # RGBA 含 alpha 的路径（非全不透明 -> 4 通道）
        oa = Image.new("RGBA", (16, 16), (100, 100, 100, 255))
        ra = oa.copy()
        ra.putpixel((3, 4), (100, 100, 100, 250))
        assert choose_channels(oa, ra) == "RGBA"
        mr, _, _ = compute_metrics(oa, ra, "RGBA", [], 8, backend="pil")
        assert mr["max_diff"] == 5 and mr["over_threshold_pixels"] == 0 and mr["channels"] == 4 and mr["any_diff_pixels"] == 1
        print("selftest[rgba] PASS: 非不透明 alpha 参与比较（Δalpha=5 -> any_diff_pixels=1, over(tol=8)=0, channels=4）")

    print("wf_pixdiff selftest: ALL PASS (Pillow %s; numpy %s)" % (getattr(Image, "__version__", "?"), _np.__version__ if _np is not None else "not-installed"))
    return 0


# ------------------------------------------------------------------ CLI
def build_arg_parser():
    ap = argparse.ArgumentParser(description="同分辨率 PNG 像素对拍：逐通道色差/mask/热图/可选 SSIM；selftest 纯 Pillow(+numpy可选)")
    sub = ap.add_subparsers(dest="cmd", required=True)
    pd = sub.add_parser("diff", help="比较 oracle.png 与 replica.png（必须同分辨率）")
    pd.add_argument("oracle")
    pd.add_argument("replica")
    pd.add_argument("--out-dir", required=True, help="输出 heatmap.png / diff.json / report.md")
    pd.add_argument("--mask", default=None, help='mask JSON：{"ignore_rects":[[x,y,w,h],...]}')
    pd.add_argument("--ignore", action="append", default=None, metavar="RECT",
                    help='额外忽略矩形 "x,y,w,h"；多矩形分号分隔或 8/12… 整数，可重复')
    pd.add_argument("--tol", type=float, default=DEFAULT_TOL, help="每通道超阈阈值（默认 8）；任一通道 |差|>tol 的像素计为超阈")
    pd.add_argument("--ssim", action="store_true", help="计算 mask 外局部灰度 SSIM（numpy 积分图；无 numpy 纯 Python 兜底）")
    pd.add_argument("--grid", type=int, default=DEFAULT_GRID, help="top 差异矩形瓦片大小 px（默认 32）")
    pd.add_argument("--top", type=int, default=DEFAULT_TOP, help="输出 top N 差异瓦片（默认 10）")
    pd.add_argument("--window", type=int, default=DEFAULT_SSIM_WINDOW, help="SSIM 窗口（默认 7，奇数）")
    pd.add_argument("--no-numpy", action="store_true", help="强制纯 Pillow/纯 Python 路径（用于自证/排障）")
    pd.add_argument("--fail-on-diff", action="store_true", help="verdict=DIFF 时退出 1（默认生成报告即 0）")
    sub.add_parser("selftest", help="合成图自测：相同/局部改色/mask/阈值内微差/尺寸错")
    return ap


def main(argv=None):
    ap = build_arg_parser()
    args = ap.parse_args(argv)
    try:
        if args.cmd == "selftest":
            return selftest()
        if args.cmd == "diff":
            if args.grid < 1 or args.top < 0 or args.window < 3:
                raise PixDiffError("--grid 须>=1，--top>=0，--window>=3")
            backend = "pil" if args.no_numpy else "auto"
            res = diff_images(args.oracle, args.replica, args.out_dir, mask_path=args.mask, ignore_values=args.ignore,
                              tol=args.tol, want_ssim=args.ssim, grid=args.grid, top=args.top,
                              window=args.window, backend=backend, fail_on_diff=args.fail_on_diff)
            m = res["metrics"]
            print("[wf_pixdiff] verdict=%s mean_abs_diff=%.6f rmse=%.6f max_diff=%d over_threshold_pixels=%d/%d (tol=%s) psnr=%s" % (
                res["verdict"], m["mean_abs_diff"], m["rmse"], m["max_diff"], m["over_threshold_pixels"], m["evaluated_pixels"],
                _fmt_num(res["tolerance"]), "inf" if m["psnr_infinite"] else ("%.4fdB" % m["psnr_db"])))
            if res.get("ssim") is not None:
                print("  ssim=%s (%s, %s)" % (_fmt_num(res["ssim"].get("value"), 8), res["ssim"]["backend"], res["ssim"]["window"]))
            print("  heatmap=%s\n  json=%s\n  md=%s" % (res["artifacts"]["heatmap"], res["artifacts"]["json"], res["artifacts"]["report"]))
            if args.fail_on_diff and not res["pass"]:
                return 1
            return 0
        return 2
    except PixDiffError as e:
        print("[wf_pixdiff] 输入错误: %s" % e, file=sys.stderr)
        return 2
    except AssertionError:
        raise
    except Exception as e:
        print("[wf_pixdiff] 失败: %s: %s" % (type(e).__name__, e), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
