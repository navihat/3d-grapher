from __future__ import annotations

import copy
import json
import math
from pathlib import Path
import re

import numpy as np
from PIL import Image
import pytest
from pydantic import ValidationError

from src.bl_barcode import bl_hamming_distance, decode_bl_18bit, encode_bl_18bit
from src.cli import build_pipeline
from src.corner_a15 import generate_tr_glyph_4x4, rotational_hamming_4x4
from src.graph_plotter import PROCESS_FLOW_TEXT, sample_display_curve
from src.qa_validator import HAS_OPENCV
from src.schemas import MM_PER_INCH, PipelineConfig, evaluate_expression, load_config

REPO_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_CONFIG_PATH = REPO_ROOT / "config" / "exercises.json"


def _raw_default_config() -> dict:
    return json.loads(DEFAULT_CONFIG_PATH.read_text(encoding="utf-8"))


def _first_math_exercise(raw: dict) -> dict:
    return next(ex for ex in raw["exercises"] if ex.get("math"))


def _find_dark_run_centers(strip_1d: np.ndarray, dark_thresh: int = 128) -> list[float]:
    dark = strip_1d < dark_thresh
    centers: list[float] = []
    in_run = False
    start = 0
    for idx, val in enumerate(dark):
        if val and not in_run:
            in_run = True
            start = idx
        elif not val and in_run:
            in_run = False
            centers.append((start + idx - 1) / 2.0)
    if in_run:
        centers.append((start + len(dark) - 1) / 2.0)
    return centers


# ---------------------------------------------------------------------------
# 1. BL SplitCode 18-bit & TR 4x4 Glyph Tests
# ---------------------------------------------------------------------------

@pytest.mark.parametrize(
    ("args", "exp_crc3", "exp_top9", "exp_bot9"),
    [
        ((1, 1, 0, 0, 4, 1, 3), "101", "100010011", "010010101"),
        ((1, 2, 0, 1, 1, 0, 1), "100", "110110100", "011000100"),
        ((1, 3, 1, 2, 7, 0, 0), "111", "011101001", "000110111"),
    ],
)
def test_bl_18bit_canonical_vectors_and_roundtrip(
    args: tuple[int, ...],
    exp_crc3: str,
    exp_top9: str,
    exp_bot9: str,
) -> None:
    enc = encode_bl_18bit(*args)
    assert enc["crc3"] == exp_crc3
    assert enc["top9"] == exp_top9
    assert enc["bot9"] == exp_bot9
    assert len(enc["code18"]) == 18

    dec = decode_bl_18bit(enc["code18"])
    assert dec["valid"] is True
    assert dec["poe_mode"] == args[0]
    assert dec["exercise_num"] == args[1]
    assert dec["multi_curve"] == args[2]
    assert dec["region_type"] == args[3]
    assert dec["func_family"] == args[4]
    assert dec["pi_flag"] == args[5]
    assert dec["b_code"] == args[6]


def test_bl_18bit_detects_single_bit_flip_and_pairwise_hamming() -> None:
    c1 = encode_bl_18bit(1, 1, 0, 0, 4, 1, 3)["code18"]
    c2 = encode_bl_18bit(1, 2, 0, 1, 1, 0, 1)["code18"]
    c3 = encode_bl_18bit(1, 3, 1, 2, 7, 0, 0)["code18"]

    assert sorted([
        bl_hamming_distance(c1, c2),
        bl_hamming_distance(c1, c3),
        bl_hamming_distance(c2, c3),
    ]) == [8, 10, 12]

    # Flipping any of the 15 masked payload bits preserves crc3 and must be 100% caught by CRC-3
    for bit_idx in range(15):
        flipped = c1[:bit_idx] + ("0" if c1[bit_idx] == "1" else "1") + c1[bit_idx + 1:]
        assert decode_bl_18bit(flipped)["valid"] is False

    # Flipping a CRC-3 bit (bit 17) must also fail validation
    flipped_crc = c1[:17] + ("0" if c1[17] == "1" else "1")
    assert decode_bl_18bit(flipped_crc)["valid"] is False


