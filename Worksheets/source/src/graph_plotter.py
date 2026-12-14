from __future__ import annotations

import math
import re
from typing import Any, Dict, List, Optional, Tuple

import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MplPolygon
import numpy as np
import sympy as sp

from src.bl_barcode import encode_bl_18bit
from src.corner_a15 import draw_a15_universal_v2_corners, generate_tr_glyph_4x4
from src.schemas import (
    ExerciseConfig,
    GlobalConfig,
    compute_plot_layout,
    evaluate_expression,
    mm_to_pt,
    parse_sympy_expression,
)

COLOR_ANCHOR = "#1A1A1A"
COLOR_CURVE = "#3D3D3D"
COLOR_BG = "#FFFFFF"
PROCESS_FLOW_TEXT = "DỰ ĐOÁN ▸ THỰC HIỆN ▸ QUAN SÁT"


def _as_dict(model_or_dict: Any) -> Dict[str, Any]:
    return model_or_dict.model_dump() if hasattr(model_or_dict, "model_dump") else model_or_dict


def _evaluate_masked(expr_str: str, x_vals: np.ndarray) -> Tuple[np.ndarray, np.ndarray]:
    """Evaluate `expr_str` on `x_vals` and return (y_real, is_real_finite_mask)."""
    x_sym, parsed = parse_sympy_expression(expr_str)
    func = sp.lambdify(x_sym, parsed, modules=["numpy"])
    with np.errstate(invalid="ignore", divide="ignore"):
        raw = func(x_vals)

    arr = np.asarray(raw)
    if arr.ndim == 0:
        arr = np.full(x_vals.shape, arr.item(), dtype=arr.dtype)

    if np.iscomplexobj(arr):
        valid = (np.abs(np.imag(arr)) <= 1e-7) & np.isfinite(np.real(arr))
        y_real = np.where(valid, np.real(arr), 0.0).astype(float)
    else:
        arr_f = np.asarray(arr, dtype=float)
        valid = np.isfinite(arr_f)
        y_real = np.where(valid, arr_f, 0.0)
    return y_real, valid


def sample_display_curve(
    expr_str: str,
    domain: Tuple[float, float],
    x_axis_range: Tuple[float, float],
    y_axis_range: Tuple[float, float],
    n_domain: int = 420,
) -> Tuple[np.ndarray, np.ndarray]:
    """Sample `y = f(x)` smoothly across `domain` within axis limits."""
    a, b = float(domain[0]), float(domain[1])
    x_vals = np.linspace(a, b, n_domain)
    y_vals, valid = _evaluate_masked(expr_str, x_vals)
    if not np.all(valid):
        eps = min(1e-7, (b - a) * 1e-5)
        x_vals = np.linspace(a + eps, b - eps, n_domain)
        y_vals = evaluate_expression(expr_str, x_vals)
    y_min, y_max = float(y_axis_range[0]), float(y_axis_range[1])
    y_vals = np.clip(y_vals, y_min, y_max)
    return x_vals, y_vals


def _format_pi_multiple_label(k: int) -> str:
    """Format k * (pi / 2) as a clean LaTeX tick label."""
    if k == 0:
        return "$0$"
    sign = "-" if k < 0 else ""
    ak = abs(k)
    if ak == 1:
        return f"${sign}\\frac{{\\pi}}{{2}}$"
    if ak % 2 == 0:
        m = ak // 2
        return f"${sign}\\pi$" if m == 1 else f"${sign}{m}\\pi$"
    return f"${sign}\\frac{{{ak}\\pi}}{{2}}$"


