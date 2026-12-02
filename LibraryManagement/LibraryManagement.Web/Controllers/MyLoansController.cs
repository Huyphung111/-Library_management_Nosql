using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using LibraryManagement.Web.ViewModels.Shared;

namespace LibraryManagement.Web.Controllers;

// UC14 Xem sách đang mượn và lịch sử, UC15 Yêu cầu gia hạn (Độc giả).
// ReaderId luôn lấy từ claim, không nhận từ URL hay form, để không xem / sửa được phiếu của người khác.
[Authorize(Roles = nameof(Role.Reader))]
public class MyLoansController : Controller
{
    private readonly LoanService _loans;

    public MyLoansController(LoanService loans) => _loans = loans;

    private string ReaderId => User.FindFirst("ReaderId")!.Value;

    // Số dòng mỗi trang ở "Sách đang mượn" và "Lịch sử mượn"
    private const int PageSize = 10;

    // Hiển thị sách đang mượn.
    // UC14 bước 1–2: tab "Đang mượn"
    [HttpGet]
    public async Task<IActionResult> Index(string? page = null)
    {
        ViewData["Title"] = "Sách đang mượn";
        var items = PagerVM.Paginate(await _loans.GetCurrentLoansAsync(ReaderId), page, PageSize, out var pager,
            itemName: "phiếu đang mượn", icon: "bi-journal");
        ViewBag.Pager = pager;
        return View(items);
    }

    // Hiển thị lịch sử gia hạn.
    // UC14 bước 3–4, 4a, 4b: tab "Lịch sử gia hạn"
    [HttpGet]
    public async Task<IActionResult> RenewalHistory()
    {
        ViewData["Title"] = "Sách đang mượn";
        return View(await _loans.GetRenewalHistoryAsync(ReaderId));
    }

    // Hiển thị lịch sử mượn.
    // UC14 bước 5–6: mục "Lịch sử mượn" ở menu (không nằm trong tab)
    [HttpGet]
    public async Task<IActionResult> History(string? page = null)
    {
        ViewData["Title"] = "Lịch sử mượn";
        var all = await _loans.GetHistoryAsync(ReaderId);
        ViewBag.TotalFine = all.Sum(h => h.Fine);   // tổng tiền phạt của mọi trang, không chỉ trang đang xem
        var items = PagerVM.Paginate(all, page, PageSize, out var pager,
            itemName: "lượt mượn", icon: "bi-clock-history");
        ViewBag.Pager = pager;
        return View(items);
    }

    // Mở form yêu cầu gia hạn.
    // UC15 bước 1–3: kiểm tra điều kiện, hiện hạn trả hiện tại và hạn dự kiến
    [HttpGet]
    public async Task<IActionResult> RequestRenewal(string id)
    {
        var result = await _loans.GetRenewalPreviewAsync(ReaderId, id);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = "Yêu cầu gia hạn";
        return View(result.Data);
    }

    // Gửi yêu cầu gia hạn.
    // UC15 bước 4–5. Bước 4a (Hủy) chỉ là link quay lại Index.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName(nameof(RequestRenewal))]
    public async Task<IActionResult> RequestRenewalPost(string id)
    {
        var result = await _loans.RequestRenewalAsync(ReaderId, id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