def test_tr_glyph_4x4_constraints_across_10_exercises() -> None:
    used: list[dict] = []
    for idx in range(1, 11):
        glyph = generate_tr_glyph_4x4(f"WS-{idx:02d}", 100 + idx, used_glyphs=used)
        mat = glyph["matrix"]
        pop = sum(v for row in mat for v in row)
        assert pop in (8, 9)

        # Single 4-connected component
        ones = [(r, c) for r in range(4) for c in range(4) if mat[r][c] == 1]
        visited = {ones[0]}
        stack = [ones[0]]
        while stack:
            r, c = stack.pop()
            for dr, dc in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nr, nc = r + dr, c + dc
                if 0 <= nr < 4 and 0 <= nc < 4 and mat[nr][nc] == 1 and (nr, nc) not in visited:
                    visited.add((nr, nc))
                    stack.append((nr, nc))
        assert len(visited) == pop

        # Touches >= 3 edges
        edges_touched = (
            int(any(mat[0][c] == 1 for c in range(4)))
            + int(any(mat[3][c] == 1 for c in range(4)))
            + int(any(mat[r][0] == 1 for r in range(4)))
            + int(any(mat[r][3] == 1 for r in range(4)))
        )
        assert edges_touched >= 3

        # Rotational asymmetry & Hamming >= 4 against all prior glyphs
        for prev in used:
            assert rotational_hamming_4x4(mat, prev["matrix"]) >= 4
        used.append(glyph)


# ---------------------------------------------------------------------------
# 2. Pydantic v2 Schema Validation Tests
# ---------------------------------------------------------------------------

def test_default_config_valid_and_integrals_match() -> None:
    cfg = load_config(DEFAULT_CONFIG_PATH)
    assert len(cfg.exercises) == 3
    assert cfg.global_config.show_region_h is False

    for ex in cfg.exercises:
        if ex.math is None:
            continue
        a, b = ex.math.domain
        xs = np.linspace(a + 1e-7, b - 1e-7, 4000)
        ys1 = evaluate_expression(ex.math.expr, xs, strict=True)
        ys2 = evaluate_expression(ex.math.secondary_expr, xs, strict=True) if ex.math.secondary_expr else np.zeros_like(ys1)

        if ex.math.exact_area is not None:
            diff_abs = np.abs(ys1 - ys2)
            numeric_area = float(0.5 * np.sum((diff_abs[:-1] + diff_abs[1:]) * np.diff(xs)))
            assert abs(numeric_area - ex.math.exact_area) < 1e-3

        if ex.math.exact_volume is not None:
            y_sq_diff = np.abs(ys1 ** 2 - ys2 ** 2)
            numeric_vol = float(math.pi * 0.5 * np.sum((y_sq_diff[:-1] + y_sq_diff[1:]) * np.diff(xs)))
            assert abs(numeric_vol - ex.math.exact_volume) < 1e-3


def test_schema_validation_constraints() -> None:
    raw = _raw_default_config()
    raw["exercises"][1]["math"] = {}
    cfg = PipelineConfig.model_validate(raw)
    assert cfg.exercises[1].math is None

    # Landmark label count (>3) and char length (>13) rejected
    raw_lm = _raw_default_config()
    raw_lm["exercises"][0]["math"]["landmark_labels"] = ["A(1,1)", "B(2,2)", "C(3,3)", "D(4,4)"]
    with pytest.raises(ValidationError):
        PipelineConfig.model_validate(raw_lm)

    raw_lm2 = _raw_default_config()
    raw_lm2["exercises"][0]["math"]["landmark_labels"] = ["TOO_LONG_LABEL_14"]
    with pytest.raises(ValidationError):
        PipelineConfig.model_validate(raw_lm2)

    # Inverted domain & duplicate ws_id rejected
    raw_inv = _raw_default_config()
    _first_math_exercise(raw_inv)["math"]["domain"] = [4.0, 1.0]
    with pytest.raises(ValidationError, match="domain"):
        PipelineConfig.model_validate(raw_inv)

    raw_dup = _raw_default_config()
    raw_dup["exercises"][1]["ws_id"] = raw_dup["exercises"][0]["ws_id"]
    with pytest.raises(ValidationError, match="Duplicate ws_id"):
        PipelineConfig.model_validate(raw_dup)

    # Out-of-bounds plot box rejected
    raw_box = copy.deepcopy(_raw_default_config())
    _first_math_exercise(raw_box)["math"]["x_axis_range"] = [-9.0, 9.0]
    with pytest.raises(ValidationError):
        PipelineConfig.model_validate(raw_box)


