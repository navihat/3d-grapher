from __future__ import annotations

import json
from pathlib import Path
from typing import Any, Dict, List, Optional, Tuple

import matplotlib
matplotlib.use("Agg")
from matplotlib.backends.backend_pdf import PdfPages
import matplotlib.pyplot as plt
from PIL import Image

from src.corner_a15 import generate_tr_glyph_4x4
from src.graph_plotter import draw_target_content, draw_verification_ruler
from src.schemas import (
    A4_HEIGHT_MM,
    A4_WIDTH_MM,
    ExerciseConfig,
    GlobalConfig,
    MM_PER_INCH,
    PipelineConfig,
)
from src.spec_sheet import export_ws00_spec


def configure_matplotlib_fonts() -> None:
    """Configure bundled DejaVu Sans fonts with full Vietnamese + mathtext coverage."""
    plt.rcParams["font.family"] = "DejaVu Sans"
    plt.rcParams["mathtext.fontset"] = "dejavusans"


def _as_dict(model_or_dict: Any) -> Dict[str, Any]:
    return model_or_dict.model_dump() if hasattr(model_or_dict, "model_dump") else model_or_dict


def export_target_files(
    ex: ExerciseConfig | Dict[str, Any],
    cfg: GlobalConfig | Dict[str, Any],
    targets_dir: Path,
    *,
    tr_glyph: Optional[Dict[str, Any]] = None,
    used_tr_glyphs: Optional[List[Dict[str, Any]]] = None,
) -> Tuple[Path, Dict[str, Any]]:
    """Export 300 DPI RGB 24-bit PNG and pure vector SVG target files."""
    configure_matplotlib_fonts()
    c = _as_dict(cfg)
    e = _as_dict(ex)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    dpi = int(c["dpi"])
    expected_px = (int(round(w_mm / MM_PER_INCH * dpi)), int(round(h_mm / MM_PER_INCH * dpi)))

    fig = plt.figure(figsize=(w_mm / MM_PER_INCH, h_mm / MM_PER_INCH), dpi=dpi, facecolor=c["colors"]["background"])
    ax = fig.add_axes([0.0, 0.0, 1.0, 1.0])
    ax.set_xlim(0.0, w_mm)
    ax.set_ylim(0.0, h_mm)
    ax.set_aspect("equal")
    ax.axis("off")

    calib = draw_target_content(
        ax,
        e,
        c,
        tr_glyph=tr_glyph,
        used_tr_glyphs=used_tr_glyphs,
        offset_x=0.0,
        offset_y=0.0,
    )

    svg_path = targets_dir / f"{e['ws_id']}.svg"
    png_path = targets_dir / f"{e['ws_id']}.png"

    fig.savefig(svg_path, format="svg", facecolor=c["colors"]["background"])
    fig.savefig(png_path, format="png", dpi=dpi, facecolor=c["colors"]["background"])
    plt.close(fig)

    with Image.open(png_path) as img:
        rgb = img.convert("RGB")
        if rgb.size != expected_px:
            rgb = rgb.resize(expected_px, Image.Resampling.LANCZOS)
        rgb.save(png_path, format="PNG", dpi=(dpi, dpi), optimize=True)

    return png_path, calib


