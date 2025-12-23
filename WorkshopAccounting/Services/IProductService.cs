using WorkshopAccounting.Models;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Services;

public interface IProductService
{
    Task<List<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<Product?> GetWithTransactionsAsync(int id);
    Task AddAsync(Product product);
    Task UpdateAsync(Product product);
    Task<List<ProductCategory>> GetCategoriesAsync();
    Task<ProductCategory?> GetCategoryByIdAsync(int id);
    Task AddCategoryAsync(ProductCategory category);
    Task UpdateCategoryAsync(ProductCategory category);
    Task<bool> DeleteCategoryAsync(int id);
    Task<List<Product>> GetByCategoryAsync(int categoryId);
}

