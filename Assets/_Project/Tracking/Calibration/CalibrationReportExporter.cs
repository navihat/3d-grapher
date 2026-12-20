using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Chuyển đổi và xuất CalibrationReport ra JSON, CSV, Markdown và bản chụp nhanh.
    /// </summary>
    public static class CalibrationReportExporter
    {
        /// <summary>
        /// Chuyển báo cáo sang JSON định dạng đẹp (JsonUtility).
        /// </summary>
        public static string ToJson(CalibrationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            return JsonUtility.ToJson(report, true);
        }

        /// <summary>
        /// Chuyển báo cáo sang CSV gồm cả thông tin phiên, Bảng 1 và Bảng 2.
        /// </summary>
        public static string ToCsv(CalibrationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            var sb = new StringBuilder();
            var session = report.session ?? new CalibrationReport.SessionInfo();
            var summary = report.summary ?? new CalibrationReport.Gate1Summary();

            sb.AppendLine("# Calibration Session");
            sb.AppendLine("exportedAt,targetId,vuforiaTargetName,targetWidthMeters,deviceModel,operatingSystem,appVersion,defaultOffsetXMm,defaultOffsetZMm,activeOffsetXMm,activeOffsetZMm,defaultMetersPerUnit,activeMetersPerUnit,verdict");
            sb.Append(CsvField(session.exportedAt)).Append(',')
              .Append(CsvField(session.targetId)).Append(',')
              .Append(CsvField(session.vuforiaTargetName)).Append(',')
              .Append(F4(session.targetWidthMeters)).Append(',')
              .Append(CsvField(session.deviceModel)).Append(',')
              .Append(CsvField(session.operatingSystem)).Append(',')
              .Append(CsvField(session.appVersion)).Append(',')
              .Append(F2(session.defaultOffsetXMm)).Append(',')
              .Append(F2(session.defaultOffsetZMm)).Append(',')
              .Append(F2(session.activeOffsetXMm)).Append(',')
              .Append(F2(session.activeOffsetZMm)).Append(',')
              .Append(F4(session.defaultMetersPerUnit)).Append(',')
              .Append(F4(session.activeMetersPerUnit)).Append(',')
              .AppendLine(CsvField(summary.verdict));

            sb.AppendLine();
            sb.AppendLine("# Table 1 - Tracking (S2-03)");
            sb.AppendLine("distanceCm,condition,trackingState,stabilityPercent,measuredDistanceCm,measuredTiltDeg,selectedMarker,trackedMarkers,markerMatch,note,recordedAt");
            for (var i = 0; i < report.trackingSamples.Count; i++)
            {
                var s = report.trackingSamples[i];
                sb.Append(s.distanceCm.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(CsvField(s.condition)).Append(',')
                  .Append(CsvField(s.trackingState)).Append(',')
                  .Append(F1(s.stabilityPercent)).Append(',')
                  .Append(F1(s.measuredDistanceCm)).Append(',')
                  .Append(F1(s.measuredTiltDeg)).Append(',')
                  .Append(CsvField(s.selectedMarker)).Append(',')
                  .Append(CsvField(s.trackedMarkers)).Append(',')
                  .Append(s.markerMatch ? "true" : "false").Append(',')
                  .Append(CsvField(s.note)).Append(',')
                  .AppendLine(CsvField(s.recordedAt));
            }

            sb.AppendLine();
            sb.AppendLine("# Table 2 - Axis Alignment (S3-04)");
            sb.AppendLine("viewAngle,point,xUnits,yUnits,paperXCm,paperYCm,deviationMm,verdict,trackingState,measuredDistanceCm,measuredTiltDeg,offsetXMm,offsetZMm,metersPerUnit,selectedMarker,trackedMarkers,markerMatch,recordedAt");
            for (var i = 0; i < report.alignmentSamples.Count; i++)
            {
                var a = report.alignmentSamples[i];
                sb.Append(CsvField(a.viewAngle)).Append(',')
                  .Append(CsvField(a.point)).Append(',')
                  .Append(F2(a.xUnits)).Append(',')
                  .Append(F2(a.yUnits)).Append(',')
                  .Append(F2(a.paperXCm)).Append(',')
                  .Append(F2(a.paperYCm)).Append(',')
                  .Append(F1(a.deviationMm)).Append(',')
                  .Append(CsvField(a.verdict)).Append(',')
                  .Append(CsvField(a.trackingState)).Append(',')
                  .Append(F1(a.measuredDistanceCm)).Append(',')
                  .Append(F1(a.measuredTiltDeg)).Append(',')
                  .Append(F2(a.offsetXMm)).Append(',')
                  .Append(F2(a.offsetZMm)).Append(',')
                  .Append(F4(a.metersPerUnit)).Append(',')
                  .Append(CsvField(a.selectedMarker)).Append(',')
                  .Append(CsvField(a.trackedMarkers)).Append(',')
                  .Append(a.markerMatch ? "true" : "false").Append(',')
                  .AppendLine(CsvField(a.recordedAt));
            }

            sb.AppendLine();
            sb.AppendLine("# Table 3 - Marker 1:1 Reference Verification (A1.5-Universal v2)");
            sb.AppendLine("featureId,featureLabel,method,expectedMm,measuredArMm,signedErrorMm,errorMm,errorPercent,scaleRatio,verdict,trackingState,measuredDistanceCm,measuredTiltDeg,selectedMarker,trackedMarkers,markerMatch,recordedAt");
            for (var i = 0; i < report.markerVerificationSamples.Count; i++)
            {
                var mv = report.markerVerificationSamples[i];
                sb.Append(CsvField(mv.featureId)).Append(',')
                  .Append(CsvField(mv.featureLabel)).Append(',')
                  .Append(CsvField(mv.method)).Append(',')
                  .Append(F2(mv.expectedMm)).Append(',')
                  .Append(F2(mv.measuredArMm)).Append(',')
                  .Append(F2(mv.signedErrorMm)).Append(',')
                  .Append(F2(mv.errorMm)).Append(',')
                  .Append(F2(mv.errorPercent)).Append(',')
                  .Append(F4(mv.scaleRatio)).Append(',')
                  .Append(CsvField(mv.verdict)).Append(',')
                  .Append(CsvField(mv.trackingState)).Append(',')
                  .Append(F1(mv.measuredDistanceCm)).Append(',')
                  .Append(F1(mv.measuredTiltDeg)).Append(',')
                  .Append(CsvField(mv.selectedMarker)).Append(',')
                  .Append(CsvField(mv.trackedMarkers)).Append(',')
                  .Append(mv.markerMatch ? "true" : "false").Append(',')
                  .AppendLine(CsvField(mv.recordedAt));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Tạo nội dung Markdown gồm 2 bảng đo Gate 1 sẵn sàng dán vào báo cáo hoặc research-notes.md.
        /// </summary>
        public static string ToMarkdown(CalibrationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            var sb = new StringBuilder();
            var session = report.session ?? new CalibrationReport.SessionInfo();
            var summary = report.summary ?? new CalibrationReport.Gate1Summary();

            sb.AppendLine("## Kết quả đo kiểm Gate 1 — " + SafeText(session.targetId, "(chưa đặt TargetId)"));
            sb.AppendLine();
            sb.AppendLine($"- **Thời gian xuất:** {SafeText(session.exportedAt, "-")}");
            sb.AppendLine($"- **Marker chọn / Vuforia Target:** `{SafeText(session.targetId, "-")}` / `{SafeText(session.vuforiaTargetName, "-")}` (Width = `{F3(session.targetWidthMeters)} m`)");
            sb.AppendLine($"- **Thiết bị:** {SafeText(session.deviceModel, "-")} ({SafeText(session.operatingSystem, "-")}) · App v{SafeText(session.appVersion, "-")}");
            sb.AppendLine($"- **Hiệu chuẩn đang dùng:** Offset `X = {F2(session.activeOffsetXMm)} mm`, `Z = {F2(session.activeOffsetZMm)} mm` | Scale `{F4(session.activeMetersPerUnit)} m/đv` ({(session.hasSavedOverride ? "Đã lưu override" : "Mặc định")})");
            sb.AppendLine($"- **Kết luận tự động:** **{SafeText(summary.verdict, "-")}** (Tracking gần: {summary.trackingNearOk}/{summary.trackingNearTotal}; Lệch thẳng tối đa: {F1(summary.straightViewMaxDeviationMm)} mm; Lệch marker: {summary.markerMismatchCount})");
            sb.AppendLine();

            sb.AppendLine("### Bảng 1: Khả năng nhận diện theo khoảng cách, góc nghiêng và che tay (S2-03)");
            sb.AppendLine();
            sb.AppendLine("| Cự ly | 0° | 30° | 60° | Che tay ~30% |");
            sb.AppendLine("| :---: | --- | --- | --- | --- |");

            for (var d = 0; d < CalibrationMeasurementSession.StandardDistancesCm.Length; d++)
            {
                var dist = CalibrationMeasurementSession.StandardDistancesCm[d];
                sb.Append($"| **{dist} cm** |");
                for (var c = 0; c < CalibrationMeasurementSession.StandardConditions.Length; c++)
                {
                    var sample = CalibrationMeasurementSession.FindInList(
                        report.trackingSamples,
                        dist,
                        CalibrationMeasurementSession.StandardConditions[c]);
                    sb.Append(' ').Append(FormatTrackingCell(sample)).Append(" |");
                }
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("### Bảng 2: Độ lệch hệ trục AR so với hệ trục in trên giấy (S3-04)");
            sb.AppendLine();
            sb.AppendLine("| Điểm kiểm tra | Tọa độ trên giấy (cm) | Nhìn thẳng (0°) | Nghiêng 30° | Nghiêng 60° | Đánh giá (0°) |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | --- |");

            for (var p = 0; p < CalibrationMeasurementSession.StandardCheckPoints.Length; p++)
            {
                var cp = CalibrationMeasurementSession.StandardCheckPoints[p];
                var paperScaleCm = (session.activeMetersPerUnit > 0f ? session.activeMetersPerUnit : 0.01f) * 100f;
                var straight = CalibrationMeasurementSession.FindInList(report.alignmentSamples, "0°", cp.Name);
                var tilt30 = CalibrationMeasurementSession.FindInList(report.alignmentSamples, "30°", cp.Name);
                var tilt60 = CalibrationMeasurementSession.FindInList(report.alignmentSamples, "60°", cp.Name);
                var refSample = straight ?? tilt30 ?? tilt60;
                var paperX = refSample != null ? refSample.paperXCm : cp.XUnits * paperScaleCm;
                var paperY = refSample != null ? refSample.paperYCm : cp.YUnits * paperScaleCm;
                var verdict = straight != null ? straight.verdict : "Chưa đo";

                sb.Append($"| **{cp.Name}** ({F1(cp.XUnits)}; {F1(cp.YUnits)}) | ({F2(paperX)}; {F2(paperY)}) cm | ")
                  .Append(FormatAlignmentCell(straight)).Append(" | ")
                  .Append(FormatAlignmentCell(tilt30)).Append(" | ")
                  .Append(FormatAlignmentCell(tilt60)).Append(" | ")
                  .Append(verdict).AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("### Bảng 3: Đối chứng mốc đặc trưng marker A1.5-Universal v2 (tỉ lệ 1:1)");
            sb.AppendLine();
            sb.AppendLine("| Mốc đặc trưng | Phương pháp | Chuẩn thật (mm) | Đo AR (mm) | Sai số (mm / %) | Tỉ lệ thực | Đánh giá |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | --- |");

            if (report.markerVerificationSamples.Count == 0)
            {
                for (var i = 0; i < MarkerFeatureSpec.StandardPresets.Length; i++)
                {
                    var preset = MarkerFeatureSpec.StandardPresets[i];
                    sb.AppendLine($"| **{preset.Label}** | _Chưa đo_ | {F1(preset.ExpectedMm)} | - | - | - | Chưa đo |");
                }
            }
            else
            {
                for (var i = 0; i < report.markerVerificationSamples.Count; i++)
                {
                    var mv = report.markerVerificationSamples[i];
                    var mismatchTag = mv.markerMatch ? string.Empty : " (LỆCH MARKER!)";
                    sb.Append($"| **{SafeText(mv.featureLabel, mv.featureId)}** | {MarkerFeatureSpec.FormatMethodLabel(mv.method)} | ")
                      .Append($"{F1(mv.expectedMm)} | {F1(mv.measuredArMm)} | ")
                      .Append($"{mv.signedErrorMm:+0.0;-0.0;0.0} mm ({mv.errorPercent:+0.0;-0.0;0.0}%) | ")
                      .Append($"{F4(mv.scaleRatio)} | {SafeText(mv.verdict, "-")}{mismatchTag} |").AppendLine();
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Xuất báo cáo ra 3 tệp (.json, .csv, .md) trong thư mục chỉ định.
        /// </summary>
        public static CalibrationMeasurementSession.ExportResult ExportToDirectory(
            CalibrationReport report,
            string directoryPath,
            DateTime? timestampLocal = null)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                throw new ArgumentException("Thư mục xuất báo cáo không được để trống.", nameof(directoryPath));
            }

            Directory.CreateDirectory(directoryPath);

            var stamp = (timestampLocal ?? DateTime.Now).ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var safeId = SanitizeFileName(report.session != null ? report.session.targetId : null);
            var baseName = $"calib_{safeId}_{stamp}";

            var jsonPath = Path.Combine(directoryPath, baseName + ".json");
            var csvPath = Path.Combine(directoryPath, baseName + ".csv");
            var mdPath = Path.Combine(directoryPath, baseName + ".md");

            var json = ToJson(report);
            var csv = ToCsv(report);
            var markdown = ToMarkdown(report);

            var utf8WithBom = new UTF8Encoding(true);
            File.WriteAllText(jsonPath, json, utf8WithBom);
            File.WriteAllText(csvPath, csv, utf8WithBom);
            File.WriteAllText(mdPath, markdown, utf8WithBom);

            return new CalibrationMeasurementSession.ExportResult(jsonPath, csvPath, mdPath, markdown);
        }

        /// <summary>
        /// Tạo bản chụp nhanh thông số hiện tại dạng văn bản gọn để dán ghi chú nhanh.
        /// </summary>
        public static string FormatQuickSnapshot(
            CalibrationReport.SessionInfo session,
            string trackingState,
            float distanceCm,
            float tiltDeg,
            string trackedMarkers)
        {
            session = session ?? new CalibrationReport.SessionInfo();
            return string.Format(
                CultureInfo.InvariantCulture,
                "[{0}] Target={1} (Vuforia={2}) | ActiveTracked={3} | State={4} | Dist={5:F1}cm | Tilt={6:F1}deg | Offset=({7:F2}, {8:F2})mm | Scale={9:F4}m/đv",
                SafeText(session.exportedAt, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                SafeText(session.targetId, "-"),
                SafeText(session.vuforiaTargetName, "-"),
                SafeText(trackedMarkers, "Không có"),
                SafeText(trackingState, "Unknown"),
                distanceCm,
                tiltDeg,
                session.activeOffsetXMm,
                session.activeOffsetZMm,
                session.activeMetersPerUnit);
        }

        private static string FormatTrackingCell(CalibrationReport.TrackingSample sample)
        {
            if (sample == null)
            {
                return "_Chưa đo_";
            }

            var markerTag = string.IsNullOrEmpty(sample.trackedMarkers)
                ? string.Empty
                : $" [{sample.trackedMarkers}]";
            var mismatchTag = sample.markerMatch ? string.Empty : " (LỆCH MARKER!)";
            var noteTag = string.IsNullOrWhiteSpace(sample.note) ? string.Empty : $" · {sample.note}";
            return $"{sample.trackingState} ({F0(sample.stabilityPercent)}%, {F1(sample.measuredDistanceCm)} cm / {F0(sample.measuredTiltDeg)}°){markerTag}{mismatchTag}{noteTag}";
        }

        private static string FormatAlignmentCell(CalibrationReport.AlignmentSample sample)
        {
            if (sample == null)
            {
                return "_Chưa đo_";
            }

            var mismatchTag = sample.markerMatch ? string.Empty : " (LỆCH MARKER!)";
            return $"{F1(sample.deviationMm)} mm ({sample.trackingState}){mismatchTag}";
        }

        private static string CsvField(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var needsQuotes = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            if (!needsQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "unknown";
            }

            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(raw.Length);
            for (var i = 0; i < raw.Length; i++)
            {
                var c = raw[i];
                sb.Append(Array.IndexOf(invalid, c) >= 0 || char.IsWhiteSpace(c) ? '_' : c);
            }
            return sb.ToString();
        }

        private static string SafeText(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static string F0(float value) => value.ToString("F0", CultureInfo.InvariantCulture);
        private static string F1(float value) => value.ToString("F1", CultureInfo.InvariantCulture);
        private static string F2(float value) => value.ToString("F2", CultureInfo.InvariantCulture);
        private static string F3(float value) => value.ToString("F3", CultureInfo.InvariantCulture);
        private static string F4(float value) => value.ToString("F4", CultureInfo.InvariantCulture);
    }
}
