using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Web.Services;
using LibraryManagement.Web.ViewModels.Reservations;
using LibraryManagement.Web.ViewModels.Shared;

namespace LibraryManagement.Web.Controllers;

/// <summary>
/// UC10: Xử lý đặt trước phía Thủ thư.
/// </summary>
[Authorize(Roles = "Librarian")]
public class ReservationsController : Controller
{
    private readonly ReservationService _reservations;

    public ReservationsController(ReservationService reservations)
    {
        _reservations = reservations;
    }

    /// <summary>
    /// Danh sách yêu cầu đặt trước chia theo tab trạng thái.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string tab = "all", string? page = null)
    {
        ViewData["Title"] = "Xử lý đặt trước";
        var vm = await _reservations.GetLibrarianListAsync(tab);

        // Phân trang theo tab, chuyển trang vẫn giữ tab đang chọn
        vm.Items = PagerVM.Paginate(vm.Items, page, PageSize, out var pager,
            new() { ["tab"] = vm.CurrentTab }, "yêu cầu đặt trước", "bi-bookmark-x");
        vm.Pager = pager;
        vm.FirstIndex = (pager.Page - 1) * PageSize;
        return View(vm);
    }

    // Số yêu cầu mỗi trang (mỗi dòng cao 3 dòng chữ: tên, mã thẻ, liên hệ)
    private const int PageSize = 10;

    // Quay lại danh sách sau khi duyệt / từ chối / hủy.
    // Về đúng tab và trang đang xem; trang đó hết dòng (vừa xử lý dòng cuối cùng) thì lùi về trang cuối còn dữ liệu.
    private async Task<IActionResult> BackToList(string tab, int page)
    {
        var count = (await _reservations.GetLibrarianListAsync(tab)).Items.Count;
        var lastPage = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Clamp(page, 1, lastPage);
        return RedirectToAction(nameof(Index), new { tab, page = page > 1 ? page : (int?)null });
    }

    /// <summary>
    /// Thủ thư duyệt yêu cầu đặt trước (UC10 bước 5).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string id, string returnTab = "pending", int returnPage = 1)
    {
        var librarianId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.ApproveAsync(id, librarianId);

        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Message;

        return await BackToList(returnTab, returnPage);
    }

    /// <summary>
    /// Thủ thư từ chối yêu cầu đặt trước kèm lý do (UC10 bước 5a).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(ReservationActionVM model, string returnTab = "pending", int returnPage = 1)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập lý do từ chối yêu cầu đặt trước.";
            return await BackToList(returnTab, returnPage);
        }

        var librarianId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.RejectAsync(model.Id, librarianId, model.Reason);

        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Message;

        return await BackToList(returnTab, returnPage);
    }

    /// <summary>
    /// Thủ thư hủy yêu cầu đặt trước đã duyệt (UC10 bước 3b).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(ReservationActionVM model, string returnTab = "approved", int returnPage = 1)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập lý do hủy yêu cầu đặt trước.";
            return await BackToList(returnTab, returnPage);
        }

        var librarianId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.CancelByLibrarianAsync(model.Id, librarianId, model.Reason);

        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Message;

        return await BackToList(returnTab, returnPage);
    }
}

