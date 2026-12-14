using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Grapher.Core;
using Unity.Collections;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Grapher.Graphing
{
    /// <summary>
    /// Vẽ y = f(x) trên [a, b] dưới GraphRoot: đường cong (LineRenderer), miền giữa đồ thị và Ox (Mesh)
    /// và khối tròn xoay quanh Ox (Mesh). Có thêm đồ thị dưới y = g(x) thì miền nằm giữa hai đồ thị
    /// và khối có lõi rỗng bán kính g(x) (mặt cắt hình vành khăn).
    /// 1 đơn vị đồ thị = 1 đơn vị local của GraphRoot; phiếu giấy là mặt phẳng XZ.
    /// Hệ số (ví dụ k trong k*sqrt(x)) phải được khai báo bằng SetParameter trước khi gọi Draw.
    /// Đường cong bị cắt tại điểm gián đoạn: mỗi đoạn liền vẽ bằng một LineRenderer, các bản sao của _curve
    /// được tạo sẵn trong Awake; đổi hệ số hoặc cận chỉ ghi lại vị trí đỉnh, không tạo mesh hay object mới.
    /// </summary>
    public class GraphRenderer : MonoBehaviour, IGraphRenderer
    {
        private const int MaxCurveSegments = 8;
        private const int MinDiskCount = 4;
        private const int MaxDiskCount = 32;

        [Header("Thành phần")]
        [SerializeField] private LineRenderer _curve;
        [SerializeField] private MeshFilter _area;
        [SerializeField] private MeshFilter _solid;

        [Header("Lấy mẫu")]
        [Tooltip("Số điểm lấy mẫu trên [a, b]")]
        [SerializeField] private int _sampleCount = 200;

        [Header("Khối tròn xoay")]
        [Tooltip("Số đoạn chia mỗi vòng quanh Ox")]
        [SerializeField] private int _solidSegments = 48;

        [Tooltip("360 = khối đầy đủ (nửa dưới nằm dưới mặt giấy); 180 = chỉ nửa nổi trên giấy")]
        [SerializeField] private float _solidSweepDegrees = 360f;

        [Header("Khám phá bằng thanh trượt")]
        [Tooltip("Số đoạn quanh mỗi đĩa và lát cắt")]
        [SerializeField] private int _explorationSegments = 32;

        [Tooltip("Độ nâng khỏi mặt giấy (đơn vị đồ thị) để không bị nhấp nháy với giấy")]
        [SerializeField] private float _areaLift = 0.01f;
        [SerializeField] private float _curveLift = 0.02f;

        [Tooltip("Chỉ vẽ phần đường cong có |y| không vượt quá giá trị này (đơn vị đồ thị = cm); miền và khối không đổi")]
        [SerializeField] private float _curveYMax = 10f;

        [Tooltip("Màu đường cong của đồ thị dưới y = g(x) (Bài 3: y = x² màu cam)")]
        [SerializeField] private Color _lowerCurveColor = new Color(0.91f, 0.45f, 0.05f);

        [Header("Vẽ thử khi chạy (để trống thì không vẽ)")]
        [SerializeField] private string _initialExpression = "sqrt(x)";
        [SerializeField] private float _initialA = 0f;
        [SerializeField] private float _initialB = 4f;

        private readonly Dictionary<string, float> _parameters = new Dictionary<string, float>();
        private CompiledFunction _function;
        private CompiledFunction _lowerFunction;
        private float _a;
        private float _b;

        private Vector2[] _samples;
        private LineRenderer[] _curves;
        private Vector3[] _curvePositions;
        private NativeArray<Vector3> _curveNative;
        private Vector2Int[] _curveSegments;
        private bool _warnedTruncated;

        private Vector2[] _lowerSamples;
        private LineRenderer[] _lowerCurves;
        private Vector3[] _lowerCurvePositions;
        private NativeArray<Vector3> _lowerCurveNative;
        private Vector2Int[] _lowerCurveSegments;
        private Material _lowerCurveMaterial;

        private Vector3[] _areaVertices;
        private Mesh _areaMesh;

        private Vector3[] _solidVertices;
        private int[] _solidTriangles;
        private Mesh _solidMesh;

        private MeshFilter _diskStack;
        private Mesh _diskStackMesh;
        private Vector3[] _diskStackVertices;
        private int[] _diskStackTriangles;
        private readonly float[] _diskRadii = new float[MaxDiskCount];
        private MeshFilter _crossSection;
        private Mesh _crossSectionMesh;
        private Vector3[] _crossSectionVertices;
        private int[] _crossSectionTriangles;
        private bool _diskStackVisible;
        private bool _crossSectionVisible;

        public int DiskCount { get; private set; } = MinDiskCount;
        public float SliceX { get; private set; }
        public float SliceRadius { get; private set; }
        public float SliceInnerRadius { get; private set; }

        private readonly Stopwatch _stopwatch = new Stopwatch();

        /// <summary>Thời gian lấy mẫu f(x) (NCalc) lần dựng gần nhất, mili giây.</summary>
        public double LastSampleMilliseconds { get; private set; }

        /// <summary>Tổng thời gian dựng lại đường cong, miền và khối lần gần nhất, mili giây.</summary>
        public double LastRebuildMilliseconds { get; private set; }

        private void Awake()
        {
            _samples = new Vector2[_sampleCount];
            _curvePositions = new Vector3[_sampleCount * 2];
            _curveNative = new NativeArray<Vector3>(_curvePositions.Length, Allocator.Persistent);
            _curveSegments = new Vector2Int[MaxCurveSegments];
            _curve.useWorldSpace = false;
            _curves = new LineRenderer[MaxCurveSegments];
            _curves[0] = _curve;
            for (var k = 1; k < _curves.Length; k++)
            {
                _curves[k] = CloneCurve(_curve.name + " " + k);
            }

            _lowerSamples = new Vector2[_sampleCount];
            _lowerCurvePositions = new Vector3[_sampleCount * 2];
            _lowerCurveNative = new NativeArray<Vector3>(_lowerCurvePositions.Length, Allocator.Persistent);
            _lowerCurveSegments = new Vector2Int[MaxCurveSegments];
            // Material của đường cong quyết định màu, nên đồ thị dưới dùng bản sao material với màu riêng.
            _lowerCurveMaterial = new Material(_curve.sharedMaterial) { name = "GraphLowerCurve", color = _lowerCurveColor };
            _lowerCurves = new LineRenderer[MaxCurveSegments];
            for (var k = 0; k < _lowerCurves.Length; k++)
            {
                _lowerCurves[k] = CloneCurve(_curve.name + " Lower " + k);
                _lowerCurves[k].sharedMaterial = _lowerCurveMaterial;
            }
            _areaVertices = new Vector3[_sampleCount * 2];

            var normals = new Vector3[_areaVertices.Length];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.up;
            }

            _areaMesh = new Mesh { name = "GraphArea" };
            _areaMesh.MarkDynamic();
            _areaMesh.vertices = _areaVertices;
            _areaMesh.normals = normals;
            _areaMesh.triangles = CurveGeometry.CreateAreaTriangles(_sampleCount);
            _area.sharedMesh = _areaMesh;

            _solidVertices = new Vector3[SolidGeometry.VertexCount(_sampleCount, _solidSegments)];
            _solidTriangles = new int[SolidGeometry.TriangleIndexCount(_sampleCount, _solidSegments)];
            _solidMesh = new Mesh { name = "GraphSolid" };
            if (_solidVertices.Length > ushort.MaxValue)
            {
                _solidMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            _solidMesh.MarkDynamic();
            _solid.sharedMesh = _solidMesh;

            CreateExplorationMeshes();

            Clear();
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(_initialExpression))
            {
                return;
            }

            var error = Draw(_initialExpression, _initialA, _initialB, transform.parent);
            if (error != null)
            {
                Debug.LogWarning(error, this);
                return;
            }

            Debug.Log($"[GraphRenderer] {_initialExpression}: dựng lại {LastRebuildMilliseconds:F2} ms " +
                      $"(lấy mẫu {LastSampleMilliseconds:F2} ms), {_sampleCount} mẫu × {_solidSegments} đoạn, " +
                      $"{_solidVertices.Length} đỉnh khối", this);
        }

        private void OnDestroy()
        {
            Destroy(_areaMesh);
            Destroy(_solidMesh);
            Destroy(_diskStackMesh);
            Destroy(_crossSectionMesh);
            Destroy(_lowerCurveMaterial);
            for (var k = 1; k < _curves.Length; k++)
            {
                if (_curves[k] != null)
                {
                    Destroy(_curves[k].gameObject);
                }
            }
            foreach (var curve in _lowerCurves)
            {
                if (curve != null)
                {
                    Destroy(curve.gameObject);
                }
            }
            if (_curveNative.IsCreated)
            {
                _curveNative.Dispose();
            }
            if (_lowerCurveNative.IsCreated)
            {
                _lowerCurveNative.Dispose();
            }
        }

        // Bản sao chỉ có LineRenderer (không Instantiate cả GameObject của _curve, vì nó có thể mang GraphRenderer).
        private LineRenderer CloneCurve(string name)
        {
            var source = _curve.transform;
            var clone = new GameObject(name);
            clone.layer = _curve.gameObject.layer;
            clone.transform.SetParent(source.parent, false);
            clone.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            clone.transform.localScale = source.localScale;

            var line = clone.AddComponent<LineRenderer>();
            line.sharedMaterials = _curve.sharedMaterials;
            line.widthCurve = _curve.widthCurve;
            line.widthMultiplier = _curve.widthMultiplier;
            line.colorGradient = _curve.colorGradient;
            line.numCornerVertices = _curve.numCornerVertices;
            line.numCapVertices = _curve.numCapVertices;
            line.alignment = _curve.alignment;
            line.textureMode = _curve.textureMode;
            line.shadowCastingMode = _curve.shadowCastingMode;
            line.receiveShadows = _curve.receiveShadows;
            line.sortingLayerID = _curve.sortingLayerID;
            line.sortingOrder = _curve.sortingOrder;
            line.useWorldSpace = false;
            line.loop = false;
            line.enabled = _curve.enabled;
            return line;
        }

        public string Draw(string expression, float a, float b, Transform parent)
        {
            return Draw(expression, null, a, b, parent);
        }

        public string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent)
        {
            if (!TryCompile(upperExpression, out var function, out var error))
            {
                return error;
            }

            CompiledFunction lowerFunction = null;
            if (!string.IsNullOrWhiteSpace(lowerExpression) && !TryCompile(lowerExpression, out lowerFunction, out error))
            {
                return "Đồ thị dưới: " + error;
            }

            // Kiểm tra trước khi thay hàm đang vẽ (kể cả a < b): lỗi thì giữ nguyên hình cũ.
            var domainError = ValidateDomain(function, lowerFunction, a, b);
            if (domainError != null)
            {
                return domainError;
            }

            _function = function;
            _lowerFunction = lowerFunction;
            _warnedTruncated = false;
            if (parent != null && transform.parent != parent)
            {
                transform.SetParent(parent, false);
            }
            _a = a;
            _b = b;
            Rebuild();
            return null;
        }

        public string UpdateRange(float a, float b)
        {
            if (_function == null)
            {
                return "Chưa có hàm số để vẽ.";
            }
            if (!(a < b))
            {
                return "Cận dưới a phải nhỏ hơn cận trên b.";
            }

            var domainError = ValidateDomain(_function, _lowerFunction, a, b);
            if (domainError != null)
            {
                return domainError;
            }

            _a = a;
            _b = b;
            Rebuild();
            return null;
        }

        public void SetParameter(string name, float value)
        {
            _parameters[name] = value;
            if (_function == null)
            {
                return;
            }

            _function.SetParameter(name, value);
            _lowerFunction?.SetParameter(name, value);
            Rebuild();
        }

        private bool TryCompile(string expression, out CompiledFunction function, out string error)
        {
            if (!CompiledFunction.TryCompile(expression, out function, out error, _parameters.Keys.ToArray()))
            {
                return false;
            }

            foreach (var parameter in _parameters)
            {
                function.SetParameter(parameter.Key, parameter.Value);
            }
            return true;
        }

        // Hàm có tiệm cận hoặc ra ngoài tập xác định trong [a, b]: báo lỗi thay vì vẽ gai.
        // Một đồ thị: không bắt f ≥ 0 vì miền tô cho phép f đổi dấu; khối dùng |f|, chồng đĩa và lát cắt tự kiểm tra f ≥ 0.
        // Hai đồ thị: cần 0 ≤ g ≤ f để khối có lõi rỗng đúng nghĩa.
        private static string ValidateDomain(CompiledFunction upper, CompiledFunction lower, float a, float b)
        {
            return lower == null
                ? DomainValidator.Validate(upper, a, b, requireNonNegative: false)
                : DomainValidator.ValidateBetween(upper, lower, a, b);
        }

        public string SetDiskCount(int count)
        {
            if (count < MinDiskCount || count > MaxDiskCount)
            {
                return $"Số đĩa phải từ {MinDiskCount} đến {MaxDiskCount}.";
            }
            if (_function == null)
            {
                return "Chưa có hàm số để vẽ.";
            }

            var previousCount = DiskCount;
            DiskCount = count;
            if (!TryFillDiskStack(out var error))
            {
                DiskCount = previousCount;
                return error;
            }
            _solid.GetComponent<MeshRenderer>().enabled = false;
            _crossSectionVisible = false;
            _crossSection.GetComponent<MeshRenderer>().enabled = false;
            _diskStackVisible = true;
            _diskStack.GetComponent<MeshRenderer>().enabled = true;
            return null;
        }

        public string SetSlicePosition(float x)
        {
            if (_function == null)
            {
                return "Chưa có hàm số để vẽ.";
            }
            if (x < _a || x > _b)
            {
                return "Vị trí lát cắt phải nằm trong khoảng từ a đến b.";
            }

            var value = _function.Evaluate(x);
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return "Hàm số không xác định tại vị trí lát cắt này.";
            }
            if (value < 0d)
            {
                return "Bán kính f(x) phải không âm tại vị trí lát cắt.";
            }

            var innerValue = _lowerFunction?.Evaluate(x) ?? 0d;
            if (double.IsNaN(innerValue) || double.IsInfinity(innerValue))
            {
                return "Đồ thị dưới không xác định tại vị trí lát cắt này.";
            }
            if (innerValue < 0d || innerValue > value)
            {
                return "Bán kính trong g(x) phải nằm trong khoảng từ 0 đến f(x) tại vị trí lát cắt.";
            }

            SliceX = x;
            SliceRadius = (float)value;
            SliceInnerRadius = (float)innerValue;
            CrossSectionGeometry.Fill(SliceX, SliceRadius, SliceInnerRadius, _explorationSegments,
                _solidSweepDegrees * Mathf.Deg2Rad, _crossSectionVertices, _crossSectionTriangles);
            _crossSectionMesh.vertices = _crossSectionVertices;
            _crossSectionMesh.triangles = _crossSectionTriangles;
            _crossSectionMesh.RecalculateBounds();
            _solid.GetComponent<MeshRenderer>().enabled = false;
            _diskStackVisible = false;
            _diskStack.GetComponent<MeshRenderer>().enabled = false;
            _crossSectionVisible = true;
            _crossSection.GetComponent<MeshRenderer>().enabled = true;
            return null;
        }

        public void SetLayerVisible(GraphLayer layer, bool visible)
        {
            switch (layer)
            {
                case GraphLayer.Curve:
                    foreach (var curve in _curves)
                    {
                        curve.enabled = visible;
                    }
                    foreach (var curve in _lowerCurves)
                    {
                        curve.enabled = visible;
                    }
                    break;
                case GraphLayer.Area:
                    _area.GetComponent<MeshRenderer>().enabled = visible;
                    break;
                case GraphLayer.Solid:
                    _solid.GetComponent<MeshRenderer>().enabled = visible;
                    break;
                case GraphLayer.DiskStack:
                    _diskStackVisible = visible;
                    _diskStack.GetComponent<MeshRenderer>().enabled = visible;
                    break;
                case GraphLayer.CrossSection:
                    _crossSectionVisible = visible;
                    _crossSection.GetComponent<MeshRenderer>().enabled = visible;
                    break;
            }
        }

        public void Clear()
        {
            _function = null;
            _lowerFunction = null;
            foreach (var curve in _curves)
            {
                curve.positionCount = 0;
            }
            foreach (var curve in _lowerCurves)
            {
                curve.positionCount = 0;
            }
            for (var i = 0; i < _areaVertices.Length; i++)
            {
                _areaVertices[i] = Vector3.zero;
            }
            _areaMesh.vertices = _areaVertices;
            _areaMesh.RecalculateBounds();

            Array.Clear(_solidVertices, 0, _solidVertices.Length);
            Array.Clear(_solidTriangles, 0, _solidTriangles.Length);
            _solidMesh.vertices = _solidVertices;
            _solidMesh.triangles = _solidTriangles;
            _solidMesh.RecalculateBounds();

            _diskStackVisible = false;
            _crossSectionVisible = false;
            if (_diskStack != null) _diskStack.GetComponent<MeshRenderer>().enabled = false;
            if (_crossSection != null) _crossSection.GetComponent<MeshRenderer>().enabled = false;
        }

        private void Rebuild()
        {
            _stopwatch.Restart();
            CurveGeometry.Sample(_function, _a, _b, _samples);
            var lowerSamples = _lowerFunction != null ? _lowerSamples : null;
            if (lowerSamples != null)
            {
                CurveGeometry.Sample(_lowerFunction, _a, _b, lowerSamples);
            }
            LastSampleMilliseconds = _stopwatch.Elapsed.TotalMilliseconds;

            var truncated = UpdateCurves(_function, _samples, _curves, _curvePositions, _curveNative, _curveSegments);
            if (lowerSamples != null)
            {
                truncated |= UpdateCurves(_lowerFunction, lowerSamples, _lowerCurves, _lowerCurvePositions,
                    _lowerCurveNative, _lowerCurveSegments);
            }
            else
            {
                foreach (var curve in _lowerCurves)
                {
                    curve.positionCount = 0;
                }
            }
            if (truncated && !_warnedTruncated)
            {
                _warnedTruncated = true;
                Debug.LogWarning($"[GraphRenderer] Đường cong có hơn {MaxCurveSegments} đoạn, chỉ vẽ {MaxCurveSegments} đoạn đầu.", this);
            }

            CurveGeometry.FillAreaVertices(_samples, lowerSamples, _areaVertices, _areaLift);
            _areaMesh.vertices = _areaVertices;
            _areaMesh.RecalculateBounds();

            SolidGeometry.Fill(_samples, lowerSamples, _solidSegments, _solidSweepDegrees * Mathf.Deg2Rad,
                _solidVertices, _solidTriangles);
            _solidMesh.vertices = _solidVertices;
            _solidMesh.triangles = _solidTriangles;
            _solidMesh.RecalculateNormals();
            _solidMesh.RecalculateBounds();

            RebuildExplorationMeshes();

            LastRebuildMilliseconds = _stopwatch.Elapsed.TotalMilliseconds;
        }

        // Ghi đường cong của một đồ thị vào bộ LineRenderer của nó; trả về true nếu có đoạn bị bỏ vì quá MaxCurveSegments.
        private bool UpdateCurves(CompiledFunction function, Vector2[] samples, LineRenderer[] curves,
            Vector3[] positions, NativeArray<Vector3> native, Vector2Int[] segments)
        {
            var segmentCount = CurveGeometry.FillCurveSegments(function, samples, _curveYMax, _curveLift,
                positions, segments, out var truncated);
            var used = segmentCount > 0 ? segments[segmentCount - 1].x + segments[segmentCount - 1].y : 0;
            NativeArray<Vector3>.Copy(positions, native, used);
            for (var k = 0; k < curves.Length; k++)
            {
                if (k < segmentCount)
                {
                    var segment = segments[k];
                    curves[k].positionCount = segment.y;
                    curves[k].SetPositions(native.GetSubArray(segment.x, segment.y));
                }
                else
                {
                    curves[k].positionCount = 0;
                }
            }
            return truncated;
        }

        private void CreateExplorationMeshes()
        {
            var sourceRenderer = _solid.GetComponent<MeshRenderer>();
            _diskStack = CreateMeshChild("Disk Stack", sourceRenderer);
            _diskStackVertices = new Vector3[DiskStackGeometry.VertexCount(MaxDiskCount, _explorationSegments)];
            _diskStackTriangles = new int[DiskStackGeometry.TriangleIndexCount(MaxDiskCount, _explorationSegments)];
            _diskStackMesh = new Mesh { name = "GraphDiskStack" };
            _diskStackMesh.MarkDynamic();
            _diskStack.sharedMesh = _diskStackMesh;

            _crossSection = CreateMeshChild("Cross Section", sourceRenderer);
            _crossSectionVertices = new Vector3[CrossSectionGeometry.VertexCount(_explorationSegments)];
            _crossSectionTriangles = new int[CrossSectionGeometry.TriangleIndexCount(_explorationSegments)];
            _crossSectionMesh = new Mesh { name = "GraphCrossSection" };
            _crossSectionMesh.MarkDynamic();
            _crossSection.sharedMesh = _crossSectionMesh;
        }

        private MeshFilter CreateMeshChild(string name, MeshRenderer sourceRenderer)
        {
            var child = new GameObject(name);
            child.layer = _solid.gameObject.layer;
            child.transform.SetParent(_solid.transform.parent, false);
            child.transform.SetLocalPositionAndRotation(_solid.transform.localPosition, _solid.transform.localRotation);
            child.transform.localScale = _solid.transform.localScale;
            var filter = child.AddComponent<MeshFilter>();
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            meshRenderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
            meshRenderer.receiveShadows = sourceRenderer.receiveShadows;
            meshRenderer.enabled = false;
            return filter;
        }

        private bool TryFillDiskStack(out string error)
        {
            if (_lowerFunction != null)
            {
                error = "Chồng đĩa chưa hỗ trợ miền giữa hai đồ thị.";
                return false;
            }

            var width = (_b - _a) / DiskCount;
            for (var i = 0; i < DiskCount; i++)
            {
                var value = _function.Evaluate(_a + (i + 0.5f) * width);
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    error = "Không thể tạo chồng đĩa vì f(x) phải xác định trên đoạn đang xét.";
                    return false;
                }
                _diskRadii[i] = Mathf.Abs((float)value);
            }

            DiskStackGeometry.Fill(_a, _b, _diskRadii, DiskCount, MaxDiskCount, _explorationSegments,
                _solidSweepDegrees * Mathf.Deg2Rad, _diskStackVertices, _diskStackTriangles);
            _diskStackMesh.vertices = _diskStackVertices;
            _diskStackMesh.triangles = _diskStackTriangles;
            _diskStackMesh.RecalculateNormals();
            _diskStackMesh.RecalculateBounds();
            error = null;
            return true;
        }

        private void RebuildExplorationMeshes()
        {
            if (_diskStackVisible && !TryFillDiskStack(out _))
            {
                _diskStackVisible = false;
                _diskStack.GetComponent<MeshRenderer>().enabled = false;
            }
            if (_crossSectionVisible)
            {
                SetSlicePosition(Mathf.Clamp(SliceX, _a, _b));
            }
        }
    }
}
