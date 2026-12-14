from __future__ import annotations

import copy
from pathlib import Path
from typing import Any, Dict, List, Optional, Tuple

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Circle, Rectangle
from PIL import Image

from src.bl_barcode import encode_bl_18bit
from src.graph_plotter import draw_target_content, draw_verification_ruler
from src.schemas import (
    A4_HEIGHT_MM,
    A4_WIDTH_MM,
    MM_PER_INCH,
    PipelineConfig,
    compute_plot_layout,
)

CAD_BLUE = "#1D4ED8"
CAD_MARGIN_FILL = "#DBEAFE"
CAD_MARGIN_EDGE = "#3B82F6"
CAD_RED = "#DC2626"
CAD_TEAL = "#0F766E"
CAD_SLATE = "#64748B"

_LABEL_BBOX = dict(facecolor="white", edgecolor="none", pad=0.6, alpha=0.9)


def _as_dict(model_or_dict: Any) -> Dict[str, Any]:
    return model_or_dict.model_dump() if hasattr(model_or_dict, "model_dump") else model_or_dict


def _configure_fonts() -> None:
    plt.rcParams["font.family"] = "DejaVu Sans"
    plt.rcParams["mathtext.fontset"] = "dejavusans"


def _draw_dim_arrow(
    ax: plt.Axes,
    p1: Tuple[float, float],
    p2: Tuple[float, float],
    label: str,
    color: str,
    *,
    label_pos: Optional[Tuple[float, float]] = None,
    rotation: float = 0.0,
    fontsize: float = 7.0,
    fontweight: str = "normal",
    ha: str = "center",
    va: str = "center",
    lw: float = 0.75,
    zorder: int = 9,
) -> None:
    """Draw a double-headed CAD dimension arrow and an opaque-backed label."""
    ax.annotate(
        "",
        xy=p2,
        xytext=p1,
        arrowprops=dict(arrowstyle="<->", color=color, lw=lw, mutation_scale=8, shrinkA=0, shrinkB=0),
        zorder=zorder,
    )
    lx, ly = label_pos if label_pos is not None else ((p1[0] + p2[0]) / 2.0, (p1[1] + p2[1]) / 2.0)
    ax.text(
        lx,
        ly,
        label,
        fontsize=fontsize,
        fontweight=fontweight,
        color=color,
        rotation=rotation,
        ha=ha,
        va=va,
        bbox=_LABEL_BBOX,
        zorder=zorder + 1,
    )


def _pick_reference_exercise(config: PipelineConfig) -> Dict[str, Any]:
    """Return a spec-mode copy (index=0, poe_mode=0, ws_id='WS-00') of the first math exercise."""
    for ex in config.exercises:
        if ex.math is not None:
            ex_dict = _as_dict(ex)
            ex_dict["ws_id"] = "WS-00"
            ex_dict["index"] = 0
            ex_dict["seed_code"] = 100
            if ex_dict.get("bl_meta"):
                ex_dict["bl_meta"]["poe_mode"] = 0
            return ex_dict
    raise ValueError("Cannot render WS-00 spec blueprint: no exercise with `math` configured.")


