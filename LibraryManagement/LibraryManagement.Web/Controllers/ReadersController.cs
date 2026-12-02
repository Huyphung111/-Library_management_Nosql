using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Options;
using LibraryManagement.Web.Services;
using LibraryManagement.Web.ViewModels.Readers;
using LibraryManagement.Web.ViewModels.Shared;

namespace LibraryManagement.Web.Controllers;

// UC06: Quản lý độc giả (Thủ thư).
[Authorize(Roles = nameof(Role.Librarian))]
public class ReadersController : Controller
{
    private readonly ReaderService _readers;
    private readonly LibraryRules _rules;

    public ReadersController(ReaderService readers, IOptions<LibraryRules> rules)
    {
        _readers = readers;
        _rules = rules.Value;
    }

    // Số độc giả mỗi trang
    private const int PageSize = 5;

    // Hiển thị danh sách độc giả (có phân trang).
    // UC06 bước 2: Hiển thị danh sách độc giả theo từ khóa và trạng thái thẻ.
    [HttpGet]
    public async Task<IActionResult> Index(string? keyword, string? status, string? page = null)
    {
        ViewData["Title"] = "Quản lý độc giả";
        var all = await _readers.GetListAsync(keyword, status);
        var vm = new ReaderIndexVM
        {
            Keyword = keyword,
            Status = status,
            TotalCount = all.Count,
            Items = PagerVM.Paginate(all, page, PageSize, out var pager,
                new() { ["keyword"] = keyword, ["status"] = status }, "độc giả", "bi-people")
        };
        vm.Pager = pager;
        return View(vm);
    }

    // Hiển thị chi tiết độc giả.
    // UC06, UC11: Hiển thị hồ sơ, phiếu mượn và các thao tác quản lý thẻ của độc giả.
    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var vm = await _readers.GetDetailsAsync(id);
        if (vm == null)
        {
            TempData["Error"] = "Không tìm thấy độc giả.";
            return RedirectToAction(nameof(Index));
        }

        // Bước 8: chỉ hiện thông tin tài khoản vừa cấp ngay sau khi thêm
        vm.JustIssued = TempData["IssuedReaderId"] as string == id;
        vm.DefaultPassword = _rules.DefaultPassword;
        ViewData["Title"] = $"Độc giả {vm.Reader.CardNumber}";
        return View(vm);
    }

    // Mở form thêm độc giả.
    // UC06 bước 3–4: Mở form trống để thêm độc giả.
    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm độc giả";
        return View(new ReaderFormVM());
    }

    // Xử lý thêm độc giả.
    // UC06 bước 5–8: Kiểm tra form, gọi Service tạo hồ sơ và mở trang chi tiết tài khoản vừa cấp.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReaderFormVM model)
    {
        ViewData["Title"] = "Thêm độc giả";
        if (!ModelState.IsValid)
            return View(model);   // bước 6a

        var result = await _readers.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message!);   // bước 6a: CCCD trùng
            return View(model);
        }

        TempData["Success"] = result.Message;
        TempData["IssuedReaderId"] = result.Data!.Id;
        return RedirectToAction(nameof(Details), new { id = result.Data.Id });
    }

    // Mở form sửa hồ sơ độc giả.
    // UC06 bước 3a: Tải hồ sơ hiện tại vào form sửa.
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var reader = await _readers.GetByIdAsync(id);
        if (reader == null)
        {
            TempData["Error"] = "Không tìm thấy độc giả.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = "Sửa thông tin độc giả";
        return View(new ReaderFormVM
        {
            Id = reader.Id,
            CardNumber = reader.CardNumber,
            FullName = reader.FullName,
            DateOfBirth = reader.DateOfBirth.HasValue ? DateHelper.ToVnDate(reader.DateOfBirth.Value) : null,
            IdNumber = reader.IdNumber,
            Phone = reader.Phone ?? string.Empty,
            Email = reader.Email,
            Address = reader.Address
        });
    }

    // Lưu thông tin độc giả đã sửa.
    // UC06 bước 3a: Kiểm tra form, lưu thông tin đã sửa và quay về trang chi tiết.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, ReaderFormVM model)
    {
        ViewData["Title"] = "Sửa thông tin độc giả";
        model.Id = id;
        if (!ModelState.IsValid)
            return View(model);

        var result = await _readers.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message!);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Xử lý khóa thẻ độc giả.
    // UC06 bước 3b: Gửi yêu cầu khóa thẻ kèm lý do sang Service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(string id, string? lockReason) =>
        Done(await _readers.LockAsync(id, lockReason), id);

    // Xử lý mở khóa thẻ độc giả.
    // UC06 bước 3c: Gửi yêu cầu mở khóa thẻ sang Service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id) => Done(await _readers.UnlockAsync(id), id);

    // Xử lý gia hạn thẻ độc giả.
    // UC06 bước 3d: Gửi yêu cầu gia hạn thẻ sang Service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExtendCard(string id) => Done(await _readers.ExtendCardAsync(id), id);

    // Xử lý đặt lại mật khẩu độc giả.
    // UC06 bước 3e: Gửi yêu cầu đặt lại mật khẩu về mặc định sang Service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id) => Done(await _readers.ResetPasswordAsync(id), id);

    // Báo kết quả và về trang chi tiết độc giả.
    // Lưu thông báo kết quả để hiển thị khi quay về trang chi tiết độc giả.
    private IActionResult Done(ServiceResult result, string id)
    {
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