def resolve_axis_ticks(
    x_axis_range: Tuple[float, float],
    y_axis_range: Tuple[float, float],
    pi_flag: int,
    x_ticks: Optional[List[float]] = None,
    y_ticks: Optional[List[float]] = None,
    special_x_labels: Optional[Dict[str, str]] = None,
) -> Tuple[List[float], List[float], Dict[float, str]]:
    """Resolve axis tick positions and formatted labels, auto-generating pi/2 ticks when pi_flag == 1."""
    x_min, x_max = float(x_axis_range[0]), float(x_axis_range[1])
    y_min, y_max = float(y_axis_range[0]), float(y_axis_range[1])

    label_map: Dict[float, str] = {float(k): v for k, v in (special_x_labels or {}).items()}

    if x_ticks is not None:
        resolved_x = [float(v) for v in x_ticks]
    elif pi_flag == 1:
        step = math.pi / 2.0
        k_start = math.ceil((x_min + 1e-6) / step)
        k_end = math.floor((x_max - 1e-6) / step)
        resolved_x = []
        for k in range(k_start, k_end + 1):
            if k == 0:
                continue
            val = k * step
            resolved_x.append(val)
            label_map.setdefault(val, _format_pi_multiple_label(k))
    else:
        span_x = x_max - x_min
        step_x = 0.5 if span_x <= 3.0 else (1.0 if span_x <= 7.0 else 2.0)
        k_start = math.ceil((x_min + 1e-6) / step_x)
        k_end = math.floor((x_max - 1e-6) / step_x)
        resolved_x = [round(k * step_x, 6) for k in range(k_start, k_end + 1) if abs(k * step_x) > 1e-9]

    if y_ticks is not None:
        resolved_y = [float(v) for v in y_ticks]
    else:
        span_y = y_max - y_min
        step_y = 0.5 if span_y <= 2.2 else 1.0
        k_start = math.ceil((y_min + 1e-6) / step_y)
        k_end = math.floor((y_max - 1e-6) / step_y)
        resolved_y = [round(k * step_y, 6) for k in range(k_start, k_end + 1) if abs(k * step_y) > 1e-9]

    return resolved_x, resolved_y, label_map


def _format_math_header(label_latex: str) -> str:
    txt = label_latex.strip()
    if txt.startswith("$") and txt.endswith("$"):
        return txt
    return f"${txt}$"


def _resolve_bl_encoded(ex_dict: Dict[str, Any]) -> Dict[str, Any]:
    bl_meta = ex_dict.get("bl_meta")
    if bl_meta:
        return encode_bl_18bit(
            poe_mode=int(bl_meta["poe_mode"]),
            exercise_num=int(ex_dict["index"]),
            multi_curve=int(bl_meta["multi_curve"]),
            region_type=int(bl_meta["region_type"]),
            func_family=int(bl_meta["func_family"]),
            pi_flag=int(bl_meta["pi_flag"]),
            b_code=int(bl_meta["b_code"]),
        )
    m = ex_dict.get("math") or {}
    has_second = bool(m.get("expr_lower") or m.get("expr2"))
    return encode_bl_18bit(
        poe_mode=1 if ex_dict.get("index", 1) > 0 else 0,
        exercise_num=int(ex_dict.get("index", 1)) & 0b11111,
        multi_curve=1 if has_second else 0,
        region_type=2 if has_second else 0,
        func_family=0,
        pi_flag=0,
        b_code=1,
    )