def draw_ws00_blueprint(
    ax: plt.Axes,
    config: PipelineConfig,
    *,
    offset_x: float = 0.0,
    offset_y: float = 0.0,
) -> Dict[str, Any]:
    """
    Draw the WS-00 physical specification blueprint for A1.5-Universal v2
    (180x135 mm target + CAD annotations) at (offset_x, offset_y) mm.
    """
    c = _as_dict(config.global_config)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    margin = float(c["safety_margin_mm"])
    unit = float(c["unit_scale_mm"])

    def tx(x: float) -> float:
        return offset_x + x

    def ty(y: float) -> float:
        return offset_y + y

    # 1. Translucent safety-margin ring (4 strips around 150x105 mm core box)
    margin_strips = [
        (0.0, h_mm - margin, w_mm, margin),
        (0.0, 0.0, w_mm, margin),
        (0.0, margin, margin, h_mm - 2.0 * margin),
        (w_mm - margin, margin, margin, h_mm - 2.0 * margin),
    ]
    for sx, sy, sw, sh in margin_strips:
        ax.add_patch(
            Rectangle(
                (tx(sx), ty(sy)),
                sw,
                sh,
                facecolor=CAD_MARGIN_FILL,
                edgecolor="none",
                alpha=0.45,
                zorder=1,
            )
        )

    ax.add_patch(
        Rectangle(
            (tx(margin), ty(margin)),
            w_mm - 2.0 * margin,
            h_mm - 2.0 * margin,
            facecolor="none",
            edgecolor=CAD_MARGIN_EDGE,
            linewidth=0.8,
            linestyle="--",
            zorder=2,
        )
    )
    ax.add_patch(
        Rectangle(
            (tx(0.0), ty(0.0)),
            w_mm,
            h_mm,
            facecolor="none",
            edgecolor=CAD_BLUE,
            linewidth=1.1,
            zorder=3,
        )
    )

    # 2. Render reference A1.5-Universal v2 target as WS-00
    sample_ex = _pick_reference_exercise(config)
    blueprint_cfg = copy.deepcopy(c)
    blueprint_cfg["show_region_h"] = False
    draw_target_content(ax, sample_ex, blueprint_cfg, offset_x=offset_x, offset_y=offset_y)

    m = sample_ex["math"]
    unit = float(sample_ex.get("unit_scale_mm") or m.get("unit_scale_mm") or unit)
    layout = compute_plot_layout(m["x_axis_range"], m["y_axis_range"], c, unit_scale_mm=unit)
    ox = layout["x_origin_mm"]
    oy = layout["y_origin_mm"]
    px0, px1 = layout["plot_x0_mm"], layout["plot_x1_mm"]
    py0, py1 = layout["plot_y0_mm"], layout["plot_y1_mm"]
    pw, ph = px1 - px0, py1 - py0

    cx, cy = w_mm / 2.0, h_mm / 2.0
    dx_mm = ox - cx
    dz_mm = oy - cy
    dx_m = dx_mm / 1000.0
    dz_m = dz_mm / 1000.0
    margin_pct = (margin / w_mm) * 100.0

    # 3. Total Target Width & Height
    for wx in (0.0, w_mm):
        ax.plot([tx(wx), tx(wx)], [ty(h_mm), ty(h_mm + 7.0)], color=CAD_BLUE, lw=0.6, zorder=8)
    _draw_dim_arrow(
        ax,
        (tx(0.0), ty(h_mm + 5.5)),
        (tx(w_mm), ty(h_mm + 5.5)),
        f"Target Width = {w_mm:.1f} mm ({w_mm / 1000.0:.3f} m)",
        CAD_BLUE,
        label_pos=(tx(cx), ty(h_mm + 8.0)),
        fontsize=7.6,
        fontweight="bold",
        va="bottom",
    )

    for wy in (0.0, h_mm):
        ax.plot([tx(0.0), tx(-7.0)], [ty(wy), ty(wy)], color=CAD_BLUE, lw=0.6, zorder=8)
    _draw_dim_arrow(
        ax,
        (tx(-5.5), ty(0.0)),
        (tx(-5.5), ty(h_mm)),
        f"Target Height = {h_mm:.1f} mm ({h_mm / 1000.0:.3f} m)",
        CAD_BLUE,
        label_pos=(tx(-8.0), ty(cy)),
        rotation=90.0,
        fontsize=7.6,
        fontweight="bold",
        ha="right",
    )

    # 4. Vuforia >8% safety margin dimensions
    _draw_dim_arrow(
        ax,
        (tx(cx), ty(h_mm - margin)),
        (tx(cx), ty(h_mm)),
        f"Margin = {margin:.1f} mm ({margin_pct:.2f}% > 8%)",
        CAD_MARGIN_EDGE,
        label_pos=(tx(cx + 2.2), ty(h_mm - margin / 2.0)),
        fontsize=6.9,
        fontweight="bold",
        ha="left",
    )
    _draw_dim_arrow(
        ax,
        (tx(0.0), ty(cy)),
        (tx(margin), ty(cy)),
        f"Margin {margin:.1f} mm",
        CAD_MARGIN_EDGE,
        label_pos=(tx(margin + 2.0), ty(cy + 14.0)),
        fontsize=6.6,
        ha="left",
    )

    # 5. Plot Box outline
    ax.add_patch(
        Rectangle(
            (tx(px0), ty(py0)),
            pw,
            ph,
            facecolor="none",
            edgecolor=CAD_SLATE,
            linewidth=0.8,
            linestyle=":",
            zorder=4,
        )
    )
    ax.text(
        tx(px1),
        ty(py1 + 1.2),
        f"Plot Box: {pw:.1f} × {ph:.1f} mm",
        fontsize=6.6,
        color=CAD_SLATE,
        ha="right",
        va="bottom",
        bbox=_LABEL_BBOX,
        zorder=9,
    )

    # 6. Center C, Origin O, and Unity Offset
    ax.plot([tx(cx - 2.2), tx(cx + 2.2)], [ty(cy), ty(cy)], color=CAD_RED, lw=0.85, zorder=8)
    ax.plot([tx(cx), tx(cx)], [ty(cy - 2.2), ty(cy + 2.2)], color=CAD_RED, lw=0.85, zorder=8)
    ax.plot([tx(cx), tx(ox)], [ty(cy), ty(oy)], color=CAD_RED, lw=0.75, ls="--", zorder=8)
    ax.text(
        tx(cx + 2.0),
        ty(cy + 1.8),
        f"Center C ({cx:.1f}, {cy:.1f})",
        fontsize=6.6,
        fontweight="bold",
        color=CAD_RED,
        ha="left",
        va="bottom",
        bbox=_LABEL_BBOX,
        zorder=10,
    )

    ax.add_patch(Circle((tx(ox), ty(oy)), radius=1.6, facecolor="none", edgecolor=CAD_RED, lw=1.0, zorder=9))
    ax.annotate(
        f"O ({ox:.1f}, {oy:.1f}) mm",
        xy=(tx(ox), ty(oy)),
        xytext=(tx(ox - 10.0), ty(oy + 9.0)),
        fontsize=6.8,
        fontweight="bold",
        color=CAD_RED,
        ha="right",
        va="center",
        bbox=_LABEL_BBOX,
        arrowprops=dict(arrowstyle="->", color=CAD_RED, lw=0.7),
        zorder=10,
    )

    ax.text(
        tx(cx + 2.0),
        ty(h_mm - margin - 11.5),
        f"Unity Offset (C → O):\nΔX = {dx_mm:+.1f} mm ({dx_m:+.4f} m)\nΔZ = {dz_mm:+.1f} mm ({dz_m:+.4f} m)",
        fontsize=6.4,
        fontweight="bold",
        color=CAD_RED,
        ha="center",
        va="top",
        bbox=dict(facecolor="white", edgecolor=CAD_RED, lw=0.6, pad=1.3, alpha=0.92),
        zorder=10,
    )

    # 7. Parametric v2 Corner Core Boxes (12.6 x 12.6 mm) & Bold Edge Widget callouts
    ax.annotate(
        "V2 L-Frame 24.5 mm\nInner 0.75 mm\nCore Box 12.6×12.6 mm",
        xy=(tx(w_mm - margin - 6.0), ty(h_mm - margin - 14.0)),
        xytext=(tx(w_mm - margin - 2.0), ty(h_mm - margin - 27.5)),
        fontsize=6.1,
        color=CAD_TEAL,
        ha="right",
        va="top",
        bbox=dict(facecolor="white", edgecolor=CAD_TEAL, lw=0.6, pad=1.2, alpha=0.92),
        arrowprops=dict(arrowstyle="->", color=CAD_TEAL, lw=0.7),
        zorder=10,
    )
    ax.annotate(
        "BL SplitCode 18-bit (9+9)\nTop9: ID | Bot9: Math+CRC3",
        xy=(tx(28.0), ty(28.0)),
        xytext=(tx(41.5), ty(35.0)),
        fontsize=6.2,
        color=CAD_TEAL,
        ha="left",
        va="center",
        bbox=dict(facecolor="white", edgecolor=CAD_TEAL, lw=0.6, pad=1.3, alpha=0.92),
        arrowprops=dict(arrowstyle="->", color=CAD_TEAL, lw=0.7),
        zorder=10,
    )
    ax.annotate(
        "3 Cụm Biên Nét Đậm (0.85 mm)",
        xy=(tx(162.5), ty(67.5)),
        xytext=(tx(141.0), ty(43.0)),
        fontsize=6.2,
        color=CAD_TEAL,
        ha="right",
        va="center",
        bbox=dict(facecolor="white", edgecolor=CAD_TEAL, lw=0.6, pad=1.3, alpha=0.92),
        arrowprops=dict(arrowstyle="->", color=CAD_TEAL, lw=0.7),
        zorder=10,
    )

    return {
        "targetWidthMm": w_mm,
        "targetHeightMm": h_mm,
        "safetyMarginMm": margin,
        "originTargetMm": [round(ox, 3), round(oy, 3)],
        "unityOffsetMeters": {"x": round(dx_m, 6), "z": round(dz_m, 6)},
    }


