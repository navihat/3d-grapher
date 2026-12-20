using System;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Thông số hình học 1:1 của các mốc đặc trưng trên marker A1.5-Universal v2
    /// (khớp từng 0,1 mm với Worksheets/source/src/graph_plotter.py, gốc tại tâm target 90.0; 67.5 mm).
    /// Toàn bộ tọa độ dùng hệ cục bộ XZ (mét) của Vuforia ImageTarget.
    /// </summary>
    public static class MarkerFeatureSpec
    {
        public const string MethodRaycast2Point = "Raycast2Point";
        public const string MethodVisualOverlay = "VisualOverlay";

        public const float TargetWidthMeters = 0.180f;
        public const float TargetHeightMeters = 0.135f;

        // 1. Thước dọc trái 2.0 cm ("1 đv = ... cm"): x = 17.5 mm -> -72.5 mm; y in [57.5, 77.5] mm -> [-10, +10] mm
        public const float LeftRulerXMeters = -0.0725f;
        public const float LeftRulerZMinMeters = -0.010f;
        public const float LeftRulerZMaxMeters = 0.010f;
        public const float LeftRulerMajorTickLengthMeters = 0.0026f;
        public const float LeftRulerMinorTickLengthMeters = 0.0016f;
        public static readonly float[] LeftRulerMajorTicksZMeters = { -0.010f, 0f, 0.010f };
        public static readonly float[] LeftRulerMinorTicksZMeters = { -0.005f, 0.005f };

        // 2. Thước ngang đáy 4.0 cm ("TỈ LỆ 1:1"): y = 19.6 mm -> -47.9 mm; x in [70.0, 110.0] mm -> [-20, +20] mm
        public const float BottomRulerZMeters = -0.0479f;
        public const float BottomRulerXMinMeters = -0.020f;
        public const float BottomRulerXMaxMeters = 0.020f;
        public const float BottomRulerMajorTickLengthMeters = 0.0028f;
        public const float BottomRulerMediumTickLengthMeters = 0.0018f;
        public static readonly float[] BottomRulerMajorTicksXMeters = { -0.020f, -0.010f, 0f, 0.020f }; // 0, 1, 2, 4 cm
        public const float BottomRulerHalfCmTickXMeters = -0.015f; // 0.5 cm

        // 3. Móc phải đối xứng: x = 162.5 mm -> +72.5 mm; y in [57.5, 77.5] mm -> [-10, +10] mm (nhịp ngang = 145 mm)
        public const float RightBracketXMeters = 0.0725f;
        public const float RightBracketZMinMeters = -0.010f;
        public const float RightBracketZMaxMeters = 0.010f;
        public const float RightBracketTickLengthMeters = 0.0026f;
        public static readonly float[] RightBracketMajorTicksZMeters = { -0.010f, 0f, 0.010f };

        // 4. 4 góc khung L ngoài (margin = 15 mm): x in {15, 165} mm -> ±75 mm; y in {15, 120} mm -> ±52.5 mm
        public const float CornerFrameHalfXMeters = 0.075f;
        public const float CornerFrameHalfZMeters = 0.0525f;
        public const float CornerCrossArmMeters = 0.004f;

        /// <summary>Chiều dài đường chéo giữa hai góc đối diện của khung L ngoài (mm).</summary>
        public static readonly float CornerDiagonalMm = Mathf.Sqrt(150f * 150f + 105f * 105f);

        public readonly struct FeaturePreset
        {
            public readonly string Id;
            public readonly string Label;
            public readonly string ShortLabel;
            public readonly float ExpectedMm;
            public readonly Vector2 StartLocalMeters;
            public readonly Vector2 EndLocalMeters;

            public FeaturePreset(
                string id,
                string label,
                string shortLabel,
                float expectedMm,
                Vector2 startLocalMeters,
                Vector2 endLocalMeters)
            {
                Id = id;
                Label = label;
                ShortLabel = shortLabel;
                ExpectedMm = expectedMm;
                StartLocalMeters = startLocalMeters;
                EndLocalMeters = endLocalMeters;
            }
        }

        public readonly struct VerificationMetrics
        {
            public readonly bool IsValid;
            public readonly float ExpectedMm;
            public readonly float MeasuredArMm;
            public readonly float SignedErrorMm;
            public readonly float AbsoluteErrorMm;
            public readonly float ErrorPercent;
            public readonly float ScaleRatio;
            public readonly string Verdict;

            public VerificationMetrics(
                bool isValid,
                float expectedMm,
                float measuredArMm,
                float signedErrorMm,
                float absoluteErrorMm,
                float errorPercent,
                float scaleRatio,
                string verdict)
            {
                IsValid = isValid;
                ExpectedMm = expectedMm;
                MeasuredArMm = measuredArMm;
                SignedErrorMm = signedErrorMm;
                AbsoluteErrorMm = absoluteErrorMm;
                ErrorPercent = errorPercent;
                ScaleRatio = scaleRatio;
                Verdict = verdict;
            }
        }

        /// <summary>5 preset mốc đối chứng chuẩn 1:1 của marker A1.5-Universal v2.</summary>
        public static readonly FeaturePreset[] StandardPresets =
        {
            new FeaturePreset(
                "bottom_4cm",
                "Thước đáy 0→4 cm (1:1)",
                "Đáy 40",
                40.0f,
                new Vector2(BottomRulerXMinMeters, BottomRulerZMeters),
                new Vector2(BottomRulerXMaxMeters, BottomRulerZMeters)),
            new FeaturePreset(
                "bottom_2cm",
                "Thước đáy 0→2 cm (1:1)",
                "Đáy 20",
                20.0f,
                new Vector2(BottomRulerXMinMeters, BottomRulerZMeters),
                new Vector2(0f, BottomRulerZMeters)),
            new FeaturePreset(
                "left_unit_2cm",
                "Thước trái 1 đv (2 cm)",
                "Trái 20",
                20.0f,
                new Vector2(LeftRulerXMeters, LeftRulerZMinMeters),
                new Vector2(LeftRulerXMeters, LeftRulerZMaxMeters)),
            new FeaturePreset(
                "lr_span_145mm",
                "Ngang Trái→Phải (14,5 cm)",
                "T→P 145",
                145.0f,
                new Vector2(LeftRulerXMeters, 0f),
                new Vector2(RightBracketXMeters, 0f)),
            new FeaturePreset(
                "lframe_diag",
                "Chéo 2 góc khung L",
                "Chéo 183",
                CornerDiagonalMm,
                new Vector2(-CornerFrameHalfXMeters, -CornerFrameHalfZMeters),
                new Vector2(CornerFrameHalfXMeters, CornerFrameHalfZMeters))
        };

        /// <summary>
        /// Tính sai số, tỉ lệ và kết luận Gate 1 từ số đo raycast 2 điểm A→B trên mặt giấy.
        /// </summary>
        public static VerificationMetrics ComputeRaycastVerification(float expectedMm, float measuredArMm)
        {
            if (expectedMm <= 0.001f || measuredArMm <= 0.001f || float.IsNaN(expectedMm) || float.IsNaN(measuredArMm))
            {
                return default;
            }

            var signedErrorMm = measuredArMm - expectedMm;
            var absErrorMm = Mathf.Abs(signedErrorMm);
            var errorPercent = (signedErrorMm / expectedMm) * 100f;
            var scaleRatio = expectedMm / measuredArMm;
            var verdict = CalibrationMeasurementSession.EvaluateDeviation(absErrorMm);
            return new VerificationMetrics(
                isValid: true,
                expectedMm: expectedMm,
                measuredArMm: measuredArMm,
                signedErrorMm: signedErrorMm,
                absoluteErrorMm: absErrorMm,
                errorPercent: errorPercent,
                scaleRatio: scaleRatio,
                verdict: verdict);
        }

        /// <summary>
        /// Tính sai số, tỉ lệ và kết luận Gate 1 từ độ lệch quan sát trực tiếp qua lớp phủ AR 1:1.
        /// </summary>
        public static VerificationMetrics ComputeVisualVerification(float expectedMm, float observedDeviationMm)
        {
            if (expectedMm <= 0.001f || float.IsNaN(expectedMm) || float.IsNaN(observedDeviationMm))
            {
                return default;
            }

            var absErrorMm = Mathf.Abs(observedDeviationMm);
            var measuredArMm = Mathf.Max(0.001f, expectedMm + observedDeviationMm);
            var errorPercent = (observedDeviationMm / expectedMm) * 100f;
            var scaleRatio = expectedMm / measuredArMm;
            var verdict = CalibrationMeasurementSession.EvaluateDeviation(absErrorMm);
            return new VerificationMetrics(
                isValid: true,
                expectedMm: expectedMm,
                measuredArMm: measuredArMm,
                signedErrorMm: observedDeviationMm,
                absoluteErrorMm: absErrorMm,
                errorPercent: errorPercent,
                scaleRatio: scaleRatio,
                verdict: verdict);
        }

        /// <summary>Định dạng tên phương pháp đo để hiển thị tiếng Việt.</summary>
        public static string FormatMethodLabel(string method)
        {
            if (string.Equals(method, MethodRaycast2Point, StringComparison.Ordinal))
            {
                return "Đo 2 điểm";
            }
            if (string.Equals(method, MethodVisualOverlay, StringComparison.Ordinal))
            {
                return "Đối chứng mắt";
            }
            return string.IsNullOrWhiteSpace(method) ? "-" : method;
        }
    }
}
