using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Products;
using Nicotin.API.Models;

namespace Nicotin.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ProductsController> _logger;
    
    public ProductsController(
        ApplicationDbContext context,
        ILogger<ProductsController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetProducts(
        [FromQuery] string? category = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? availableOnly = true)
    {
        try
        {
            var query = _context.Products.AsQueryable();
            
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }
            
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => 
                    p.Name.Contains(search) || 
                    p.Description.Contains(search));
            }
            
            if (availableOnly == true)
            {
                query = query.Where(p => p.IsAvailable);
            }
            
            var products = await query
                .OrderBy(p => p.Category)
                .ThenBy(p => p.Name)
                .Select(p => new ProductDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Description = p.Description,
                    Category = p.Category,
                    Price = p.Price,
                    ImageUrl = p.ImageUrl,
                    IsAvailable = p.IsAvailable,
                    PreparationTimeMin = p.PreparationTimeMin
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<ProductDto>>(
                success: true,
                message: $"Найдено {products.Count} товаров",
                data: products
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка товаров");
            return StatusCode(500, new ApiResponse<List<ProductDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<List<string>>>> GetCategories()
    {
        try
        {
            var categories = await _context.Products
                .Where(p => p.IsAvailable)
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();
            
            return Ok(new ApiResponse<List<string>>(
                success: true,
                message: "OK",
                data: categories
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении категорий товаров");
            return StatusCode(500, new ApiResponse<List<string>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(int id)
    {
        try
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.ProductId == id);
            
            if (product == null)
            {
                return NotFound(new ApiResponse<ProductDto>(
                    success: false,
                    message: "Товар не найден"
                ));
            }
            
            var productDto = new ProductDto
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Description = product.Description,
                Category = product.Category,
                Price = product.Price,
                ImageUrl = product.ImageUrl,
                IsAvailable = product.IsAvailable,
                PreparationTimeMin = product.PreparationTimeMin
            };
            
            return Ok(new ApiResponse<ProductDto>(
                success: true,
                message: "OK",
                data: productDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении товара ID: {ProductId}", id);
            return StatusCode(500, new ApiResponse<ProductDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("popular")]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetPopularProducts()
    {
        try
        {
            // Получаем самые популярные товары (по количеству заказов)
            var popularProducts = await _context.OrderItems
                .Where(oi => oi.Order.CreatedAt >= DateTime.UtcNow.AddDays(-30))
                .GroupBy(oi => oi.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    OrderCount = g.Sum(oi => oi.Quantity)
                })
                .OrderByDescending(x => x.OrderCount)
                .Take(10)
                .Join(
                    _context.Products.Where(p => p.IsAvailable),
                    x => x.ProductId,
                    p => p.ProductId,
                    (x, p) => new ProductDto
                    {
                        ProductId = p.ProductId,
                        Name = p.Name,
                        Description = p.Description,
                        Category = p.Category,
                        Price = p.Price,
                        ImageUrl = p.ImageUrl,
                        IsAvailable = p.IsAvailable,
                        PreparationTimeMin = p.PreparationTimeMin
                    })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<ProductDto>>(
                success: true,
                message: "OK",
                data: popularProducts
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении популярных товаров");
            return StatusCode(500, new ApiResponse<List<ProductDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
}
