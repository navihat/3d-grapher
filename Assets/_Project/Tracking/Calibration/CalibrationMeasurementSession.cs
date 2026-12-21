using System;
using System.Collections.Generic;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Quản lý phiên đo đạc Gate 1 (Bảng 1 tracking S2-03 và Bảng 2 độ lệch hệ trục S3-04),
    /// đánh giá ngưỡng đạt và xuất báo cáo ra JSON, CSV, Markdown.
    /// Thuần C# để kiểm thử được trong EditMode mà không phụ thuộc scene.
    /// </summary>
    public class CalibrationMeasurementSession
    {
        public const float MaxStraightViewDeviationMm = 3.0f;
        public const float GoodStraightViewDeviationMm = 2.0f;
        public const string ConditionHandCover = "Che tay ~30%";

        public static readonly int[] StandardDistancesCm = { 20, 40, 60 };
        public static readonly string[] StandardConditions = { "0°", "30°", "60°", ConditionHandCover };
        public static readonly string[] StandardViewAngles = { "0°", "30°", "60°" };
        public static readonly CheckPointSpec[] StandardCheckPoints =
        {
            new CheckPointSpec("O", 0f, 0f),
            new CheckPointSpec("Ox1", 1f, 0f),
            new CheckPointSpec("Ox2", 2f, 0f),
            new CheckPointSpec("Oy1", 0f, 1f),
            new CheckPointSpec("Oy2", 0f, 2f)
        };

        private readonly List<CalibrationReport.TrackingSample> _trackingSamples =
            new List<CalibrationReport.TrackingSample>();
        private readonly List<CalibrationReport.AlignmentSample> _alignmentSamples =
            new List<CalibrationReport.AlignmentSample>();
        private readonly List<CalibrationReport.MarkerVerificationSample> _markerVerificationSamples =
            new List<CalibrationReport.MarkerVerificationSample>();

        public readonly struct CheckPointSpec
        {
            public readonly string Name;
            public readonly float XUnits;
            public readonly float YUnits;

            public CheckPointSpec(string name, float xUnits, float yUnits)
            {
                Name = name;
                XUnits = xUnits;
                YUnits = yUnits;
            }
        }

        public readonly struct ExportResult
        {
            public readonly string JsonPath;
            public readonly string CsvPath;
            public readonly string MarkdownPath;
            public readonly string MarkdownContent;

            public ExportResult(string jsonPath, string csvPath, string markdownPath, string markdownContent)
            {
                JsonPath = jsonPath;
                CsvPath = csvPath;
                MarkdownPath = markdownPath;
                MarkdownContent = markdownContent;
            }
        }

        public int TrackingSampleCount => _trackingSamples.Count;
        public int AlignmentSampleCount => _alignmentSamples.Count;
        public int MarkerVerificationSampleCount => _markerVerificationSamples.Count;

        public IReadOnlyList<CalibrationReport.TrackingSample> TrackingSamples => _trackingSamples;
        public IReadOnlyList<CalibrationReport.AlignmentSample> AlignmentSamples => _alignmentSamples;
        public IReadOnlyList<CalibrationReport.MarkerVerificationSample> MarkerVerificationSamples => _markerVerificationSamples;

        /// <summary>
        /// Ghi hoặc cập nhật một ô đo tracking của Bảng 1 theo (cự ly, tình huống).
        /// </summary>
        public void RecordTrackingSample(CalibrationReport.TrackingSample sample)
        {
            if (sample == null)
            {
                throw new ArgumentNullException(nameof(sample));
            }

            for (var i = 0; i < _trackingSamples.Count; i++)
            {
                var existing = _trackingSamples[i];
                if (existing.distanceCm == sample.distanceCm
                    && string.Equals(existing.condition, sample.condition, StringComparison.Ordinal))
                {
                    _trackingSamples[i] = sample;
                    return;
                }
            }

            _trackingSamples.Add(sample);
        }

        /// <summary>
        /// Tìm ô đo Bảng 1 đã ghi theo (cự ly, tình huống).
        /// </summary>
        public CalibrationReport.TrackingSample FindTrackingSample(int distanceCm, string condition)
        {
            for (var i = 0; i < _trackingSamples.Count; i++)
            {
                var sample = _trackingSamples[i];
                if (sample.distanceCm == distanceCm
                    && string.Equals(sample.condition, condition, StringComparison.Ordinal))
                {
                    return sample;
                }
            }

            return null;
        }

        /// <summary>
        /// Ghi hoặc cập nhật một điểm đo độ lệch của Bảng 2 theo (góc nhìn, điểm kiểm tra).
        /// Tự động gán đánh giá đạt/chưa đạt dựa trên độ lệch mm.
        /// </summary>
        public void RecordAlignmentSample(CalibrationReport.AlignmentSample sample)
        {
            if (sample == null)
            {
                throw new ArgumentNullException(nameof(sample));
            }

            sample.verdict = EvaluateDeviation(sample.deviationMm);

            for (var i = 0; i < _alignmentSamples.Count; i++)
            {
                var existing = _alignmentSamples[i];
                if (string.Equals(existing.viewAngle, sample.viewAngle, StringComparison.Ordinal)
                    && string.Equals(existing.point, sample.point, StringComparison.Ordinal))
                {
                    _alignmentSamples[i] = sample;
                    return;
                }
            }

            _alignmentSamples.Add(sample);
        }

        /// <summary>
        /// Tìm điểm đo Bảng 2 đã ghi theo (góc nhìn, điểm kiểm tra).
        /// </summary>
        public CalibrationReport.AlignmentSample FindAlignmentSample(string viewAngle, string point)
        {
            for (var i = 0; i < _alignmentSamples.Count; i++)
            {
                var sample = _alignmentSamples[i];
                if (string.Equals(sample.viewAngle, viewAngle, StringComparison.Ordinal)
                    && string.Equals(sample.point, point, StringComparison.Ordinal))
                {
                    return sample;
                }
            }

            return null;
        }

        /// <summary>
        /// Ghi hoặc cập nhật một mẫu đối chứng mốc marker 1:1 của Bảng 3 theo (featureId, method).
        /// </summary>
        public void RecordMarkerVerificationSample(CalibrationReport.MarkerVerificationSample sample)
        {
            if (sample == null)
            {
                throw new ArgumentNullException(nameof(sample));
            }

            if (string.IsNullOrWhiteSpace(sample.verdict))
            {
                sample.verdict = EvaluateDeviation(sample.errorMm);
            }

            for (var i = 0; i < _markerVerificationSamples.Count; i++)
            {
                var existing = _markerVerificationSamples[i];
                if (string.Equals(existing.featureId, sample.featureId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.method, sample.method, StringComparison.OrdinalIgnoreCase))
                {
                    _markerVerificationSamples[i] = sample;
                    return;
                }
            }

            _markerVerificationSamples.Add(sample);
        }

        /// <summary>
        /// Tìm mẫu đối chứng mốc marker 1:1 của Bảng 3 theo (featureId, method).
        /// </summary>
        public CalibrationReport.MarkerVerificationSample FindMarkerVerificationSample(string featureId, string method)
        {
            return FindInList(_markerVerificationSamples, featureId, method);
        }

        /// <summary>
        /// Xóa toàn bộ mẫu đã ghi trong phiên đo hiện tại.
        /// </summary>
        public void Clear()
        {
            _trackingSamples.Clear();
            _alignmentSamples.Clear();
            _markerVerificationSamples.Clear();
        }

        /// <summary>
        /// Đánh giá mức độ lệch (mm) theo tiêu chuẩn Gate 1 (<= 2-3 mm khi nhìn thẳng).
        /// </summary>
        public static string EvaluateDeviation(float deviationMm)
        {
            if (deviationMm <= GoodStraightViewDeviationMm + 0.001f)
            {
                return "Đạt (<= 2 mm)";
            }
            if (deviationMm <= MaxStraightViewDeviationMm + 0.001f)
            {
                return "Đạt (<= 3 mm)";
            }
            return "Không đạt (> 3 mm)";
        }

        /// <summary>
        /// Tổng hợp thành CalibrationReport hoàn chỉnh kèm Gate1Summary.
        /// </summary>
        public CalibrationReport BuildReport(CalibrationReport.SessionInfo sessionInfo)
        {
            var report = new CalibrationReport
            {
                session = sessionInfo ?? new CalibrationReport.SessionInfo()
            };

            report.trackingSamples.AddRange(_trackingSamples);
            report.alignmentSamples.AddRange(_alignmentSamples);
            report.markerVerificationSamples.AddRange(_markerVerificationSamples);
            report.summary = BuildSummary();
            return report;
        }

        /// <summary>
        /// Chuyển báo cáo sang JSON định dạng đẹp (JsonUtility).
        /// </summary>
        public static string ToJson(CalibrationReport report) => CalibrationReportExporter.ToJson(report);

        /// <summary>
        /// Chuyển báo cáo sang CSV gồm cả thông tin phiên, Bảng 1 và Bảng 2.
        /// </summary>
        public static string ToCsv(CalibrationReport report) => CalibrationReportExporter.ToCsv(report);

        /// <summary>
        /// Tạo nội dung Markdown gồm 2 bảng đo Gate 1 sẵn sàng dán vào báo cáo hoặc research-notes.md.
        /// </summary>
        public static string ToMarkdown(CalibrationReport report) => CalibrationReportExporter.ToMarkdown(report);

        /// <summary>
        /// Xuất báo cáo ra 3 tệp (.json, .csv, .md) trong thư mục chỉ định.
        /// </summary>
        public static ExportResult ExportToDirectory(CalibrationReport report, string directoryPath, DateTime? timestampLocal = null)
            => CalibrationReportExporter.ExportToDirectory(report, directoryPath, timestampLocal);

        /// <summary>
        /// Tạo bản chụp nhanh thông số hiện tại dạng văn bản gọn để dán ghi chú nhanh.
        /// </summary>
        public static string FormatQuickSnapshot(
            CalibrationReport.SessionInfo session,
            string trackingState,
            float distanceCm,
            float tiltDeg,
            string trackedMarkers)
            => CalibrationReportExporter.FormatQuickSnapshot(session, trackingState, distanceCm, tiltDeg, trackedMarkers);

        private CalibrationReport.Gate1Summary BuildSummary()
        {
            var summary = new CalibrationReport.Gate1Summary
            {
                trackingRecorded = _trackingSamples.Count,
                trackingTotal = StandardDistancesCm.Length * StandardConditions.Length,
                trackingNearTotal = 2 * StandardConditions.Length, // 20 cm và 40 cm
                alignmentRecorded = _alignmentSamples.Count,
                alignmentTotal = StandardViewAngles.Length * StandardCheckPoints.Length,
                straightViewTotal = StandardCheckPoints.Length,
                markerVerificationRecorded = _markerVerificationSamples.Count,
                markerVerificationTotal = MarkerFeatureSpec.StandardPresets.Length
            };

            var mismatchCount = 0;

            for (var i = 0; i < _trackingSamples.Count; i++)
            {
                var s = _trackingSamples[i];
                if (!s.markerMatch)
                {
                    mismatchCount++;
                }

                if (s.distanceCm == 20 || s.distanceCm == 40)
                {
                    summary.trackingNearRecorded++;
                    if (IsTrackedState(s.trackingState))
                    {
                        summary.trackingNearOk++;
                    }
                }
            }

            var maxStraightDev = 0f;
            for (var i = 0; i < _alignmentSamples.Count; i++)
            {
                var a = _alignmentSamples[i];
                if (!a.markerMatch)
                {
                    mismatchCount++;
                }

                if (string.Equals(a.viewAngle, "0°", StringComparison.Ordinal))
                {
                    summary.straightViewRecorded++;
                    if (a.deviationMm > maxStraightDev)
                    {
                        maxStraightDev = a.deviationMm;
                    }
                }
            }

            var maxMarkerError = 0f;
            for (var i = 0; i < _markerVerificationSamples.Count; i++)
            {
                var mv = _markerVerificationSamples[i];
                if (!mv.markerMatch)
                {
                    mismatchCount++;
                }

                if (mv.errorMm > maxMarkerError)
                {
                    maxMarkerError = mv.errorMm;
                }
            }

            summary.straightViewMaxDeviationMm = maxStraightDev;
            summary.markerVerificationMaxErrorMm = maxMarkerError;
            summary.markerVerificationPass = _markerVerificationSamples.Count > 0
                                             && maxMarkerError <= MaxStraightViewDeviationMm + 0.001f;
            summary.markerMismatchCount = mismatchCount;
            summary.trackingPass = summary.trackingNearRecorded >= summary.trackingNearTotal
                                   && summary.trackingNearOk >= summary.trackingNearTotal;
            summary.alignmentPass = summary.straightViewRecorded >= summary.straightViewTotal
                                    && summary.straightViewMaxDeviationMm <= MaxStraightViewDeviationMm + 0.001f;

            if (summary.trackingRecorded == 0 && summary.alignmentRecorded == 0)
            {
                summary.verdict = "Chưa có dữ liệu đo";
            }
            else if (summary.markerMismatchCount > 0)
            {
                summary.verdict = "Cần kiểm tra lại: có mẫu bị lệch marker đang chọn và marker đang track";
            }
            else if (summary.trackingPass && summary.alignmentPass)
            {
                summary.verdict = "Đạt Gate 1 (Tracking 20-40 cm ổn định, lệch nhìn thẳng <= 3 mm)";
            }
            else if (summary.trackingNearRecorded < summary.trackingNearTotal
                     || summary.straightViewRecorded < summary.straightViewTotal)
            {
                summary.verdict = "Chưa đủ mẫu bắt buộc (cần đủ 8 ô 20/40 cm và 5 điểm nhìn thẳng 0°)";
            }
            else
            {
                summary.verdict = "Chưa đạt Gate 1 (xem các ô mất tracking hoặc lệch > 3 mm)";
            }

            return summary;
        }

        private static bool IsTrackedState(string state)
        {
            return string.Equals(state, nameof(TrackingState.Tracked), StringComparison.Ordinal)
                   || string.Equals(state, nameof(TrackingState.ExtendedTracked), StringComparison.Ordinal);
        }

        internal static CalibrationReport.TrackingSample FindInList(
            List<CalibrationReport.TrackingSample> list,
            int distanceCm,
            string condition)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].distanceCm == distanceCm
                    && string.Equals(list[i].condition, condition, StringComparison.Ordinal))
                {
                    return list[i];
                }
            }
            return null;
        }

        internal static CalibrationReport.AlignmentSample FindInList(
            List<CalibrationReport.AlignmentSample> list,
            string viewAngle,
            string point)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].viewAngle, viewAngle, StringComparison.Ordinal)
                    && string.Equals(list[i].point, point, StringComparison.Ordinal))
                {
                    return list[i];
                }
            }
            return null;
        }
        internal static CalibrationReport.MarkerVerificationSample FindInList(
            List<CalibrationReport.MarkerVerificationSample> list,
            string featureId,
            string method)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].featureId, featureId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(list[i].method, method, StringComparison.OrdinalIgnoreCase))
                {
                    return list[i];
                }
            }
            return null;
        }
    }
}
