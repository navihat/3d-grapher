from __future__ import annotations

import argparse
import json
from pathlib import Path
import sys
from typing import Any, Dict, List, Optional

from pydantic import ValidationError

from src.exporter import export_all
from src.qa_validator import HAS_OPENCV, run_qa_gate
from src.schemas import load_config


def build_pipeline(config_path: Path, out_dir: Path) -> Dict[str, Any]:
    """
    Run full config validation, export A1.5-Universal v2 targets/PDFs/manifest/spec,
    and run the 5-gate QA verification suite.
    """
    config = load_config(config_path)
    artifacts = export_all(config, out_dir)
    qa = run_qa_gate(
        artifacts["png_paths"],
        config.global_config,
        manifest_entries=artifacts["manifest_entries"],
        exercises=config.exercises,
    )

    qa_path = out_dir / "qa_report.json"
    qa_path.write_text(json.dumps(qa, indent=2, ensure_ascii=False), encoding="utf-8")

    for entry in artifacts["manifest_entries"]:
        print(
            f"[OK] {entry['ws_id']} (seed={entry['seed_code']}, bl={entry['bl_code18']}) "
            f"-> targets/{entry['ws_id']}.png, targets/{entry['ws_id']}.svg, print/{entry['ws_id']}_A4.pdf"
        )
    print("[OK] WS-00 (Spec Blueprint) -> spec/WS-00.png, spec/WS-00.svg, spec/WS-00_A4.pdf")

    print("\n=== 5-GATE QA SUMMARY (A1.5-UNIVERSAL V2) ===")
    for t in qa["targets"]:
        status = "PASS" if t["passed"] else "FAIL"
        margin_str = f"Margin15mm={'OK' if t.get('margin_15mm_clean') else 'FAIL'}"
        if HAS_OPENCV:
            quad_str = (
                f" | Corners={t.get('fast_quadrants')} (ratio={t.get('corner_balance_ratio')})"
                f" | Edges={t.get('edge_fast_counts')}"
                f" | 640px={t.get('fast_640_corners')} (ratio={t.get('corner_640_balance_ratio')})"
            )
        else:
            quad_str = ""
        bl_str = f" | BL_OK={t.get('bl_roundtrip_valid', True)}"
        print(
            f"  [{status}] {t['file']} | {t['size_px'][0]}x{t['size_px'][1]} {t['mode']} "
            f"| {t['file_size_mb']} MB | {margin_str}{quad_str}{bl_str}"
        )
    if HAS_OPENCV:
        print(
            f"  Gate 4 (640px Content ORB): max_sim={qa['cross_similarity_max']}% (< 30%) "
            f"| content_inliers={qa.get('ransac_inliers_max', 0)} "
            f"| full_frame_info={qa.get('full_frame_similarity_max', 0.0)}% ({qa.get('full_frame_ransac_inliers_max', 0)} inliers)"
        )
    else:
        print("  [Note] Install opencv-python (`pip install opencv-python`) to enable FAST/ORB/RANSAC QA checks.")
    print(f"\nOutputs written to: {out_dir.resolve()}")

    return {"artifacts": artifacts, "qa": qa, "qa_path": qa_path}


def _build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog="python -m src.cli",
        description="Vuforia AR Marker (A1.5-Universal v2) Pipeline.",
    )
    subparsers = parser.add_subparsers(dest="command", required=True)

    build_p = subparsers.add_parser(
        "build",
        help="Generate A1.5-Universal v2 PNG/SVG targets, 1:1 A4 PDFs, WS-00 spec, Unity manifest, and 5-gate QA report.",
    )
    build_p.add_argument(
        "--config",
        type=Path,
        default=Path("config/exercises.json"),
        help="Path to exercises.json (default: config/exercises.json)",
    )
    build_p.add_argument(
        "--out",
        type=Path,
        default=Path("out"),
        help="Output directory (default: out)",
    )
    return parser


def main(argv: Optional[List[str]] = None) -> int:
    parser = _build_parser()
    args = parser.parse_args(argv)

    if args.command == "build":
        try:
            result = build_pipeline(args.config, args.out)
        except (FileNotFoundError, json.JSONDecodeError, ValidationError, ValueError) as exc:
            print(f"[ERROR] Configuration validation failed:\n{exc}", file=sys.stderr)
            return 1
        return 0 if result["qa"]["all_passed"] else 2
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
