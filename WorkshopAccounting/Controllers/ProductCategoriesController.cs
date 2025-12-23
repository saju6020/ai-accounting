using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkshopAccounting.Models;
using WorkshopAccounting.Services;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = $"{Constants.Roles.Admin},{Constants.Roles.CompanyManager}")]
public class ProductCategoriesController(IProductService productService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var categories = await productService.GetCategoriesAsync();
        return View(categories);
    }

    public IActionResult Create()
    {
        return View(new ProductCategory());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductCategory category)
    {
        if (!ModelState.IsValid)
        {
            return View(category);
        }

        await productService.AddCategoryAsync(category);
        TempData["SuccessMessage"] = $"Product category '{category.Name}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await productService.GetCategoryByIdAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductCategory category)
    {
        if (id != category.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        await productService.UpdateCategoryAsync(category);
        TempData["SuccessMessage"] = $"Product category '{category.Name}' updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await productService.GetCategoryByIdAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        var deleted = await productService.DeleteCategoryAsync(id);
        if (deleted)
        {
            TempData["SuccessMessage"] = $"Product category '{category.Name}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = $"Cannot delete category '{category.Name}' because it has products assigned to it.";
        }

        return RedirectToAction(nameof(Index));
    }
}

