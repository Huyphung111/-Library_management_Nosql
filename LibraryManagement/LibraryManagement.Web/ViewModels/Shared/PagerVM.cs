namespace LibraryManagement.Web.ViewModels.Shared;

/// <summary>
/// Thông tin phân trang cho các trang danh sách (danh mục của Thủ thư, các trang của Độc giả).
/// Vẽ bằng partial Views/Shared/_Pager.cshtml.
/// </summary>
public class PagerVM
{
    /// <summary>Trang đang xem (có thể nằm ngoài 1..TotalPages khi người dùng nhập sai).</summary>
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    /// <summary>Tên loại dữ liệu trong câu báo lỗi, ví dụ "sách", "độc giả", "phiếu mượn".</summary>
    public string ItemName { get; set; } = "dữ liệu";

    /// <summary>Icon Bootstrap của khung báo lỗi, theo từng trang.</summary>
    public string Icon { get; set; } = "bi-journal-x";

    /// <summary>Bộ lọc đang dùng (từ khóa, thể loại, trạng thái...) để giữ lại khi chuyển trang.</summary>
    public Dictionary<string, string?> Query { get; set; } = new();

    /// <summary>Trang nhập vào không tồn tại (0, số âm hoặc lớn hơn số trang) trong khi vẫn có dữ liệu.</summary>
    public bool IsOutOfRange { get; set; }

    /// <summary>Chữ người dùng gõ ở ô số trang, dùng trong câu báo lỗi (giữ nguyên cả khi gõ "abc", "2.5").</summary>
    public string PageText { get; set; } = "1";

    /// <summary>
    /// Cắt danh sách theo trang. rawPage là giá trị ?page= trên địa chỉ (controller truyền Request.Query["page"]).
    /// Trống thì là trang 1. Trang không tồn tại (0, số âm, quá số trang, hoặc không phải số nguyên) thì trả danh sách rỗng
    /// và đánh dấu IsOutOfRange để giao diện báo "Trang X không có ... nào" (giống trang chủ) thay vì tự chuyển trang.
    /// </summary>
    public static List<T> Paginate<T>(List<T> items, string? rawPage, int pageSize, out PagerVM pager,
                                      Dictionary<string, string?>? query = null,
                                      string itemName = "dữ liệu", string icon = "bi-journal-x")
    {
        rawPage = rawPage?.Trim();
        var isInt = int.TryParse(rawPage, out var page);
        if (string.IsNullOrEmpty(rawPage)) { page = 1; isInt = true; }

        var totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)pageSize));
        pager = new PagerVM
        {
            Page = isInt ? page : 0,   // không phải số nguyên: coi như trang 0 để nút "Sau" dẫn về trang 1
            PageText = isInt ? page.ToString() : rawPage!,
            TotalPages = totalPages,
            ItemName = itemName,
            Icon = icon,
            Query = query ?? new(),
            IsOutOfRange = items.Count > 0 && (!isInt || page < 1 || page > totalPages)
        };
        if (pager.IsOutOfRange) return new List<T>();

        // Không có dữ liệu: coi như trang 1 (trang đó tự hiện "chưa có ...")
        if (items.Count == 0) pager.Page = 1;
        return items.Skip((pager.Page - 1) * pageSize).Take(pageSize).ToList();
    }
}
