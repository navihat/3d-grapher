namespace Grapher.Core
{
    /// <summary>Trạng thái của đúng phiếu yêu cầu, độc lập với SDK tracking.</summary>
    public enum WorksheetTrackingState
    {
        Unknown,
        Lost,
        Direct,
        Extended
    }
}
