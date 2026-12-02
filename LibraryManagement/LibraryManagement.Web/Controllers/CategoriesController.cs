using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using LibraryManagement.Web.ViewModels.Categories;
using LibraryManagement.Web.ViewModels.Shared;

namespace LibraryManagement.Web.Controllers;

/// <summary>
/// UC05: Quản lý thể loại sách (Member B).
/// </summary>
[Authorize(Roles = nameof(Role.Librarian))]
public class CategoriesController : Controller
{
    private readonly CategoryService _categoryService;

    public CategoriesController(CategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    // Số thể loại mỗi trang
    private const int PageSize = 5;

    // Hiển thị danh sách thể loại (có phân trang).
    // GET: /Categories?page=2
    [HttpGet]
    public async Task<IActionResult> Index(string? page = null)
    {
        var list = await _categoryService.GetAllWithBookCountAsync();
        var items = PagerVM.Paginate(list, page, PageSize, out var pager, itemName: "thể loại", icon: "bi-tags");
        ViewBag.Pager = pager;
        return View(items);
    }

    // Mở form thêm thể loại.
    // GET: /Categories/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CategoryFormVM());
    }

    // Xử lý thêm thể loại.
    // POST: /Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormVM model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _categoryService.CreateAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message!);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // Mở form sửa thể loại.
    // GET: /Categories/Edit/{id}
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var cat = await _categoryService.GetByIdAsync(id);
        if (cat == null)
        {
            TempData["Error"] = "Không tìm thấy thể loại.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new CategoryFormVM
        {
            Id = cat.Id,
            Name = cat.Name,
            Description = cat.Description
        };
        return View(vm);
    }

    // Lưu thông tin thể loại đã sửa.
    // POST: /Categories/Edit/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, CategoryFormVM model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _categoryService.UpdateAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message!);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // Xử lý xóa thể loại.
    // POST: /Categories/Delete/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index));
    }
}

