namespace Grapher.Core
{
    /// <summary>Chọn gốc theo bài học. Khi không yêu cầu bài, router hoạt động tự do.</summary>
    public interface IWorksheetTracking
    {
        /// <summary>Yêu cầu một ID cụ thể. Có thể gọi lại khi quét lại cùng bài.</summary>
        void RequestWorksheet(string id);

        /// <summary>Đọc một lần để kiểm tra và vẽ bằng chính Origin trong kết quả.</summary>
        WorksheetSnapshot GetWorksheetSnapshot();

        /// <summary>Trả quyền chọn marker cho chế độ tự do khi rời bài.</summary>
        void ClearWorksheetRequest();
    }
}
