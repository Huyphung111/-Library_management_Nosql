namespace LibraryManagement.Web.ViewModels.Shared;

/// <summary>
/// Thông tin phân trang cho các trang danh mục (Sách, Thể loại, Độc giả).
/// Vẽ bằng partial Views/Shared/_Pager.cshtml.
/// </summary>
public class PagerVM
{
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    /// <summary>Bộ lọc đang dùng (từ khóa, thể loại, trạng thái...) để giữ lại khi chuyển trang.</summary>
    public Dictionary<string, string?> Query { get; set; } = new();

    /// <summary>
    /// Cắt danh sách theo trang. Trang ngoài phạm vi thì kéo về trang hợp lệ gần nhất.
    /// </summary>
    public static List<T> Paginate<T>(List<T> items, int page, int pageSize, out PagerVM pager,
                                      Dictionary<string, string?>? query = null)
    {
        var totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        pager = new PagerVM { Page = page, TotalPages = totalPages, Query = query ?? new() };
        return items.Skip((page - 1) * pageSize).Take(pageSize).ToList();
    }
}