@pytest.mark.parametrize("bad_expr", ["2*sin(", "x + y", "sqrt(-10 - x**2)"])
def test_schema_rejects_invalid_sympy_expression(bad_expr: str) -> None:
    raw = _raw_default_config()
    _first_math_exercise(raw)["math"]["expr"] = bad_expr
    with pytest.raises(ValidationError):
        PipelineConfig.model_validate(raw)


def test_sample_display_curve_stays_within_domain_and_limits() -> None:
    x_rad, y_rad = sample_display_curve("sqrt(4 - x**2)", (-2.0, 2.0), (-3.0, 3.0), (-0.5, 3.0))
    assert float(x_rad[0]) >= -2.0 and float(x_rad[-1]) <= 2.0
    assert np.all(np.isfinite(y_rad))


# ---------------------------------------------------------------------------
# 3. SVG Content, 5-Gate QA, Physical 1:1 Scale & Unity Manifest Tests
# ---------------------------------------------------------------------------

def test_svg_content_rules_and_opt_in_region_h(tmp_path: Path) -> None:
    out_default = tmp_path / "default"
    build_pipeline(DEFAULT_CONFIG_PATH, out_default)

    for ws_id in ("WS-01", "WS-02", "WS-03"):
        svg_text = (out_default / "targets" / f"{ws_id}.svg").read_text(encoding="utf-8")
        assert "(H)" not in svg_text
        assert "<pattern " not in svg_text
        assert "MỐC TỌA ĐỘ" not in svg_text
        for forbidden in ("DIỆN TÍCH PHẲNG", "KHỐI TRÒN XOAY", "KHỐI VÀNH KHĂN"):
            assert forbidden not in svg_text
        assert PROCESS_FLOW_TEXT in svg_text

    ws01_svg = (out_default / "targets" / "WS-01.svg").read_text(encoding="utf-8")
    assert "y" in ws01_svg
    assert ("π" in ws01_svg or "\\pi" in ws01_svg or "&#x3c0;" in ws01_svg or "pi" in ws01_svg.lower())

    # Opt-in backwards compatibility: show_region_h == True draws (H) and hatch pattern
    raw = _raw_default_config()
    raw["global_config"]["show_region_h"] = True
    opt_cfg_path = tmp_path / "with_h.json"
    opt_cfg_path.write_text(json.dumps(raw, ensure_ascii=False), encoding="utf-8")
    out_with_h = tmp_path / "with_h"
    build_pipeline(opt_cfg_path, out_with_h)
    ws01_h_svg = (out_with_h / "targets" / "WS-01.svg").read_text(encoding="utf-8")
    assert "(H)" in ws01_h_svg
    assert "<pattern " in ws01_h_svg