def _draw_table(
    ax: plt.Axes,
    x0: float,
    y_top: float,
    col_widths: List[float],
    headers: List[str],
    rows: List[List[str]],
    *,
    row_h: float = 5.4,
    header_h: float = 6.0,
    fontsize: float = 6.9,
    col_aligns: Optional[List[str]] = None,
) -> float:
    """Draw a clean vector table on `ax` and return the bottom y coordinate."""
    total_w = sum(col_widths)
    aligns = col_aligns or ["center"] * len(col_widths)

    def draw_row(y_hi: float, h: float, cells: List[str], *, fill: str, bold: bool) -> None:
        ax.add_patch(Rectangle((x0, y_hi - h), total_w, h, facecolor=fill, edgecolor="#CBD5E1", lw=0.55, zorder=2))
        cx = x0
        for idx, (cw, text, align) in enumerate(zip(col_widths, cells, aligns)):
            if idx > 0:
                ax.plot([cx, cx], [y_hi - h, y_hi], color="#CBD5E1", lw=0.5, zorder=3)
            pad = 1.2
            tx_pos = cx + pad if align == "left" else (cx + cw - pad if align == "right" else cx + cw / 2.0)
            ax.text(
                tx_pos,
                y_hi - h / 2.0,
                text,
                fontsize=fontsize,
                fontweight="bold" if bold else "normal",
                color="#1E293B",
                ha=align,
                va="center",
                zorder=4,
            )
            cx += cw

    draw_row(y_top, header_h, headers, fill="#DBEAFE", bold=True)
    y_curr = y_top - header_h
    for r_idx, row in enumerate(rows):
        fill = "#FFFFFF" if r_idx % 2 == 0 else "#F8FAFC"
        draw_row(y_curr, row_h, row, fill=fill, bold=False)
        y_curr -= row_h
    return y_curr


