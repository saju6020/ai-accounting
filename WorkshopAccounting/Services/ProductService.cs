using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Models;
using WorkshopAccounting.Repositories;

namespace WorkshopAccounting.Services;

public class ProductService(
    IGenericRepository<Product> productRepository,
    IGenericRepository<ProductCategory> categoryRepository) : IProductService
{
    public Task<List<Product>> GetAllAsync() =>
        productRepository
            .Query(p => p.Category)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public Task<Product?> GetByIdAsync(int id) =>
        productRepository.GetByIdAsync(id, p => p.Category!);

    public Task<Product?> GetWithTransactionsAsync(int id) =>
        productRepository.GetByIdAsync(id, p => p.Category!, p => p.Transactions);

    public async Task AddAsync(Product product)
    {
        productRepository.Add(product);
        await productRepository.SaveChangesAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        productRepository.Update(product);
        await productRepository.SaveChangesAsync();
    }

    public Task<List<ProductCategory>> GetCategoriesAsync() =>
        categoryRepository.Query().OrderBy(c => c.Name).ToListAsync();

    public Task<List<Product>> GetByCategoryAsync(int categoryId) =>
        productRepository
            .Query(p => p.Category)
            .Where(p => p.ProductCategoryId == categoryId)
            .OrderBy(p => p.Name)
            .ToListAsync();
}

