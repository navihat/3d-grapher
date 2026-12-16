from __future__ import annotations

import hashlib
from typing import Any, Dict

BL18_MASK_SALT = "BL18_MASK_V93"
CRC3_POLY = 0b1101  # x^3 + x^2 + 1


def crc3_poly(bits15: str) -> str:
    """Compute 3-bit CRC using primitive polynomial x^3 + x^2 + 1 over 15 payload bits."""
    if len(bits15) != 15 or any(ch not in "01" for ch in bits15):
        raise ValueError("bits15 must be a 15-char binary string.")
    val = int(bits15, 2) << 3
    for i in range(14, -1, -1):
        if (val >> (i + 3)) & 1:
            val ^= CRC3_POLY << i
    return f"{val & 0b111:03b}"


def derive_mask15(crc3_str: str) -> str:
    """Derive deterministic 15-bit mask from CRC-3 using BL18_MASK_V93."""
    if len(crc3_str) != 3 or any(ch not in "01" for ch in crc3_str):
        raise ValueError("crc3_str must be a 3-char binary string.")
    digest = hashlib.sha256(f"{BL18_MASK_SALT}:{crc3_str}".encode("utf-8")).digest()
    return "".join(f"{byte:08b}" for byte in digest[:2])[:15]


def encode_bl_18bit(
    poe_mode: int,
    exercise_num: int,
    multi_curve: int,
    region_type: int,
    func_family: int,
    pi_flag: int,
    b_code: int,
) -> Dict[str, Any]:
    """
    Encode worksheet metadata into reversible 18-bit BL SplitCode (9 + 9 bits):
      - poe_mode (1 bit): 0=Spec/Test, 1=POE
      - exercise_num (5 bits): 0..31
      - multi_curve (1 bit): 0=1 curve, 1=>=2 curves
      - region_type (2 bits): 0=2D, 1=Ox revolution, 2=Ox washer, 3=Oy/cross-section
      - func_family (3 bits): 0..7
      - pi_flag (1 bit): 0=real bounds, 1=pi multiples
      - b_code (2 bits): 0..3
      - crc3 (3 bits): CRC-3 over payload15
    """
    if not (0 <= poe_mode <= 1):
        raise ValueError("poe_mode must be in [0, 1].")
    if not (0 <= exercise_num <= 31):
        raise ValueError("exercise_num must be in [0, 31].")
    if not (0 <= multi_curve <= 1):
        raise ValueError("multi_curve must be in [0, 1].")
    if not (0 <= region_type <= 3):
        raise ValueError("region_type must be in [0, 3].")
    if not (0 <= func_family <= 7):
        raise ValueError("func_family must be in [0, 7].")
    if not (0 <= pi_flag <= 1):
        raise ValueError("pi_flag must be in [0, 1].")
    if not (0 <= b_code <= 3):
        raise ValueError("b_code must be in [0, 3].")

    payload15 = (
        f"{poe_mode & 1:01b}"
        f"{exercise_num & 0b11111:05b}"
        f"{multi_curve & 1:01b}"
        f"{region_type & 0b11:02b}"
        f"{func_family & 0b111:03b}"
        f"{pi_flag & 1:01b}"
        f"{b_code & 0b11:02b}"
    )
    crc = crc3_poly(payload15)
    mask15 = derive_mask15(crc)
    masked15 = "".join("1" if a != b else "0" for a, b in zip(payload15, mask15))
    code18 = masked15 + crc
    return {
        "payload15": payload15,
        "crc3": crc,
        "code18": code18,
        "top9": code18[:9],
        "bot9": code18[9:],
    }


def decode_bl_18bit(code18: str) -> Dict[str, Any]:
    """Decode an 18-bit BL SplitCode string and validate its CRC-3 checksum."""
    if len(code18) != 18 or any(ch not in "01" for ch in code18):
        raise ValueError("code18 must be an 18-char binary string.")
    masked15, crc = code18[:15], code18[15:]
    mask15 = derive_mask15(crc)
    payload15 = "".join("1" if a != b else "0" for a, b in zip(masked15, mask15))
    valid = crc3_poly(payload15) == crc
    return {
        "valid": valid,
        "payload15": payload15,
        "crc3": crc,
        "poe_mode": int(payload15[0:1], 2),
        "exercise_num": int(payload15[1:6], 2),
        "multi_curve": int(payload15[6:7], 2),
        "region_type": int(payload15[7:9], 2),
        "func_family": int(payload15[9:12], 2),
        "pi_flag": int(payload15[12:13], 2),
        "b_code": int(payload15[13:15], 2),
    }


def bl_hamming_distance(code_a: str, code_b: str) -> int:
    """Compute bit-level Hamming distance between two 18-bit BL code strings."""
    if len(code_a) != 18 or len(code_b) != 18:
        raise ValueError("Both codes must be 18-char binary strings.")
    return sum(1 for a, b in zip(code_a, code_b) if a != b)
