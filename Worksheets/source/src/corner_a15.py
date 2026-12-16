from __future__ import annotations

import hashlib
from typing import Any, Dict, List, Optional, Tuple

import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MplPolygon, Rectangle

from src.schemas import GlobalConfig, mm_to_pt

COLOR_ANCHOR = "#1A1A1A"
COLOR_BG = "#FFFFFF"

# Inset 0.25 mm inside the 15.0 mm safety margin so Matplotlib AA never spills into 177 px white border
EDGE_INSET_MM = 0.25
L_ARM_MM = 24.5
INNER_LINE_OFFSET_MM = 4.425
INNER_LINE_END_MM = 23.5
INNER_LINE_WIDTH_MM = 0.75

# Corner Core Boxes (12.6 x 12.6 mm, local [6.60, 19.20]^2)
CORNER_BOX_MIN_MM = 6.60
CORNER_BOX_MAX_MM = 19.20

_SEGMENTS_7: Dict[str, Tuple[str, ...]] = {
    "0": ("a", "b", "c", "d", "e", "f"),
    "1": ("b", "c"),
    "2": ("a", "b", "g", "e", "d"),
    "3": ("a", "b", "g", "c", "d"),
    "4": ("f", "g", "b", "c"),
    "5": ("a", "f", "g", "c", "d"),
    "6": ("a", "f", "g", "e", "c", "d"),
    "7": ("a", "b", "c"),
    "8": ("a", "b", "c", "d", "e", "f", "g"),
    "9": ("a", "b", "c", "d", "f", "g"),
}


def _cfg_dict(cfg: GlobalConfig | Dict[str, Any]) -> Dict[str, Any]:
    return cfg.model_dump() if isinstance(cfg, GlobalConfig) else cfg