def draw_ws00_a4_page(
    config: PipelineConfig,
    manifest_entries: Optional[List[Dict[str, Any]]] = None,
) -> plt.Figure:
    """Render 210x297 mm A4 spec sheet with 1:1 WS-00 blueprint + param & offset tables + 5cm ruler."""
    _configure_fonts()
    c = _as_dict(config.global_config)
    colors = c["colors"]
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    margin = float(c["safety_margin_mm"])
    dpi = int(c["dpi"])

    fig = plt.figure(figsize=(A4_WIDTH_MM / MM_PER_INCH, A4_HEIGHT_MM / MM_PER_INCH), facecolor=colors["background"])
    ax = fig.add_axes([0.0, 0.0, 1.0, 1.0])
    ax.set_xlim(0.0, A4_WIDTH_MM)
    ax.set_ylim(0.0, A4_HEIGHT_MM)
    ax.set_aspect("equal")
    ax.axis("off")

    ax.text(
        105.0,
        290.5,
        "BẢN VẼ KỸ THUẬT & THÔNG SỐ MARKER AR (WS-00 — A1.5-UNIVERSAL V2)",
        fontsize=11.4,
        fontweight="bold",
        color=colors["text"],
        ha="center",
        va="top",
    )
    ax.plot([15.0, 195.0], [283.5, 283.5], color="#CBD5E1", lw=0.7)

    target_x0 = (A4_WIDTH_MM - w_mm) / 2.0
    target_y0 = 132.0
    draw_ws00_blueprint(ax, config, offset_x=target_x0, offset_y=target_y0)

    ax.plot([15.0, 195.0], [125.0, 125.0], color="#94A3B8", lw=0.7, ls="--")

    px_w = int(round((w_mm / MM_PER_INCH) * dpi))
    px_h = int(round((h_mm / MM_PER_INCH) * dpi))
    margin_pct = (margin / w_mm) * 100.0
    core_w, core_h = w_mm - 2.0 * margin, h_mm - 2.0 * margin

    ax.text(
        15.0,
        122.2,
        "1. CẤU TRÚC A1.5-UNIVERSAL V2 & BL SPLITCODE 18-BIT (9+9)",
        fontsize=8.6,
        fontweight="bold",
        color=colors["text"],
        ha="left",
        va="top",
    )
    t1_rows = [
        [
            "Kích thước Target",
            f"{w_mm:.1f} × {h_mm:.1f} mm ({w_mm / 1000.0:.3f} × {h_mm / 1000.0:.3f} m)",
            "Độ phân giải & Lề",
            f"{dpi} DPI ({px_w}×{px_h} px) | Lề {margin:.1f} mm ({margin_pct:.2f}%)",
        ],
        [
            "Khung L & Lõi Góc",
            f"L_arm=24.5 mm, chỉ trong 0.75 mm | Lõi {core_w:.0f}×{core_h:.0f} mm",
            "4 Hộp Lõi (12.6 mm)",
            "TL: Số 01–99 | TR: 4×4 vát 45° | BL: 18-bit | BR: + 360°",
        ],
        [
            "BL SplitCode 18-bit",
            "Top9: poe(1)+bai(5)+multi(1)+reg(2) | Bot9: fam(3)+pi(1)+b(2)+CRC3",
            "3 Cụm Biên (0.85 mm)",
            "Trái: 1 đv=..cm | Dưới: 0-0.5-1-2-4 cm | Phải: Mốc tọa độ",
        ],
    ]
    y_after_t1 = _draw_table(
        ax,
        15.0,
        117.0,
        [31.0, 62.0, 31.0, 56.0],
        ["Thành phần", "Thông số", "Thành phần", "Thông số"],
        t1_rows,
        row_h=5.2,
        header_h=5.4,
        fontsize=6.1,
        col_aligns=["left", "left", "left", "left"],
    )

    t2_title_y = y_after_t1 - 4.0
    ax.text(
        15.0,
        t2_title_y,
        "2. BẢNG TỌA ĐỘ GỐC O, TỈ LỆ & UNITY OFFSET THEO TỪNG PHIẾU",
        fontsize=8.6,
        fontweight="bold",
        color=colors["text"],
        ha="left",
        va="top",
    )

    manifest_by_id = {m["ws_id"]: m for m in (manifest_entries or [])}
    t2_rows: List[List[str]] = []
    for ex in config.exercises:
        entry = manifest_by_id.get(ex.ws_id)
        if entry is not None:
            ox_mm, oy_mm = entry["originTargetMm"]
            dx_m = entry["originOffsetMeters"]["x"]
            dz_m = entry["originOffsetMeters"]["z"]
            unit_m = entry["unitScaleMeters"]
            bl_code = entry.get("bl_code18", "—")
        elif ex.math is not None:
            unit_mm = ex.resolve_unit_scale_mm(config.global_config)
            layout = compute_plot_layout(ex.math.x_axis_range, ex.math.y_axis_range, c, unit_scale_mm=unit_mm)
            ox_mm, oy_mm = layout["x_origin_mm"], layout["y_origin_mm"]
            dx_m = (ox_mm - w_mm / 2.0) / 1000.0
            dz_m = (oy_mm - h_mm / 2.0) / 1000.0
            unit_m = unit_mm / 1000.0
            if ex.bl_meta:
                bl_code = encode_bl_18bit(
                    ex.bl_meta.poe_mode,
                    ex.index,
                    ex.bl_meta.multi_curve,
                    ex.bl_meta.region_type,
                    ex.bl_meta.func_family,
                    ex.bl_meta.pi_flag,
                    ex.bl_meta.b_code,
                )["code18"]
            else:
                bl_code = "—"
        else:
            ox_mm, oy_mm = w_mm / 2.0, h_mm / 2.0
            dx_m, dz_m = 0.0, 0.0
            unit_m = config.global_config.unit_scale_mm / 1000.0
            bl_code = "—"

        fn_label = f"${ex.math.label_latex}$" if (ex.math and not ex.math.label_latex.startswith("$")) else (ex.math.label_latex if ex.math else "—")
        t2_rows.append([
            ex.ws_id,
            str(bl_code),
            fn_label,
            f"{unit_m:.3f} m",
            f"({ox_mm:.1f}, {oy_mm:.1f})",
            f"({dx_m:+.4f}, {dz_m:+.4f})",
        ])

    t2_top_y = t2_title_y - 5.0
    avail_h = max(25.0, t2_top_y - 20.0)
    row_h = min(6.4, (avail_h - 6.0) / max(1, len(t2_rows)))
    _draw_table(
        ax,
        15.0,
        t2_top_y,
        [16.0, 34.0, 48.0, 20.0, 26.0, 36.0],
        ["Mã bài", "BL SplitCode 18-bit", "Hàm số", "unitScale", "O (x, y) mm", "Unity Offset (ΔX, ΔZ) m"],
        t2_rows,
        row_h=row_h,
        header_h=5.8,
        fontsize=6.3,
        col_aligns=["center", "center", "center", "center", "center", "center"],
    )

    ax.plot([15.0, 195.0], [14.5, 14.5], color="#DDDDDD", lw=0.6)
    draw_verification_ruler(ax, "Toán 12 AR • Bản vẽ kỹ thuật WS-00 (A1.5-Universal v2)", colors)
    return fig


