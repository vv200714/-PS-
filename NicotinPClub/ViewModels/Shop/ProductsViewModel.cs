using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Shop;

public partial class ProductsViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Product> _products = new();
    private List<string> _categories = new();
    private List<Product> _filteredProducts = new();
    private List<Product> _cartItems = new();
    
    private string _selectedCategory = "Все";
    private string _searchText = string.Empty;
    private Product? _selectedProduct;
    
    public List<Product> Products
    {
        get => _products;
        set
        {
            SetProperty(ref _products, value);
            ApplyFilters();
        }
    }
    
    public List<string> Categories
    {
        get => _categories;
        set => SetProperty(ref _categories, value);
    }
    
    public List<Product> FilteredProducts
    {
        get => _filteredProducts;
        set => SetProperty(ref _filteredProducts, value);
    }
    
    public List<Product> CartItems
    {
        get => _cartItems;
        set => SetProperty(ref _cartItems, value);
    }
    
    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            SetProperty(ref _selectedCategory, value);
            ApplyFilters();
        }
    }
    
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            ApplyFilters();
        }
    }
    
    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            SetProperty(ref _selectedProduct, value);
            if (value != null)
                ViewProductDetailsAsync(value);
        }
    }
    
    public decimal CartTotal => CartItems.Sum(item => item.Subtotal);
    public int CartItemsCount => CartItems.Sum(item => item.Quantity);
    public string CartTotalFormatted => $"{CartTotal:N0} ₽";
    public string CartSummary => CartItemsCount > 0 ? $"{CartItemsCount} товаров · {CartTotalFormatted}" : "Корзина пуста";
    
    public ProductsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<ProductsViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Меню";
        
        // Загружаем корзину из локального хранилища
        LoadCartFromStorage();
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadCategoriesAsync();
        await LoadDataAsync();
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            Products = await _apiService.GetProductsAsync();
        });
    }
    
    private async Task LoadCategoriesAsync()
    {
        Categories = await _apiService.GetProductCategoriesAsync();
        Categories.Insert(0, "Все");
        Categories.Add("Популярное");
    }
    
    private void ApplyFilters()
    {
        if (Products == null) return;
        
        var filtered = Products.AsEnumerable();
        
        // Фильтр по категории
        if (SelectedCategory != "Все" && SelectedCategory != "Популярное")
        {
            filtered = filtered.Where(p => p.Category == SelectedCategory);
        }
        else if (SelectedCategory == "Популярное")
        {
            // В реальном приложении здесь будет запрос популярных товаров
            filtered = filtered.Where(p => p.Price > 0).Take(10);
        }
        
        // Поиск по названию
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }
        
        FilteredProducts = filtered.ToList();
    }
    
    private void LoadCartFromStorage()
    {
        // В реальном приложении здесь будет загрузка из локального хранилища
        CartItems = new List<Product>();
    }
    
    private void SaveCartToStorage()
    {
        // В реальном приложении здесь будет сохранение в локальное хранилище
    }
    
    [RelayCommand]
    private async Task RefreshProductsAsync()
    {
        await LoadDataAsync();
        await DialogService.ShowSuccessAsync("Меню обновлено");
    }
    
    [RelayCommand]
    private async Task ViewProductDetailsAsync(Product product)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Product", product }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Shop.ProductDetailsPage), parameters);
    }
    
    [RelayCommand]
    private void AddToCart(Product product)
    {
        var existingItem = CartItems.FirstOrDefault(item => item.ProductId == product.ProductId);
        
        if (existingItem != null)
        {
            existingItem.Quantity++;
        }
        else
        {
            var cartItem = new Product
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Description = product.Description,
                Category = product.Category,
                Price = product.Price,
                ImageUrl = product.ImageUrl,
                IsAvailable = product.IsAvailable,
                PreparationTimeMin = product.PreparationTimeMin,
                Quantity = 1
            };
            
            CartItems.Add(cartItem);
        }
        
        SaveCartToStorage();
        OnPropertyChanged(nameof(CartTotal));
        OnPropertyChanged(nameof(CartItemsCount));
        OnPropertyChanged(nameof(CartSummary));
        
        DialogService.ShowSuccessAsync($"{product.Name} добавлен в корзину");
    }
    
    [RelayCommand]
    private void RemoveFromCart(Product product)
    {
        var existingItem = CartItems.FirstOrDefault(item => item.ProductId == product.ProductId);
        
        if (existingItem != null)
        {
            if (existingItem.Quantity > 1)
            {
                existingItem.Quantity--;
            }
            else
            {
                CartItems.Remove(existingItem);
            }
            
            SaveCartToStorage();
            OnPropertyChanged(nameof(CartTotal));
            OnPropertyChanged(nameof(CartItemsCount));
            OnPropertyChanged(nameof(CartSummary));
        }
    }
    
    [RelayCommand]
    private void ClearCart()
    {
        CartItems.Clear();
        SaveCartToStorage();
        OnPropertyChanged(nameof(CartTotal));
        OnPropertyChanged(nameof(CartItemsCount));
        OnPropertyChanged(nameof(CartSummary));
        
        DialogService.ShowSuccessAsync("Корзина очищена");
    }
    
    [RelayCommand]
    private async Task GoToCartAsync()
    {
        if (CartItemsCount == 0)
        {
            await DialogService.ShowErrorAsync("Корзина пуста");
            return;
        }
        
        var parameters = new Dictionary<string, object>
        {
            { "CartItems", CartItems }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Shop.CartPage), parameters);
    }
    
    [RelayCommand]
    private void ClearFilters()
    {
        SelectedCategory = "Все";
        SearchText = string.Empty;
    }
    
    [RelayCommand]
    private async Task QuickAddToCartAsync(Product product)
    {
        AddToCart(product);
    }
}