def corner_to_target(
    u: float,
    v: float,
    corner_name: str,
    w_mm: float = 180.0,
    h_mm: float = 135.0,
    margin_mm: float = 15.0,
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> Tuple[float, float]:
    """
    Transform local corner coords (u >= 0 horizontal inward, v >= 0 vertical inward)
    to target coordinates (Matplotlib bottom-left origin, in mm).
    """
    if corner_name == "TL":
        x = margin_mm + u
        y = (h_mm - margin_mm) - v
    elif corner_name == "TR":
        x = (w_mm - margin_mm) - u
        y = (h_mm - margin_mm) - v
    elif corner_name == "BL":
        x = margin_mm + u
        y = margin_mm + v
    elif corner_name == "BR":
        x = (w_mm - margin_mm) - u
        y = margin_mm + v
    else:
        raise ValueError(f"Unknown corner_name: {corner_name!r}")
    return x + offset_x, y + offset_y


def compute_l_steps(ws_id: str, seed_code: int) -> Dict[str, Tuple[float, float]]:
    """
    Compute per-corner stepped L-notch coordinates `(step_u, step_v)` in `[8.5, 14.5]` mm
    from `sha256("LSTEP_V2:{ws_id}:{seed_code}:{corner_name}")`, ensuring |step_u - step_v| >= 1.2
    and distinctness across all 4 corners on the same worksheet.
    """
    steps: Dict[str, Tuple[float, float]] = {}
    used_pairs: set[Tuple[float, float]] = set()
    for corner_name in ("TL", "TR", "BL", "BR"):
        attempt = 0
        while True:
            suffix = "" if attempt == 0 else f":{attempt}"
            digest = hashlib.sha256(
                f"LSTEP_V2:{ws_id}:{seed_code}:{corner_name}{suffix}".encode("utf-8")
            ).digest()
            b0 = digest[(attempt * 2) % len(digest)]
            b1 = digest[(attempt * 2 + 1) % len(digest)]
            su = round(8.5 + (b0 / 255.0) * 6.0, 1)
            sv = round(8.5 + (b1 / 255.0) * 6.0, 1)
            if abs(su - sv) >= 1.2 and (su, sv) not in used_pairs:
                steps[corner_name] = (su, sv)
                used_pairs.add((su, sv))
                break
            attempt += 1
    return steps


def draw_stepped_l_frames(
    ax: plt.Axes,
    ws_id: str,
    seed_code: int,
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> Dict[str, Tuple[float, float]]:
    """Draw the 4 clean solid-filled stepped L-frames and 0.75 mm inner L-lines (inset 0.25 mm from margin)."""
    c = _cfg_dict(cfg)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    margin_mm = float(c["safety_margin_mm"])
    anchor_color = c.get("colors", {}).get("corner_line", COLOR_ANCHOR)

    l_steps = compute_l_steps(ws_id, seed_code)
    inner_lw = mm_to_pt(INNER_LINE_WIDTH_MM)
    e0 = EDGE_INSET_MM

    for corner_name in ("TL", "TR", "BL", "BR"):
        step_u, step_v = l_steps[corner_name]
        outer_local = [
            (e0, L_ARM_MM),
            (e0, e0),
            (L_ARM_MM, e0),
            (L_ARM_MM, round(e0 + 1.4, 4)),
            (round(step_u + 1.2, 4), round(e0 + 1.4, 4)),
            (step_u, round(e0 + 2.6, 4)),
            (round(e0 + 2.6, 4), round(e0 + 2.6, 4)),
            (round(e0 + 2.6, 4), step_v),
            (round(e0 + 1.4, 4), round(step_v + 1.2, 4)),
            (round(e0 + 1.4, 4), L_ARM_MM),
        ]
        outer_target = [
            corner_to_target(u, v, corner_name, w_mm, h_mm, margin_mm, offset_x, offset_y)
            for u, v in outer_local
        ]
        ax.add_patch(
            MplPolygon(
                outer_target,
                closed=True,
                facecolor=anchor_color,
                edgecolor="none",
                zorder=5,
            )
        )

        inner_local = [
            (INNER_LINE_OFFSET_MM, INNER_LINE_END_MM),
            (INNER_LINE_OFFSET_MM, INNER_LINE_OFFSET_MM),
            (INNER_LINE_END_MM, INNER_LINE_OFFSET_MM),
        ]
        ix, iy = zip(*[
            corner_to_target(u, v, corner_name, w_mm, h_mm, margin_mm, offset_x, offset_y)
            for u, v in inner_local
        ])
        ax.plot(
            ix,
            iy,
            color=anchor_color,
            linewidth=inner_lw,
            solid_joinstyle="miter",
            solid_capstyle="butt",
            zorder=5,
        )

    return l_steps


def _draw_7seg_digit(
    ax: plt.Axes,
    digit: str,
    x0: float,
    y0: float,
    width: float,
    height: float,
    thickness: float,
    color: str,
) -> None:
    """Draw a crisp 7-segment vector digit inside [x0, x0+width] x [y0, y0+height]."""
    x1 = x0 + width
    y1 = y0 + height
    ym_lo = y0 + (height - thickness) / 2.0
    ym_hi = ym_lo + thickness
    t = thickness

    if digit == "1":
        stem_x0 = x1 - t
        ax.add_patch(Rectangle((stem_x0, y0), t, height, facecolor=color, edgecolor="none", zorder=6))
        hook_pts = [
            (stem_x0, y1),
            (x0 + 0.5, y1 - 2.4),
            (x0 + 0.5, y1 - 2.4 - t * 0.95),
            (stem_x0 + 0.02, y1 - t * 1.15),
        ]
        ax.add_patch(MplPolygon(hook_pts, closed=True, facecolor=color, edgecolor="none", zorder=6))
        return

    seg_rects: Dict[str, Tuple[float, float, float, float]] = {
        "a": (x0, y1 - t, width, t),
        "b": (x1 - t, ym_lo, t, y1 - ym_lo),
        "c": (x1 - t, y0, t, ym_hi - y0),
        "d": (x0, y0, width, t),
        "e": (x0, y0, t, ym_hi - y0),
        "f": (x0, ym_lo, t, y1 - ym_lo),
        "g": (x0, ym_lo, width, t),
    }
    for seg in _SEGMENTS_7[digit]:
        sx, sy, sw, sh = seg_rects[seg]
        ax.add_patch(Rectangle((sx, sy), sw, sh, facecolor=color, edgecolor="none", zorder=6))


def draw_tl_exercise_number(
    ax: plt.Axes,
    exercise_index: int,
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> None:
    """Draw 2-digit vector exercise index ('00'..'99') inside TL_BOX [21.6, 34.2] x [100.8, 113.4]."""
    if not (0 <= exercise_index <= 99):
        raise ValueError(f"exercise_index must be in [0, 99], got {exercise_index}.")
    c = _cfg_dict(cfg)
    anchor_color = c.get("colors", {}).get("corner_poly", COLOR_ANCHOR)
    text = f"{exercise_index:02d}"

    y0 = 102.1 + offset_y
    digit_h = 10.0
    digit_w = 5.3
    stroke_t = 1.80
    _draw_7seg_digit(ax, text[0], 21.9 + offset_x, y0, digit_w, digit_h, stroke_t, anchor_color)
    _draw_7seg_digit(ax, text[1], 28.6 + offset_x, y0, digit_w, digit_h, stroke_t, anchor_color)


def _rotate_matrix_ccw(mat: List[List[int]], turns: int) -> List[List[int]]:
    res = [row[:] for row in mat]
    for _ in range(turns % 4):
        n = len(res)
        res = [[res[c][n - 1 - r] for c in range(n)] for r in range(n)]
    return res


def _rotate_chamfer_ccw(r: int, c: int, tag: str, turns: int) -> Tuple[int, int, str]:
    tag_map = {"TL": "BL", "BL": "BR", "BR": "TR", "TR": "TL"}
    rr, cc, tt = r, c, tag
    for _ in range(turns % 4):
        rr, cc = 3 - cc, rr
        tt = tag_map[tt]
    return rr, cc, tt


def _matrix_state_tuple(
    mat: List[List[int]],
    chamfer: Tuple[int, int, str],
    turns: int = 0,
) -> Tuple[Tuple[int, ...], Tuple[int, int, str]]:
    rm = _rotate_matrix_ccw(mat, turns)
    rc = _rotate_chamfer_ccw(chamfer[0], chamfer[1], chamfer[2], turns)
    return tuple(v for row in rm for v in row), rc


def _is_single_connected_and_touches_3_edges(mat: List[List[int]]) -> bool:
    ones = [(r, c) for r in range(4) for c in range(4) if mat[r][c] == 1]
    if not ones:
        return False
    visited = {ones[0]}
    stack = [ones[0]]
    while stack:
        r, c = stack.pop()
        for dr, dc in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            nr, nc = r + dr, c + dc
            if 0 <= nr < 4 and 0 <= nc < 4 and mat[nr][nc] == 1 and (nr, nc) not in visited:
                visited.add((nr, nc))
                stack.append((nr, nc))
    if len(visited) != len(ones):
        return False

    touches_top = any(mat[0][c] == 1 for c in range(4))
    touches_bot = any(mat[3][c] == 1 for c in range(4))
    touches_left = any(mat[r][0] == 1 for r in range(4))
    touches_right = any(mat[r][3] == 1 for r in range(4))
    return (int(touches_top) + int(touches_bot) + int(touches_left) + int(touches_right)) >= 3


def _outer_corner_candidates(mat: List[List[int]]) -> List[Tuple[int, int, str]]:
    """Find all outer corners of black cells whose two orthogonal neighbors are empty/outside."""
    candidates: List[Tuple[int, int, str]] = []
    checks = {
        "TL": (-1, 0, 0, -1),
        "TR": (-1, 0, 0, 1),
        "BL": (1, 0, 0, -1),
        "BR": (1, 0, 0, 1),
    }
    for r in range(4):
        for c in range(4):
            if mat[r][c] != 1:
                continue
            for tag, (dr1, dc1, dr2, dc2) in checks.items():
                n1_empty = not (0 <= r + dr1 < 4 and 0 <= c + dc1 < 4 and mat[r + dr1][c + dc1] == 1)
                n2_empty = not (0 <= r + dr2 < 4 and 0 <= c + dc2 < 4 and mat[r + dr2][c + dc2] == 1)
                if n1_empty and n2_empty:
                    candidates.append((r, c, tag))
    return candidates


def rotational_hamming_4x4(mat_a: List[List[int]], mat_b: List[List[int]]) -> int:
    """Minimum Hamming distance across all 4 rotations of mat_b against mat_a."""
    flat_a = [v for row in mat_a for v in row]
    best = 16
    for turns in range(4):
        rb = _rotate_matrix_ccw(mat_b, turns)
        flat_b = [v for row in rb for v in row]
        dist = sum(1 for x, y in zip(flat_a, flat_b) if x != y)
        if dist < best:
            best = dist
    return best


def generate_tr_glyph_4x4(
    ws_id: str,
    seed_code: int,
    used_glyphs: Optional[List[Dict[str, Any]]] = None,
) -> Dict[str, Any]:
    """
    Deterministically generate a 4x4 connected 45-deg chamfered glyph for the TR core box:
      1. popcount in {8, 9}
      2. single 4-connected component touching >= 3 of 4 edges
      3. strict rotational asymmetry under 90/180/270 degree turns
      4. min rotational Hamming distance >= 4 against all previous glyphs in `used_glyphs`
    """
    prior = used_glyphs or []
    nonce = 0
    while nonce < 100000:
        digest = hashlib.sha256(f"TR4X4_V2:{ws_id}:{seed_code}:{nonce}".encode("utf-8")).digest()
        bits16 = (digest[0] << 8) | digest[1]
        popcount = bits16.bit_count()
        if popcount not in (8, 9):
            nonce += 1
            continue

        mat = [[(bits16 >> (15 - (r * 4 + c))) & 1 for c in range(4)] for r in range(4)]
        if not _is_single_connected_and_touches_3_edges(mat):
            nonce += 1
            continue

        cands = _outer_corner_candidates(mat)
        if not cands:
            nonce += 1
            continue

        chamfer = cands[digest[2] % len(cands)]
        rot_states = {_matrix_state_tuple(mat, chamfer, t) for t in range(4)}
        if len(rot_states) < 4:
            nonce += 1
            continue

        ok = True
        for prev in prior:
            prev_mat = prev["matrix"] if isinstance(prev, dict) else prev
            if rotational_hamming_4x4(mat, prev_mat) < 4:
                ok = False
                break
        if ok:
            return {
                "matrix": mat,
                "chamfer": chamfer,
                "nonce": nonce,
                "popcount": popcount,
            }
        nonce += 1

    raise RuntimeError(f"Unable to allocate TR 4x4 glyph for {ws_id} (seed={seed_code}).")


def draw_tr_glyph_4x4(
    ax: plt.Axes,
    glyph_info: Dict[str, Any],
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> None:
    """Draw the 4x4 connected 45-deg chamfered glyph centered in TR_BOX [145.8, 158.4] x [100.8, 113.4]."""
    c = _cfg_dict(cfg)
    anchor_color = c.get("colors", {}).get("corner_poly", COLOR_ANCHOR)

    mat = glyph_info["matrix"]
    ch_r, ch_c, ch_tag = glyph_info["chamfer"]
    cell = 2.85
    chamfer = 1.20
    seam = 0.02

    x_left = 146.4 + offset_x
    y_top = 112.8 + offset_y

    for r in range(4):
        for col in range(4):
            if mat[r][col] != 1:
                continue
            cx0 = x_left + col * cell
            cx1 = cx0 + cell
            cy1 = y_top - r * cell
            cy0 = cy1 - cell

            if col > 0 and mat[r][col - 1] == 1:
                cx0 -= seam
            if col < 3 and mat[r][col + 1] == 1:
                cx1 += seam
            if r > 0 and mat[r - 1][col] == 1:
                cy1 += seam
            if r < 3 and mat[r + 1][col] == 1:
                cy0 -= seam

            if (r, col) == (ch_r, ch_c):
                if ch_tag == "TL":
                    verts = [(cx0 + chamfer, cy1), (cx1, cy1), (cx1, cy0), (cx0, cy0), (cx0, cy1 - chamfer)]
                elif ch_tag == "TR":
                    verts = [(cx0, cy1), (cx1 - chamfer, cy1), (cx1, cy1 - chamfer), (cx1, cy0), (cx0, cy0)]
                elif ch_tag == "BR":
                    verts = [(cx0, cy1), (cx1, cy1), (cx1, cy0 + chamfer), (cx1 - chamfer, cy0), (cx0, cy0)]
                else:
                    verts = [(cx0, cy1), (cx1, cy1), (cx1, cy0), (cx0 + chamfer, cy0), (cx0, cy0 + chamfer)]
            else:
                verts = [(cx0, cy1), (cx1, cy1), (cx1, cy0), (cx0, cy0)]

            ax.add_patch(MplPolygon(verts, closed=True, facecolor=anchor_color, edgecolor="none", zorder=6))


def draw_bl_splitcode_18bit(
    ax: plt.Axes,
    bl_encoded: Dict[str, Any],
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> None:
    """
    Draw clean 18-bit two-tier BL SplitCode inside BL_BOX [21.6, 34.2] x [21.6, 34.2]:
      - top9: y in [28.70, 33.50]
      - bot9: y in [22.30, 27.10]
      - W_row = 12.60 mm, N = 12.60 / (9 + ones_count), even idx -> black rectangle, odd idx -> gap.
    """
    c = _cfg_dict(cfg)
    anchor_color = c.get("colors", {}).get("corner_poly", COLOR_ANCHOR)

    w_row = 12.60
    h_row = 4.80
    x_start = 21.60 + offset_x

    rows = [
        (bl_encoded["top9"], 28.70 + offset_y),
        (bl_encoded["bot9"], 22.30 + offset_y),
    ]
    for bits9, y_bot in rows:
        k = bits9.count("1")
        unit_w = w_row / float(9 + k)
        cursor_x = x_start
        for idx, bit in enumerate(bits9):
            seg_w = unit_w * (2.0 if bit == "1" else 1.0)
            if idx % 2 == 0:
                ax.add_patch(
                    Rectangle(
                        (cursor_x, y_bot),
                        seg_w,
                        h_row,
                        facecolor=anchor_color,
                        edgecolor="none",
                        zorder=6,
                    )
                )
            cursor_x += seg_w


def draw_br_orientation_lock(
    ax: plt.Axes,
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> None:
    """Draw the fixed 360-deg orientation lock inside BR_BOX [145.8, 158.4] x [21.6, 34.2] + '▲ HƯỚNG ĐẶT'."""
    c = _cfg_dict(cfg)
    anchor_color = c.get("colors", {}).get("corner_poly", COLOR_ANCHOR)
    bg_color = c.get("colors", {}).get("background", COLOR_BG)

    outer_pts = [
        (149.5 + offset_x, 33.3 + offset_y),
        (157.5 + offset_x, 33.3 + offset_y),
        (157.5 + offset_x, 22.5 + offset_y),
        (146.7 + offset_x, 22.5 + offset_y),
        (146.7 + offset_x, 30.5 + offset_y),
    ]
    ax.add_patch(MplPolygon(outer_pts, closed=True, facecolor=anchor_color, edgecolor="none", zorder=6))

    ax.add_patch(
        Rectangle(
            (149.3 + offset_x, 25.1 + offset_y),
            5.60,
            5.60,
            facecolor=bg_color,
            edgecolor="none",
            zorder=7,
        )
    )

    cx = 152.1 + offset_x
    cy = 27.9 + offset_y
    arm_len = 3.60
    bar_t = 0.90
    ax.add_patch(
        Rectangle(
            (cx - arm_len / 2.0, cy - bar_t / 2.0),
            arm_len,
            bar_t,
            facecolor=anchor_color,
            edgecolor="none",
            zorder=8,
        )
    )
    ax.add_patch(
        Rectangle(
            (cx - bar_t / 2.0, cy - arm_len / 2.0),
            bar_t,
            arm_len,
            facecolor=anchor_color,
            edgecolor="none",
            zorder=8,
        )
    )

    ax.text(
        137.5 + offset_x,
        16.5 + offset_y,
        "▲ HƯỚNG ĐẶT",
        fontsize=7.0,
        fontweight="bold",
        color=anchor_color,
        ha="right",
        va="bottom",
        zorder=7,
    )


def draw_a15_universal_v2_corners(
    ax: plt.Axes,
    ws_id: str,
    exercise_index: int,
    seed_code: int,
    bl_encoded: Dict[str, Any],
    tr_glyph: Dict[str, Any],
    cfg: GlobalConfig | Dict[str, Any],
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> Dict[str, Any]:
    """Render all 4 clean A1.5-Universal v2 corners and return corner metadata."""
    l_steps = draw_stepped_l_frames(ax, ws_id, seed_code, cfg, offset_x=offset_x, offset_y=offset_y)
    draw_tl_exercise_number(ax, exercise_index, cfg, offset_x=offset_x, offset_y=offset_y)
    draw_tr_glyph_4x4(ax, tr_glyph, cfg, offset_x=offset_x, offset_y=offset_y)
    draw_bl_splitcode_18bit(ax, bl_encoded, cfg, offset_x=offset_x, offset_y=offset_y)
    draw_br_orientation_lock(ax, cfg, offset_x=offset_x, offset_y=offset_y)
    return {
        "l_steps": l_steps,
        "tr_glyph": tr_glyph,
        "bl_encoded": bl_encoded,
    }
