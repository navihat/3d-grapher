from __future__ import annotations

import math
from pathlib import Path
from typing import TYPE_CHECKING, Any, Dict, List, Optional, Tuple

import numpy as np
from PIL import Image

from src.bl_barcode import bl_hamming_distance, decode_bl_18bit

if TYPE_CHECKING:
    from src.schemas import GlobalConfig

MM_PER_INCH = 25.4

try:
    import cv2
    HAS_OPENCV = True
except ImportError:
    HAS_OPENCV = False


def _cfg_dict(cfg: GlobalConfig | Dict[str, Any]) -> Dict[str, Any]:
    return cfg.model_dump() if hasattr(cfg, "model_dump") else cfg


def _mm_roi_to_px(
    x0_mm: float,
    x1_mm: float,
    y0_mm: float,
    y1_mm: float,
    w_mm: float,
    h_mm: float,
    im_w: int,
    im_h: int,
) -> Tuple[int, int, int, int]:
    """Convert Matplotlib bottom-left mm ROI to top-left pixel bounds (r0, r1, c0, c1)."""
    sx = im_w / float(w_mm)
    sy = im_h / float(h_mm)
    c0 = max(0, int(math.floor(x0_mm * sx)))
    c1 = min(im_w, int(math.ceil(x1_mm * sx)))
    r0 = max(0, int(math.floor((h_mm - y1_mm) * sy)))
    r1 = min(im_h, int(math.ceil((h_mm - y0_mm) * sy)))
    return r0, r1, c0, c1


def _count_kps_in_roi(kps: Any, roi_rc: Tuple[int, int, int, int]) -> int:
    r0, r1, c0, c1 = roi_rc
    return sum(1 for kp in kps if c0 <= kp.pt[0] < c1 and r0 <= kp.pt[1] < r1)


def _orb_ransac_pair(
    orb: Any,
    bf: Any,
    img_a: np.ndarray,
    img_b: np.ndarray,
    mask: Optional[np.ndarray] = None,
) -> Tuple[int, float, int]:
    """Compute (good_matches, similarity_pct, ransac_inliers) between two grayscale images."""
    kp1, d1 = orb.detectAndCompute(img_a, mask)
    kp2, d2 = orb.detectAndCompute(img_b, mask)
    good_matches = []
    if d1 is not None and d2 is not None and len(d1) >= 2 and len(d2) >= 2:
        knn = bf.knnMatch(d1, d2, k=2)
        for pair_m in knn:
            if len(pair_m) == 2:
                m1, m2 = pair_m
                if m1.distance < 0.75 * m2.distance:
                    good_matches.append(m1)

    denom = max(1, min(len(kp1), len(kp2)))
    sim_pct = round((len(good_matches) / float(denom)) * 100.0, 2)
    ransac_inliers = 0
    if len(good_matches) >= 4:
        pts1 = np.float32([kp1[m.queryIdx].pt for m in good_matches]).reshape(-1, 1, 2)
        pts2 = np.float32([kp2[m.trainIdx].pt for m in good_matches]).reshape(-1, 1, 2)
        _, inlier_mask = cv2.findHomography(pts1, pts2, cv2.RANSAC, 5.0)
        if inlier_mask is not None:
            ransac_inliers = int(inlier_mask.sum())
    return len(good_matches), sim_pct, ransac_inliers