def test_end_to_end_build_5gate_qa_and_exact_1cm_physical_scale(tmp_path: Path) -> None:
    cfg = load_config(DEFAULT_CONFIG_PATH)
    result = build_pipeline(DEFAULT_CONFIG_PATH, tmp_path)
    artifacts = result["artifacts"]
    qa = result["qa"]

    n_ex = len(cfg.exercises)
    assert len(artifacts["png_paths"]) == n_ex
    assert len(artifacts["svg_paths"]) == n_ex
    assert len(artifacts["pdf_paths"]) == n_ex
    assert artifacts["combined_pdf_path"].exists()
    assert artifacts["manifest_path"].exists()
    assert result["qa_path"].exists()

    # Verify all 5 QA gates passed
    assert qa["all_passed"] is True
    for target_qa in qa["targets"]:
        assert target_qa["gate1_ok"] is True
        assert target_qa["margin_15mm_clean"] is True
        assert target_qa["gate5_ok"] is True
        assert target_qa["bl_roundtrip_valid"] is True
        if HAS_OPENCV:
            assert target_qa["gate2_ok"] is True
            assert target_qa["gate3_ok"] is True
            assert target_qa["corner_balance_ratio"] <= 2.2
            assert min(target_qa["fast_640_corners"].values()) >= 30
    if HAS_OPENCV:
        assert qa["cross_similarity_ok"] is True
        assert qa["cross_similarity_max"] < 30.0

    # Verify PNG format, margin, and exact 1.0 cm / 4.0 cm physical ruler & axis pixel accuracy
    g = cfg.global_config
    margin_px = int(math.floor((g.safety_margin_mm / MM_PER_INCH) * g.dpi))
    for png_path in artifacts["png_paths"]:
        assert png_path.stat().st_size < 2.25 * 1024 * 1024
        with Image.open(png_path) as im:
            assert im.size == (2126, 1594)
            assert im.mode == "RGB"
            dpi_x, dpi_y = im.info.get("dpi", (0, 0))
            assert round(dpi_x) == 300 and round(dpi_y) == 300
            gray = np.asarray(im.convert("L"), dtype=np.uint8)
            assert int(gray[:margin_px, :].min()) >= 250
            assert int(gray[-margin_px:, :].min()) >= 250
            assert int(gray[:, :margin_px].min()) >= 250
            assert int(gray[:, -margin_px:].min()) >= 250

    # Physical 1:1 measurement on rendered WS-01.png (300 DPI -> 11.811024 px/mm)
    ws01_gray = np.asarray(Image.open(tmp_path / "targets" / "WS-01.png").convert("L"), dtype=np.uint8)
    sx = 2126.0 / 180.0
    sy = 1594.0 / 135.0

    # Bottom 4 cm major ticks (y_mm in [21.6, 22.1]) -> 0, 1, 2, 4 cm
    r0, r1 = int((135.0 - 22.1) * sy), int((135.0 - 21.6) * sy)
    c0, c1 = int(65.0 * sx), int(115.0 * sx)
    maj_x_mm = [(c0 + c) / sx for c in _find_dark_run_centers(ws01_gray[r0:r1, c0:c1].min(axis=0))]
    assert len(maj_x_mm) == 4
    assert (maj_x_mm[1] - maj_x_mm[0]) == pytest.approx(10.0, abs=0.15)  # 0 -> 1 cm = 10.0 mm
    assert (maj_x_mm[2] - maj_x_mm[0]) == pytest.approx(20.0, abs=0.15)  # 0 -> 2 cm = 20.0 mm
    assert (maj_x_mm[3] - maj_x_mm[0]) == pytest.approx(40.0, abs=0.15)  # 0 -> 4 cm = 40.0 mm

    # Left vertical ruler major ticks (x_mm in [19.3, 19.9]) -> 0, 1, 2 cm
    cl0, cl1 = int(19.3 * sx), int(19.9 * sx)
    rl0, rl1 = int((135.0 - 80.0) * sy), int((135.0 - 55.0) * sy)
    left_y_mm = sorted([135.0 - (rl0 + r) / sy for r in _find_dark_run_centers(ws01_gray[rl0:rl1, cl0:cl1].min(axis=1))])
    assert len(left_y_mm) == 3
    assert (left_y_mm[1] - left_y_mm[0]) == pytest.approx(10.0, abs=0.15)  # 1.0 cm
    assert (left_y_mm[2] - left_y_mm[1]) == pytest.approx(10.0, abs=0.15)  # 1.0 cm

    # Coordinate axis 1 unit == unit_scale_mm on WS-01 (1 cm), WS-02 (2 cm), WS-03 (4 cm)
    manifest = json.loads(artifacts["manifest_path"].read_text(encoding="utf-8"))
    for ws in manifest["worksheets"]:
        ws_id = ws["ws_id"]
        ox_mm, oy_mm = ws["originTargetMm"]
        unit_mm = ws["unitScaleMeters"] * 1000.0
        g_ws = np.asarray(Image.open(tmp_path / "targets" / f"{ws_id}.png").convert("L"), dtype=np.uint8)
        # Measure Oy y=1 tick mark (at x = ox_mm + 0.8 mm) against Ox axis (at x = ox_mm - 1.0 mm)
        ct_l, ct_r = int((ox_mm + 0.6) * sx), int((ox_mm + 1.0) * sx)
        rt_0 = int((135.0 - (oy_mm + unit_mm + 1.0)) * sy)
        rt_1 = int((135.0 - (oy_mm + unit_mm - 1.0)) * sy)
        y1_ticks = [135.0 - (rt_0 + r) / sy for r in _find_dark_run_centers(g_ws[rt_0:rt_1, ct_l:ct_r].min(axis=1))]
        assert len(y1_ticks) == 1
        assert (y1_ticks[0] - oy_mm) == pytest.approx(unit_mm, abs=0.15)

    # ISO A4 MediaBox check (210.0 x 297.0 mm) on print PDFs and WS-00 spec PDF
    for pdf_path in (
        tmp_path / "print" / "WS-01_A4.pdf",
        tmp_path / "print" / "All_Worksheets_A4.pdf",
        tmp_path / "spec" / "WS-00_A4.pdf",
    ):
        assert pdf_path.exists() and pdf_path.stat().st_size > 0
        raw_pdf = pdf_path.read_bytes()
        m_box = re.search(rb"/MediaBox\s*\[\s*0\s+0\s+([0-9.]+)\s+([0-9.]+)\s*\]", raw_pdf)
        assert m_box is not None
        w_mm_pdf = float(m_box.group(1)) * 25.4 / 72.0
        h_mm_pdf = float(m_box.group(2)) * 25.4 / 72.0
        assert w_mm_pdf == pytest.approx(210.0, abs=0.1)
        assert h_mm_pdf == pytest.approx(297.0, abs=0.1)

    # Verify Unity manifest fields & WS-00 isolation
    assert manifest["schemaVersion"] == "1.0"
    assert len(manifest["worksheets"]) == n_ex
    half_w_mm = g.target_width_mm / 2.0
    half_h_mm = g.target_height_mm / 2.0
    ex_by_id = {ex.ws_id: ex for ex in cfg.exercises}
    for ws in manifest["worksheets"]:
        ex_cfg = ex_by_id[ws["ws_id"]]
        expected_unit_m = ex_cfg.resolve_unit_scale_mm(g) / 1000.0
        assert ws["unitScaleMeters"] == pytest.approx(expected_unit_m, abs=1e-6)
        assert ws["unit_scale_meters"] == pytest.approx(expected_unit_m, abs=1e-6)
        assert len(ws["bl_code18"]) == 18
        assert decode_bl_18bit(ws["bl_code18"])["valid"] is True
        ox_mm, oy_mm = ws["originTargetMm"]
        assert abs(ws["originOffsetMeters"]["x"] - (ox_mm - half_w_mm) / 1000.0) < 0.0005
        assert ws["originOffsetMeters"]["y"] == 0.0
        assert abs(ws["originOffsetMeters"]["z"] - (oy_mm - half_h_mm) / 1000.0) < 0.0005

    assert not (tmp_path / "targets" / "WS-00.png").exists()
    assert not (tmp_path / "print" / "WS-00_A4.pdf").exists()
    assert all(ws["ws_id"] != "WS-00" for ws in manifest["worksheets"])