def draw_a4_print_page(
    ex: ExerciseConfig | Dict[str, Any],
    cfg: GlobalConfig | Dict[str, Any],
    tr_glyph: Dict[str, Any],
) -> plt.Figure:
    """
    Render a clean 1:1 A4 print sheet (210x297 mm) containing:
      - Exact 180x135 mm A1.5-Universal v2 marker centered at (15.0, 81.0) mm
      - Outer corner crop marks (strictly outside the 180x135 mm marker)
      - 5.0 cm print-scale verification ruler at the bottom (no POE text)
    """
    configure_matplotlib_fonts()
    c = _as_dict(cfg)
    e = _as_dict(ex)
    colors = c["colors"]
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])

    fig = plt.figure(figsize=(A4_WIDTH_MM / MM_PER_INCH, A4_HEIGHT_MM / MM_PER_INCH), facecolor=colors["background"])
    ax = fig.add_axes([0.0, 0.0, 1.0, 1.0])
    ax.set_xlim(0.0, A4_WIDTH_MM)
    ax.set_ylim(0.0, A4_HEIGHT_MM)
    ax.set_aspect("equal")
    ax.axis("off")

    x0 = (A4_WIDTH_MM - w_mm) / 2.0
    y0 = (A4_HEIGHT_MM - h_mm) / 2.0

    ax.text(
        A4_WIDTH_MM / 2.0,
        y0 + h_mm + 16.0,
        f"PHIẾU MARKER AR IN TỈ LỆ 1:1 — {e['ws_id']} ({w_mm:.0f} × {h_mm:.0f} mm)",
        fontsize=10.5,
        fontweight="bold",
        color=colors["text"],
        ha="center",
        va="bottom",
    )
    ax.text(
        A4_WIDTH_MM / 2.0,
        y0 + h_mm + 10.0,
        "In 100% Actual Size (không Fit to Page) • Cắt theo dấu góc ngoài khung 180 × 135 mm",
        fontsize=8.0,
        color=colors["muted"],
        ha="center",
        va="bottom",
    )

    draw_target_content(ax, e, c, tr_glyph=tr_glyph, offset_x=x0, offset_y=y0)

    # Outer crop marks strictly outside the 180x135 mm target boundary
    gap = 1.5
    tick = 4.5
    crop_color = "#888888"
    for cx, dx in ((x0, -1.0), (x0 + w_mm, 1.0)):
        for cy, dy in ((y0, -1.0), (y0 + h_mm, 1.0)):
            ax.plot([cx + dx * gap, cx + dx * (gap + tick)], [cy, cy], color=crop_color, lw=0.6)
            ax.plot([cx, cx], [cy + dy * gap, cy + dy * (gap + tick)], color=crop_color, lw=0.6)

    ax.plot([15.0, 195.0], [14.5, 14.5], color="#DDDDDD", lw=0.6)
    draw_verification_ruler(ax, f"A1.5-Universal v2 • {e['ws_id']}", colors)
    return fig


def export_all(
    config: PipelineConfig,
    out_dir: Path,
) -> Dict[str, Any]:
    """Export all A1.5-Universal v2 PNG/SVG targets, 1:1 A4 PDFs, Unity manifest, and WS-00 spec."""
    configure_matplotlib_fonts()
    targets_dir = out_dir / "targets"
    print_dir = out_dir / "print"
    unity_dir = out_dir / "unity"
    for d in (targets_dir, print_dir, unity_dir):
        d.mkdir(parents=True, exist_ok=True)

    cfg = config.global_config
    png_paths: List[Path] = []
    svg_paths: List[Path] = []
    pdf_paths: List[Path] = []
    manifest_entries: List[Dict[str, Any]] = []
    used_tr_glyphs: List[Dict[str, Any]] = []
    allocated_tr_glyphs: List[Dict[str, Any]] = []

    for ex in config.exercises:
        tr_glyph = generate_tr_glyph_4x4(ex.ws_id, ex.seed_code, used_glyphs=used_tr_glyphs)
        used_tr_glyphs.append(tr_glyph)
        allocated_tr_glyphs.append(tr_glyph)

        png_path, calib = export_target_files(ex, cfg, targets_dir, tr_glyph=tr_glyph)
        png_paths.append(png_path)
        svg_paths.append(targets_dir / f"{ex.ws_id}.svg")
        manifest_entries.append(calib)

        fig_a4 = draw_a4_print_page(ex, cfg, tr_glyph=tr_glyph)
        pdf_path = print_dir / f"{ex.ws_id}_A4.pdf"
        fig_a4.savefig(pdf_path, format="pdf", facecolor=cfg.colors.background)
        plt.close(fig_a4)
        pdf_paths.append(pdf_path)

    combined_pdf_path = print_dir / "All_Worksheets_A4.pdf"
    with PdfPages(combined_pdf_path) as bundle:
        for ex, tr_glyph in zip(config.exercises, allocated_tr_glyphs):
            fig_a4 = draw_a4_print_page(ex, cfg, tr_glyph=tr_glyph)
            bundle.savefig(fig_a4, facecolor=cfg.colors.background)
            plt.close(fig_a4)

    manifest_path = unity_dir / "manifest.json"
    manifest_payload = {
        "schemaVersion": "1.0",
        "cornerStyle": cfg.corner_style,
        "vuforiaTargetWidthMeters": round(cfg.target_width_mm / 1000.0, 4),
        "worksheets": manifest_entries,
    }
    manifest_path.write_text(json.dumps(manifest_payload, indent=2, ensure_ascii=False), encoding="utf-8")

    spec_paths = export_ws00_spec(config, manifest_entries, out_dir / "spec")

    return {
        "png_paths": png_paths,
        "svg_paths": svg_paths,
        "pdf_paths": pdf_paths,
        "combined_pdf_path": combined_pdf_path,
        "manifest_path": manifest_path,
        "manifest_entries": manifest_entries,
        "spec_paths": spec_paths,
    }