def export_ws00_spec(
    config: PipelineConfig,
    manifest_entries: List[Dict[str, Any]],
    spec_dir: Path,
) -> Dict[str, Path]:
    """Export out/spec/WS-00.svg, WS-00.png (300 DPI RGB), and WS-00_A4.pdf."""
    _configure_fonts()
    spec_dir.mkdir(parents=True, exist_ok=True)

    c = _as_dict(config.global_config)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    dpi = int(c["dpi"])
    bg = c["colors"]["background"]

    pad_mm = 22.0
    canvas_w = w_mm + 2.0 * pad_mm
    canvas_h = h_mm + 2.0 * pad_mm
    expected_px = (int(round((canvas_w / MM_PER_INCH) * dpi)), int(round((canvas_h / MM_PER_INCH) * dpi)))

    fig = plt.figure(figsize=(canvas_w / MM_PER_INCH, canvas_h / MM_PER_INCH), dpi=dpi, facecolor=bg)
    ax = fig.add_axes([0.0, 0.0, 1.0, 1.0])
    ax.set_xlim(0.0, canvas_w)
    ax.set_ylim(0.0, canvas_h)
    ax.set_aspect("equal")
    ax.axis("off")

    draw_ws00_blueprint(ax, config, offset_x=pad_mm, offset_y=pad_mm)

    svg_path = spec_dir / "WS-00.svg"
    png_path = spec_dir / "WS-00.png"
    fig.savefig(svg_path, format="svg", facecolor=bg)
    fig.savefig(png_path, format="png", dpi=dpi, facecolor=bg)
    plt.close(fig)

    with Image.open(png_path) as img:
        rgb = img.convert("RGB")
        if rgb.size != expected_px:
            rgb = rgb.resize(expected_px, Image.Resampling.LANCZOS)
        rgb.save(png_path, format="PNG", dpi=(dpi, dpi), optimize=True)

    fig_a4 = draw_ws00_a4_page(config, manifest_entries)
    pdf_path = spec_dir / "WS-00_A4.pdf"
    fig_a4.savefig(pdf_path, format="pdf", facecolor=bg)
    plt.close(fig_a4)

    return {"svg": svg_path, "png": png_path, "pdf": pdf_path}
