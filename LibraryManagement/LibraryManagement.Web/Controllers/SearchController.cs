using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Web.Services;
using LibraryManagement.Web.ViewModels.Search;
using LibraryManagement.Web.ViewModels.Shared;

namespace LibraryManagement.Web.Controllers;

/// <summary>
/// UC11: Tra cứu phiếu mượn phía Thủ thư.
/// </summary>
[Authorize(Roles = "Librarian")]
public class SearchController : Controller
{
    private readonly SearchService _search;

    public SearchController(SearchService search)
    {
        _search = search;
    }

    // Số phiếu mỗi trang ở Tra cứu phiếu mượn
    private const int PageSize = 10;

    // Hiển thị kết quả tra cứu phiếu mượn (có phân trang).
    /// <summary>
    /// Trang tra cứu phiếu mượn theo mã phiếu / mã thẻ / họ tên, trạng thái và khoảng ngày mượn.
    /// Tab Tra cứu Sách / Độc giả đã bỏ khỏi giao diện (trang Danh mục → Sách / Độc giả đã có ô tìm kiếm riêng),
    /// SearchService vẫn giữ SearchBooksAsync / SearchReadersAsync.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(SearchFilterVM filter, string? page = null)
    {
        filter.Type = "loan";
        ViewData["Title"] = "Tra cứu phiếu mượn";

        var vm = new SearchIndexVM
        {
            Filter = filter,
            // Kiểm tra xem người dùng có truyền tiêu chí tìm kiếm không
            HasSearched = !string.IsNullOrWhiteSpace(filter.Keyword)
                || !string.IsNullOrWhiteSpace(filter.LoanStatus)
                || filter.FromDate.HasValue
                || filter.ToDate.HasValue
        };

        var loans = await _search.SearchLoansAsync(
            filter.Keyword, filter.LoanStatus, filter.FromDate, filter.ToDate);
        vm.TotalLoans = loans.Count;
        vm.Loans = PagerVM.Paginate(loans, page, PageSize, out var pager, new()
        {
            ["keyword"] = filter.Keyword,
            ["loanStatus"] = filter.LoanStatus,
            ["fromDate"] = filter.FromDate?.ToString("yyyy-MM-dd"),
            ["toDate"] = filter.ToDate?.ToString("yyyy-MM-dd")
        }, "phiếu mượn", "bi-receipt");
        vm.Pager = pager;
        vm.FirstIndex = (pager.Page - 1) * PageSize;

        return View(vm);
    }
}