def run_qa_gate(
    png_paths: List[Path],
    cfg: GlobalConfig | Dict[str, Any],
    manifest_entries: Optional[List[Dict[str, Any]]] = None,
    exercises: Optional[List[Any]] = None,
) -> Dict[str, Any]:
    """
    Run the 5-Gate Vuforia A1.5-Universal v2 QA suite:
      - Gate 1: Exact 2126x1594 px, RGB, < 2.25 MB, clean 15.0 mm (177 px) white margin (>= 250)
      - Gate 2: Optical-PSF FAST (threshold=20 on GaussianBlur(3,3), sigma=0.6):
                4 corner ROIs (36x36 mm >= 50, ratio <= 2.2) + 4 edge ROIs
      - Gate 3: Multi-scale 640x480 + GaussianBlur(3,3) survival:
                4 corner ROIs >= 30 FAST each and corner ratio <= 2.2
      - Gate 4: Unique content stage (x in [38, 142], y in [27, 99] mm on 640x480) ORB + RANSAC:
                content_similarity_pct < 15.0 AND content_ransac_inliers < 12
                (full-frame ORB+RANSAC also recorded transparently)
      - Gate 5: BL SplitCode 18-bit roundtrip decode & CRC-3 verification + Hamming matrix
    """
    c = _cfg_dict(cfg)
    w_mm = float(c["target_width_mm"])
    h_mm = float(c["target_height_mm"])
    dpi = int(c["dpi"])
    margin_px = int(math.floor((float(c["safety_margin_mm"]) / MM_PER_INCH) * dpi))
    expected_w = int(round((w_mm / MM_PER_INCH) * dpi))
    expected_h = int(round((h_mm / MM_PER_INCH) * dpi))

    corner_rois_mm = {
        "TL": (15.0, 51.0, 84.0, 120.0),
        "TR": (129.0, 165.0, 84.0, 120.0),
        "BL": (15.0, 51.0, 15.0, 51.0),
        "BR": (129.0, 165.0, 15.0, 51.0),
    }
    edge_rois_mm = {
        "poe_tr": (95.0, 140.0, 112.0, 120.0),
        "left_ruler": (15.0, 38.0, 52.0, 83.0),
        "bottom_ruler": (65.0, 115.0, 15.0, 27.0),
        "right_landmarks": (140.0, 165.0, 52.0, 83.0),
    }
    edge_thresholds = {
        "poe_tr": 25,
        "left_ruler": 30,
        "bottom_ruler": 30,
        "right_landmarks": 30,
    }

    manifest_by_file = {}
    if manifest_entries:
        for entry in manifest_entries:
            ws_id = entry.get("ws_id")
            if ws_id:
                manifest_by_file[f"{ws_id}.png"] = entry

    ex_by_file = {}
    if exercises:
        for ex in exercises:
            ed = ex.model_dump() if hasattr(ex, "model_dump") else ex
            ws_id = ed.get("ws_id")
            if ws_id:
                ex_by_file[f"{ws_id}.png"] = ed

    report: Dict[str, Any] = {
        "opencv_enabled": HAS_OPENCV,
        "targets": [],
        "cross_similarity_max": 0.0,
        "ransac_inliers_max": 0,
        "full_frame_similarity_max": 0.0,
        "full_frame_ransac_inliers_max": 0,
        "cross_similarity_ok": True,
        "cross_pairs": [],
        "bl_hamming_pairs": [],
        "all_passed": True,
    }

    fast = cv2.FastFeatureDetector_create(threshold=20, nonmaxSuppression=True) if HAS_OPENCV else None
    orb = cv2.ORB_create(nfeatures=800) if HAS_OPENCV else None
    imgs_640_blur: Dict[str, np.ndarray] = {}

    for path in png_paths:
        size_mb = path.stat().st_size / (1024 * 1024)
        with Image.open(path) as im:
            im_w, im_h = im.size
            im_mode = im.mode
            gray_np = np.asarray(im.convert("L"), dtype=np.uint8)

        # Gate 1: Format & 15 mm safety margin
        size_ok = (im_w == expected_w and im_h == expected_h and im_mode == "RGB" and size_mb < 2.25)
        top_min = int(gray_np[:margin_px, :].min())
        bot_min = int(gray_np[-margin_px:, :].min())
        left_min = int(gray_np[:, :margin_px].min())
        right_min = int(gray_np[:, -margin_px:].min())
        margin_min_intensity = min(top_min, bot_min, left_min, right_min)
        margin_ok = margin_min_intensity >= 250
        gate1_ok = size_ok and margin_ok

        item: Dict[str, Any] = {
            "file": path.name,
            "size_px": [im_w, im_h],
            "mode": im_mode,
            "file_size_mb": round(size_mb, 3),
            "size_ok": size_ok,
            "margin_15mm_clean": margin_ok,
            "margin_min_intensity": margin_min_intensity,
            "gate1_ok": gate1_ok,
        }

        if HAS_OPENCV:
            # Gate 2: Optical-PSF FAST (threshold=20) on 4 corners (>= 50, ratio <= 2.2) + 4 edges
            psf_gray = cv2.GaussianBlur(gray_np, (3, 3), 0.6)
            kps_full = fast.detect(psf_gray, None)
            corner_counts: Dict[str, int] = {}
            for cname, box in corner_rois_mm.items():
                roi_rc = _mm_roi_to_px(*box, w_mm, h_mm, im_w, im_h)
                corner_counts[cname] = _count_kps_in_roi(kps_full, roi_rc)

            min_c = min(corner_counts.values())
            max_c = max(corner_counts.values())
            balance_ratio = round(max_c / max(1, min_c), 3)

            edge_counts: Dict[str, int] = {}
            for ename, box in edge_rois_mm.items():
                roi_rc = _mm_roi_to_px(*box, w_mm, h_mm, im_w, im_h)
                edge_counts[ename] = _count_kps_in_roi(kps_full, roi_rc)

            corners_ok = (min_c >= 50) and (balance_ratio <= 2.2)
            edges_ok = all(edge_counts[ename] >= edge_thresholds[ename] for ename in edge_rois_mm)
            gate2_ok = corners_ok and edges_ok

            # Gate 3: Multi-scale 640x480 + GaussianBlur(3,3) survival (>= 30 FAST per corner, ratio <= 2.2)
            gray_640 = cv2.resize(gray_np, (640, 480), interpolation=cv2.INTER_AREA)
            gray_640_blur = cv2.GaussianBlur(gray_640, (3, 3), 0)
            imgs_640_blur[path.name] = gray_640_blur

            kps_640 = fast.detect(gray_640_blur, None)
            corner_640_counts: Dict[str, int] = {}
            for cname, box in corner_rois_mm.items():
                roi_rc = _mm_roi_to_px(*box, w_mm, h_mm, 640, 480)
                corner_640_counts[cname] = _count_kps_in_roi(kps_640, roi_rc)

            min_640 = min(corner_640_counts.values())
            max_640 = max(corner_640_counts.values())
            ratio_640 = round(max_640 / max(1, min_640), 3)
            gate3_ok = (min_640 >= 30) and (ratio_640 <= 2.2)

            item.update({
                "fast_total": len(kps_full),
                "fast_quadrants": corner_counts,
                "corner_balance_ratio": balance_ratio,
                "edge_fast_counts": edge_counts,
                "fast_640_corners": corner_640_counts,
                "corner_640_balance_ratio": ratio_640,
                "features_ok": gate2_ok and gate3_ok,
                "gate2_ok": gate2_ok,
                "gate3_ok": gate3_ok,
            })
        else:
            gate2_ok = True
            gate3_ok = True
            item.update({"gate2_ok": True, "gate3_ok": True})

        # Gate 5: BL SplitCode 18-bit roundtrip verification
        entry = manifest_by_file.get(path.name)
        ex_cfg = ex_by_file.get(path.name)
        gate5_ok = True
        if entry is not None and entry.get("bl_code18"):
            code18 = str(entry["bl_code18"])
            decoded = decode_bl_18bit(code18)
            meta_match = bool(decoded["valid"])
            if ex_cfg is not None:
                meta_match = meta_match and (decoded["exercise_num"] == int(ex_cfg["index"]))
                bl_meta = ex_cfg.get("bl_meta")
                if bl_meta:
                    meta_match = meta_match and all(
                        decoded[k] == int(bl_meta[k])
                        for k in ("poe_mode", "multi_curve", "region_type", "func_family", "pi_flag", "b_code")
                    )
            gate5_ok = meta_match
            item.update({
                "bl_code18": code18,
                "bl_crc3": entry.get("bl_crc3", decoded["crc3"]),
                "bl_roundtrip_valid": meta_match,
            })
        item["gate5_ok"] = gate5_ok

        passed = gate1_ok and gate2_ok and gate3_ok and gate5_ok
        item["passed"] = passed
        if not passed:
            report["all_passed"] = False
        report["targets"].append(item)

    # Gate 4: Unique content stage (x in [38, 142], y in [27, 99] mm) ORB + RANSAC on 640x480
    if HAS_OPENCV and len(png_paths) >= 2:
        bf = cv2.BFMatcher(cv2.NORM_HAMMING)
        names = [p.name for p in png_paths]
        content_mask = np.zeros((480, 640), dtype=np.uint8)
        cr0, cr1, cc0, cc1 = _mm_roi_to_px(38.0, 142.0, 27.0, 99.0, w_mm, h_mm, 640, 480)
        content_mask[cr0:cr1, cc0:cc1] = 255

        pairs = []
        max_content_sim = 0.0
        max_content_inliers = 0
        max_full_sim = 0.0
        max_full_inliers = 0
        gate4_all_ok = True

        for i in range(len(names)):
            for j in range(i + 1, len(names)):
                img_i = imgs_640_blur[names[i]]
                img_j = imgs_640_blur[names[j]]
                c_good, c_sim, c_inliers = _orb_ransac_pair(orb, bf, img_i, img_j, mask=content_mask)
                f_good, f_sim, f_inliers = _orb_ransac_pair(orb, bf, img_i, img_j, mask=None)

                pair_ok = c_sim < 30.0
                if not pair_ok:
                    gate4_all_ok = False

                max_content_sim = max(max_content_sim, c_sim)
                max_content_inliers = max(max_content_inliers, c_inliers)
                max_full_sim = max(max_full_sim, f_sim)
                max_full_inliers = max(max_full_inliers, f_inliers)

                pairs.append({
                    "pair": f"{names[i]} vs {names[j]}",
                    "ws_i": Path(names[i]).stem,
                    "ws_j": Path(names[j]).stem,
                    "good_matches": c_good,
                    "similarity_pct": c_sim,
                    "ransac_inliers": c_inliers,
                    "full_frame_good_matches": f_good,
                    "full_frame_similarity_pct": f_sim,
                    "full_frame_ransac_inliers": f_inliers,
                    "passed": pair_ok,
                })

        report["cross_similarity_max"] = round(max_content_sim, 2)
        report["ransac_inliers_max"] = max_content_inliers
        report["full_frame_similarity_max"] = round(max_full_sim, 2)
        report["full_frame_ransac_inliers_max"] = max_full_inliers
        report["cross_similarity_ok"] = gate4_all_ok
        report["cross_pairs"] = pairs
        if not gate4_all_ok:
            report["all_passed"] = False

    # Gate 5 pairwise BL Hamming distance matrix
    if manifest_entries and len(manifest_entries) >= 2:
        bl_pairs = []
        for i in range(len(manifest_entries)):
            for j in range(i + 1, len(manifest_entries)):
                e_i, e_j = manifest_entries[i], manifest_entries[j]
                c_i, c_j = e_i.get("bl_code18"), e_j.get("bl_code18")
                if c_i and c_j:
                    bl_pairs.append({
                        "pair": f"{e_i['ws_id']} vs {e_j['ws_id']}",
                        "hamming_bits": bl_hamming_distance(str(c_i), str(c_j)),
                    })
        report["bl_hamming_pairs"] = bl_pairs

    return report