def _draw_three_bold_edge_widgets(
    ax: plt.Axes,
    unit_scale_mm: float,
    landmark_labels: List[str],
    anchor_color: str,
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> None:
    """
    Draw the 3 clean bold edge widgets (0.80-0.85 mm, #1A1A1A) with exact 1.000 cm metric accuracy:
      1. Left vertical 2.0 cm unit ruler centered at y=67.5 mm (ticks at 57.5, 67.5, 77.5 mm)
      2. Bottom horizontal 4.0 cm scale ruler centered at x=90.0 mm (ticks at 70, 75, 80, 90, 110 mm)
      3. Right landmark coordinates bracket centered at y=67.5 mm (NO 'MỐC TỌA ĐỘ' heading)
    """
    # 1. Left vertical 2.0 cm ruler (x = 17.5 mm, exact tick centers at 57.5, 67.5, 77.5 mm)
    lx = 17.5 + offset_x
    ax.plot(
        [lx, lx],
        [57.5 - 0.425 + offset_y, 77.5 + 0.425 + offset_y],
        color=anchor_color,
        lw=mm_to_pt(0.85),
        solid_capstyle="butt",
        zorder=5,
    )
    for y_maj in (57.5, 67.5, 77.5):
        ax.plot(
            [lx, lx + 2.6],
            [y_maj + offset_y, y_maj + offset_y],
            color=anchor_color,
            lw=mm_to_pt(0.85),
            solid_capstyle="butt",
            zorder=5,
        )
    for y_min in (62.5, 72.5):
        ax.plot(
            [lx, lx + 1.6],
            [y_min + offset_y, y_min + offset_y],
            color=anchor_color,
            lw=mm_to_pt(0.65),
            solid_capstyle="butt",
            zorder=5,
        )
    unit_cm = unit_scale_mm / 10.0
    ax.text(
        21.4 + offset_x,
        67.5 + offset_y,
        f"1 đv = {unit_cm:g} cm",
        fontsize=7.2,
        fontweight="bold",
        color=anchor_color,
        ha="left",
        va="center",
        zorder=6,
    )

    # 2. Bottom horizontal 4.0 cm ruler (y = 19.6 mm, exact tick centers at 70, 75, 80, 90, 110 mm)
    by = 19.6 + offset_y
    ax.plot(
        [70.0 - 0.40 + offset_x, 110.0 + 0.40 + offset_x],
        [by, by],
        color=anchor_color,
        lw=mm_to_pt(0.85),
        solid_capstyle="butt",
        zorder=5,
    )
    major_ticks = [(70.0, "0"), (80.0, "1"), (90.0, "2"), (110.0, "4 cm")]
    for tx_val, lbl in major_ticks:
        ax.plot(
            [tx_val + offset_x, tx_val + offset_x],
            [by, by + 2.8],
            color=anchor_color,
            lw=mm_to_pt(0.80),
            solid_capstyle="butt",
            zorder=5,
        )
        ax.text(
            tx_val + offset_x,
            23.3 + offset_y,
            lbl,
            fontsize=7.2,
            fontweight="bold",
            color=anchor_color,
            ha="center",
            va="bottom",
            zorder=6,
        )
    # 1 medium tick at 75.0 mm (0.5 cm)
    ax.plot(
        [75.0 + offset_x, 75.0 + offset_x],
        [by, by + 1.8],
        color=anchor_color,
        lw=mm_to_pt(0.80),
        solid_capstyle="butt",
        zorder=5,
    )
    ax.text(
        75.0 + offset_x,
        23.3 + offset_y,
        "0.5",
        fontsize=7.2,
        fontweight="bold",
        color=anchor_color,
        ha="center",
        va="bottom",
        zorder=6,
    )
    ax.text(
        90.0 + offset_x,
        15.6 + offset_y,
        "TỈ LỆ 1:1",
        fontsize=7.2,
        fontweight="bold",
        color=anchor_color,
        ha="center",
        va="bottom",
        zorder=6,
    )

    # 3. Right landmark coordinates bracket (x = 162.5 mm, y in [57.5, 77.5]) - NO "MỐC TỌA ĐỘ"
    rx = 162.5 + offset_x
    ax.plot(
        [rx, rx],
        [57.5 - 0.425 + offset_y, 77.5 + 0.425 + offset_y],
        color=anchor_color,
        lw=mm_to_pt(0.85),
        solid_capstyle="butt",
        zorder=5,
    )
    for y_maj in (57.5, 67.5, 77.5):
        ax.plot(
            [rx, rx - 2.6],
            [y_maj + offset_y, y_maj + offset_y],
            color=anchor_color,
            lw=mm_to_pt(0.85),
            solid_capstyle="butt",
            zorder=5,
        )
    shown_labels = list(landmark_labels[:3])
    if shown_labels:
        step_y = 4.2
        y_top_lbl = 67.5 + ((len(shown_labels) - 1) * step_y) / 2.0
        for idx, lbl in enumerate(shown_labels):
            ax.text(
                158.6 + offset_x,
                y_top_lbl - idx * step_y + offset_y,
                lbl,
                fontsize=7.2,
                fontweight="bold",
                color=anchor_color,
                ha="right",
                va="center",
                zorder=6,
            )


def _estimate_label_box_units(label_latex: str, unit_scale_mm: float = 10.0) -> Tuple[float, float]:
    cleaned = label_latex.replace("$", "")
    cleaned = re.sub(r"\\(sqrt|sin|cos|tan|ln|log|pi|cdot|frac)\b", "W", cleaned)
    cleaned = re.sub(r"[{}\\^_\s]", "", cleaned)
    char_count = max(4, len(cleaned))
    scale = 10.0 / float(unit_scale_mm)
    box_w = min(3.4, max(1.3, 0.20 * char_count + 0.25)) * scale
    box_h = 0.52 * scale
    return box_w, box_h


def _point_to_box_distance(
    px: np.ndarray | float,
    py: np.ndarray | float,
    box: Tuple[float, float, float, float],
) -> np.ndarray | float:
    bx0, by0, bx1, by1 = box
    dx = np.maximum(0.0, np.maximum(bx0 - px, px - bx1))
    dy = np.maximum(0.0, np.maximum(by0 - py, py - by1))
    return np.hypot(dx, dy)


def choose_h_label_position(
    expr_str: str,
    domain: Tuple[float, float],
    x_axis_range: Tuple[float, float],
    expr2_str: Optional[str] = None,
) -> Optional[Tuple[float, float]]:
    a, b = float(domain[0]), float(domain[1])
    x_min, x_max = float(x_axis_range[0]), float(x_axis_range[1])
    best_pt: Optional[Tuple[float, float]] = None
    best_score = -1e9
    for frac in (0.50, 0.35, 0.65, 0.25, 0.75):
        cx = a + frac * (b - a)
        y1 = float(evaluate_expression(expr_str, np.array([cx]))[0])
        y2 = float(evaluate_expression(expr2_str, np.array([cx]))[0]) if expr2_str else 0.0
        span = abs(y1 - y2)
        if span < 0.25:
            continue
        cy = 0.5 * (y1 + y2) if expr2_str else 0.45 * y1
        if not (x_min + 0.35 * (x_max - x_min) / 5.0 <= cx <= x_max - 0.35 * (x_max - x_min) / 5.0):
            continue
        y_axis_dist = abs(cx)
        y_axis_penalty = 3.0 if y_axis_dist < 0.55 else 0.0
        score = min(span, 2.5) + min(y_axis_dist, 1.2) + 0.4 * (1.0 - abs(frac - 0.5)) - y_axis_penalty
        if score > best_score:
            best_score = score
            best_pt = (cx, cy)
    return best_pt


def draw_target_content(
    ax: plt.Axes,
    ex: ExerciseConfig | Dict[str, Any],
    code16_or_cfg: Any = None,
    cfg: Optional[GlobalConfig | Dict[str, Any]] = None,
    *,
    tr_glyph: Optional[Dict[str, Any]] = None,
    bl_encoded: Optional[Dict[str, Any]] = None,
    used_tr_glyphs: Optional[List[Dict[str, Any]]] = None,
    code16: Optional[int] = None,
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> Dict[str, Any]:
    """
    Draw complete 180x135 mm A1.5-Universal v2 target onto `ax` at `(offset_x, offset_y)` mm.
    Supports both `(ax, ex, cfg, ...)` and legacy `(ax, ex, code16, cfg, ...)` call forms.
    """
    if cfg is None:
        resolved_cfg = code16_or_cfg
    else:
        resolved_cfg = cfg
        if code16 is None and isinstance(code16_or_cfg, int):
            code16 = code16_or_cfg

    c = _as_dict(resolved_cfg)
    e = _as_dict(ex)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    default_unit = float(c["unit_scale_mm"])
    colors = c.get("colors", {})
    anchor_color = colors.get("axis", COLOR_ANCHOR)
    curve_color = colors.get("curve", COLOR_CURVE)
    text_color = colors.get("text", COLOR_ANCHOR)
    bg_color = colors.get("background", COLOR_BG)

    ws_id = str(e["ws_id"])
    ex_index = int(e["index"])
    seed_code = int(e.get("seed_code", 101))

    resolved_bl = bl_encoded or _resolve_bl_encoded(e)
    resolved_tr = tr_glyph or generate_tr_glyph_4x4(ws_id, seed_code, used_glyphs=used_tr_glyphs)

    # 1. Draw clean A1.5-Universal v2 4 corners
    corner_meta = draw_a15_universal_v2_corners(
        ax,
        ws_id=ws_id,
        exercise_index=ex_index,
        seed_code=seed_code,
        bl_encoded=resolved_bl,
        tr_glyph=resolved_tr,
        cfg=c,
        offset_x=offset_x,
        offset_y=offset_y,
    )

    m = e.get("math")
    code_hex = f"0x{code16:04X}" if code16 is not None else f"0x{int(resolved_bl['code18'], 2):05X}"

    if not m:
        return {
            "ws_id": ws_id,
            "seed_code": seed_code,
            "code16_hex": code_hex,
            "bl_code18": resolved_bl["code18"],
            "bl_crc3": resolved_bl["crc3"],
            "tr_glyph_4x4": resolved_tr,
            "l_steps": corner_meta["l_steps"],
            "targetWidthMeters": round(w_mm / 1000.0, 4),
            "targetHeightMeters": round(h_mm / 1000.0, 4),
            "unitScaleMeters": round(default_unit / 1000.0, 4),
            "unit_scale_meters": round(default_unit / 1000.0, 4),
            "originTargetMm": [round(w_mm / 2.0, 3), round(h_mm / 2.0, 3)],
            "originOffsetMeters": {"x": 0.0, "y": 0.0, "z": 0.0},
            "exerciseType": "none",
            "expression": "",
            "domain": [0.0, 0.0],
            "exactVolume": 0.0,
            "curveSamples": [],
        }

    unit = float(e.get("unit_scale_mm") or m.get("unit_scale_mm") or default_unit)
    expr2 = m.get("expr_lower") if m.get("expr_lower") is not None else m.get("expr2")
    pi_flag = int((e.get("bl_meta") or {}).get("pi_flag", 0))

    # 2. Exact fixed TL header & TR Process-Flow line
    ax.text(
        offset_x + 42.5,
        offset_y + 109.5,
        f"BÀI {ex_index:02d} · {ws_id}",
        fontsize=10.5,
        fontweight="bold",
        color=text_color,
        ha="left",
        va="baseline",
        zorder=7,
    )
    ax.text(
        offset_x + 42.5,
        offset_y + 103.5,
        _format_math_header(m["label_latex"]),
        fontsize=8.8,
        color=text_color,
        ha="left",
        va="baseline",
        zorder=7,
    )
    ax.text(
        offset_x + 137.5,
        offset_y + 117.6,
        PROCESS_FLOW_TEXT,
        fontsize=6.5,
        fontweight="bold",
        color=text_color,
        ha="right",
        va="center",
        zorder=7,
    )

    # 3. Three Clean Bold Edge Widgets (exact 1:1 physical scales)
    _draw_three_bold_edge_widgets(
        ax,
        unit_scale_mm=unit,
        landmark_labels=list(m.get("landmark_labels") or []),
        anchor_color=anchor_color,
        offset_x=offset_x,
        offset_y=offset_y,
    )

    # 4. Auto-center Oxy coordinate plot stage around (90.0, 63.0) mm
    x_min, x_max = float(m["x_axis_range"][0]), float(m["x_axis_range"][1])
    y_min, y_max = float(m["y_axis_range"][0]), float(m["y_axis_range"][1])
    layout = compute_plot_layout((x_min, x_max), (y_min, y_max), c, unit_scale_mm=unit)
    x_origin_mm = layout["x_origin_mm"]
    y_origin_mm = layout["y_origin_mm"]

    def to_mm(ux: float | np.ndarray, uy: float | np.ndarray):
        return offset_x + x_origin_mm + ux * unit, offset_y + y_origin_mm + uy * unit

    # 5. Optional shaded region (H) ONLY when explicitly opted in
    show_region_h = bool(c.get("show_region_h", False))
    a, b = float(m["domain"][0]), float(m["domain"][1])
    eps = min(1e-7, (b - a) * 1e-5)
    if show_region_h:
        x_fill = np.linspace(a + eps, b - eps, 360)
        y1_fill = evaluate_expression(m["expr"], x_fill)
        if expr2:
            y2_fill = evaluate_expression(expr2, x_fill)
            poly_x = np.concatenate([x_fill, x_fill[::-1]])
            poly_y = np.concatenate([y1_fill, y2_fill[::-1]])
        else:
            poly_x = np.concatenate([[a], x_fill, [b]])
            poly_y = np.concatenate([[0.0], y1_fill, [0.0]])
        px_mm, py_mm = to_mm(poly_x, poly_y)
        ax.add_patch(
            MplPolygon(
                np.column_stack([px_mm, py_mm]),
                closed=True,
                facecolor="none",
                edgecolor=colors.get("hatch", "#BFBFBF"),
                hatch="////",
                linewidth=0.0,
                zorder=2,
            )
        )
        h_pos = choose_h_label_position(m["expr"], (a, b), (x_min, x_max), expr2_str=expr2)
        if h_pos is not None:
            hx, hy = to_mm(h_pos[0], h_pos[1])
            ax.text(
                hx,
                hy,
                "$(H)$",
                fontsize=10.5,
                color=text_color,
                ha="center",
                va="center",
                bbox=dict(facecolor=bg_color, edgecolor="none", pad=1.0, alpha=0.85),
                zorder=6,
            )

    # 6. Draw curve(s) in #3D3D3D (0.65 mm)
    x_curve, y_curve = sample_display_curve(m["expr"], (a, b), (x_min, x_max), (y_min, y_max))
    cx_mm, cy_mm = to_mm(x_curve, y_curve)
    ax.plot(cx_mm, cy_mm, color=curve_color, linewidth=mm_to_pt(0.65), zorder=4)

    if expr2:
        x_curve2, y_curve2 = sample_display_curve(expr2, (a, b), (x_min, x_max), (y_min, y_max))
        cx2_mm, cy2_mm = to_mm(x_curve2, y_curve2)
        ax.plot(cx2_mm, cy2_mm, color=curve_color, linewidth=mm_to_pt(0.65), zorder=4)

    # 7. Draw Oxy axes with sharp arrowheads & tick labels
    axis_lw = mm_to_pt(0.45)
    x0_mm, y0_mm = to_mm(x_min, 0.0)
    x1_mm, _ = to_mm(x_max, 0.0)
    _, y_bot_mm = to_mm(0.0, y_min)
    _, y_top_mm = to_mm(0.0, y_max)

    ax.annotate(
        "",
        xy=(x1_mm, y0_mm),
        xytext=(x0_mm, y0_mm),
        arrowprops=dict(arrowstyle="-|>", color=anchor_color, lw=axis_lw, mutation_scale=10),
        zorder=5,
    )
    ax.annotate(
        "",
        xy=(offset_x + x_origin_mm, y_top_mm),
        xytext=(offset_x + x_origin_mm, y_bot_mm),
        arrowprops=dict(arrowstyle="-|>", color=anchor_color, lw=axis_lw, mutation_scale=10),
        zorder=5,
    )

    ax.text(x1_mm + 1.2, y0_mm - 2.6, "$x$", fontsize=10.5, color=text_color, ha="center", va="top", zorder=6)
    ax.text(offset_x + x_origin_mm, y_top_mm + 1.8, "$y$", fontsize=10.5, color=text_color, ha="center", va="bottom", zorder=6)
    ax.text(offset_x + x_origin_mm - 1.8, y0_mm - 1.8, "$O$", fontsize=10.0, color=text_color, ha="right", va="top", zorder=6)

    x_ticks, y_ticks, x_label_map = resolve_axis_ticks(
        (x_min, x_max),
        (y_min, y_max),
        pi_flag=pi_flag,
        x_ticks=m.get("x_ticks"),
        y_ticks=m.get("y_ticks"),
        special_x_labels=m.get("special_x_labels"),
    )

    landmarks = m.get("landmarks") or []
    tick_half = 1.2
    for xt in x_ticks:
        tx, ty = to_mm(xt, 0.0)
        ax.plot([tx, tx], [ty - tick_half, ty + tick_half], color=anchor_color, lw=mm_to_pt(0.35), zorder=5)
        lbl = x_label_map.get(float(xt), f"{int(xt)}" if float(xt).is_integer() else f"{xt:g}")
        projects_down = any(abs(float(lx) - float(xt)) < 1e-3 and float(ly) < -1e-6 for lx, ly in landmarks)
        if projects_down:
            ax.text(
                tx,
                ty + 2.2,
                lbl,
                fontsize=8.8,
                color=text_color,
                ha="center",
                va="bottom",
                bbox=dict(facecolor=bg_color, edgecolor="none", pad=0.35),
                zorder=6,
            )
        else:
            ax.text(
                tx,
                ty - 2.4,
                lbl,
                fontsize=8.8,
                color=text_color,
                ha="center",
                va="top",
                bbox=dict(facecolor=bg_color, edgecolor="none", pad=0.35),
                zorder=6,
            )

    for yt in y_ticks:
        tx, ty = to_mm(0.0, yt)
        ax.plot([tx - tick_half, tx + tick_half], [ty, ty], color=anchor_color, lw=mm_to_pt(0.35), zorder=5)
        lbl = f"{int(yt)}" if float(yt).is_integer() else f"{yt:g}"
        ax.text(
            tx - 2.4,
            ty,
            lbl,
            fontsize=8.8,
            color=text_color,
            ha="right",
            va="center",
            bbox=dict(facecolor=bg_color, edgecolor="none", pad=0.35),
            zorder=6,
        )

    # 8. Landmarks: dashed projection lines (#3D3D3D, 0.35 mm) & crisp '+' crosshair (2.4 mm, 0.55 mm, #1A1A1A)
    for lx, ly in landmarks:
        lx_f, ly_f = float(lx), float(ly)
        px_mm, py_mm = to_mm(lx_f, ly_f)
        ox_mm, oy_mm = to_mm(0.0, 0.0)
        if abs(ly_f) > 1e-6:
            ax.plot(
                [px_mm, px_mm],
                [oy_mm, py_mm],
                color=curve_color,
                lw=mm_to_pt(0.35),
                linestyle="--",
                zorder=3,
            )
        if abs(lx_f) > 1e-6:
            ax.plot(
                [ox_mm, px_mm],
                [py_mm, py_mm],
                color=curve_color,
                lw=mm_to_pt(0.35),
                linestyle="--",
                zorder=3,
            )
        half_cross = 1.2
        ax.plot(
            [px_mm - half_cross, px_mm + half_cross],
            [py_mm, py_mm],
            color=anchor_color,
            lw=mm_to_pt(0.55),
            solid_capstyle="butt",
            zorder=7,
        )
        ax.plot(
            [px_mm, px_mm],
            [py_mm - half_cross, py_mm + half_cross],
            color=anchor_color,
            lw=mm_to_pt(0.55),
            solid_capstyle="butt",
            zorder=7,
        )

    # 9. Unity calibration offsets (meters relative to target center (90.0, 67.5) mm)
    origin_offset_x_m = round((x_origin_mm - w_mm / 2.0) / 1000.0, 6)
    origin_offset_z_m = round((y_origin_mm - h_mm / 2.0) / 1000.0, 6)

    xs_unity = np.linspace(a + eps, b - eps, 41)
    ys_unity = evaluate_expression(m["expr"], xs_unity)
    curve_samples = [[round(float(xv), 5), round(float(yv), 5)] for xv, yv in zip(xs_unity, ys_unity)]

    unit_m = round(unit / 1000.0, 4)
    calib: Dict[str, Any] = {
        "ws_id": ws_id,
        "seed_code": seed_code,
        "code16_hex": code_hex,
        "bl_code18": resolved_bl["code18"],
        "bl_crc3": resolved_bl["crc3"],
        "tr_glyph_4x4": resolved_tr,
        "l_steps": corner_meta["l_steps"],
        "targetWidthMeters": round(w_mm / 1000.0, 4),
        "targetHeightMeters": round(h_mm / 1000.0, 4),
        "unitScaleMeters": unit_m,
        "unit_scale_meters": unit_m,
        "originTargetMm": [round(x_origin_mm, 3), round(y_origin_mm, 3)],
        "originOffsetMeters": {
            "x": origin_offset_x_m,
            "y": 0.0,
            "z": origin_offset_z_m,
        },
        "exerciseType": m.get("exercise_type", "volume"),
        "expression": m["expr"],
        "domain": list(m["domain"]),
        "exactVolume": float(m.get("exact_volume") or 0.0),
        "curveSamples": curve_samples,
    }
    if m.get("exact_area") is not None:
        calib["exactArea"] = float(m["exact_area"])
    if expr2:
        ys2_unity = evaluate_expression(expr2, xs_unity)
        calib["expression2"] = expr2
        calib["curve2Samples"] = [[round(float(xv), 5), round(float(yv), 5)] for xv, yv in zip(xs_unity, ys2_unity)]
    return calib


def draw_verification_ruler(
    ax: plt.Axes,
    right_label: str,
    colors: Dict[str, str],
) -> None:
    """Draw the exact 5.0 cm print-scale verification ruler along the bottom of an A4 page."""
    rx0, ry0 = 15.0, 8.5
    text_color = colors.get("text", COLOR_ANCHOR)
    muted_color = colors.get("muted", COLOR_CURVE)
    ax.plot([rx0, rx0 + 50.0], [ry0, ry0], color=text_color, lw=mm_to_pt(0.45))
    for cm in range(6):
        tx = rx0 + cm * 10.0
        th = 2.0 if cm in (0, 5) else 1.2
        ax.plot([tx, tx], [ry0, ry0 + th], color=text_color, lw=mm_to_pt(0.35))
    ax.text(
        rx0 + 52.5,
        ry0 + 0.5,
        "Đo kiểm chuẩn in (100% Actual Size) = 5.0 cm",
        fontsize=7.2,
        color=muted_color,
        ha="left",
        va="center",
    )
    ax.text(195.0, ry0 + 0.5, right_label, fontsize=7.2, color=muted_color, ha="right", va="center")
