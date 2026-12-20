using System;
using System.Collections.Generic;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Dữ liệu một phiên đo Gate 1 cho một target: Bảng 1 nhận diện (S2-03) và Bảng 2 độ lệch hệ trục (S3-04).
    /// Trường public camelCase để JsonUtility xuất đúng tên khoá JSON.
    /// </summary>
    [Serializable]
    public class CalibrationReport
    {
        public string schemaVersion = "1.0";
        public SessionInfo session = new SessionInfo();
        public Gate1Summary summary = new Gate1Summary();
        public List<TrackingSample> trackingSamples = new List<TrackingSample>();
        public List<AlignmentSample> alignmentSamples = new List<AlignmentSample>();
        public List<MarkerVerificationSample> markerVerificationSamples = new List<MarkerVerificationSample>();

        /// <summary>Thông tin thiết bị và thông số hiệu chuẩn tại lúc xuất báo cáo.</summary>
        [Serializable]
        public class SessionInfo
        {
            public string exportedAt;
            public string targetId;
            public string vuforiaTargetName;
            public float targetWidthMeters;
            public string deviceModel;
            public string operatingSystem;
            public string appVersion;
            public string unityVersion;
            public float defaultOffsetXMm;
            public float defaultOffsetZMm;
            public float activeOffsetXMm;
            public float activeOffsetZMm;
            public float defaultMetersPerUnit;
            public float activeMetersPerUnit;
            public bool hasSavedOverride;
        }

        /// <summary>Một ô của Bảng 1: cự ly × tình huống (góc nghiêng hoặc che tay).</summary>
        [Serializable]
        public class TrackingSample
        {
            public int distanceCm;
            public string condition;
            public string trackingState;
            public float stabilityPercent;
            public float measuredDistanceCm;
            public float measuredTiltDeg;
            public string selectedMarker;
            public string trackedMarkers;
            public bool markerMatch;
            public string note;
            public string recordedAt;
        }

        /// <summary>Một ô của Bảng 2: góc nhìn × điểm kiểm tra trên hệ trục.</summary>
        [Serializable]
        public class AlignmentSample
        {
            public string viewAngle;
            public string point;
            public float xUnits;
            public float yUnits;
            public float paperXCm;
            public float paperYCm;
            public float deviationMm;
            public string verdict;
            public string trackingState;
            public float measuredDistanceCm;
            public float measuredTiltDeg;
            public float offsetXMm;
            public float offsetZMm;
            public float metersPerUnit;
            public string selectedMarker;
            public string trackedMarkers;
            public bool markerMatch;
            public string recordedAt;
        }

        /// <summary>Một ô của Bảng 3: đối chứng mốc đặc trưng marker A1.5-Universal v2 (tỉ lệ 1:1).</summary>
        [Serializable]
        public class MarkerVerificationSample
        {
            public string featureId;
            public string featureLabel;
            public string method;
            public float expectedMm;
            public float measuredArMm;
            public float signedErrorMm;
            public float errorMm;
            public float errorPercent;
            public float scaleRatio;
            public string verdict;
            public string trackingState;
            public float measuredDistanceCm;
            public float measuredTiltDeg;
            public string selectedMarker;
            public string trackedMarkers;
            public bool markerMatch;
            public string recordedAt;
        }

        /// <summary>Kết luận tự động cho tiêu chí 2–4 của Gate 1 (tiêu chí 1 xem số sao trên Target Manager).</summary>
        [Serializable]
        public class Gate1Summary
        {
            public int trackingRecorded;
            public int trackingTotal;
            public int trackingNearRecorded;
            public int trackingNearTotal;
            public int trackingNearOk;
            public bool trackingPass;
            public int alignmentRecorded;
            public int alignmentTotal;
            public int straightViewRecorded;
            public int straightViewTotal;
            public float straightViewMaxDeviationMm;
            public bool alignmentPass;
            public int markerVerificationRecorded;
            public int markerVerificationTotal;
            public float markerVerificationMaxErrorMm;
            public bool markerVerificationPass;
            public int markerMismatchCount;
            public string verdict;
        }
    }
}
