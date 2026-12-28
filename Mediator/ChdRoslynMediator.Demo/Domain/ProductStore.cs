namespace ChdRoslynMediator.Demo.Domain;

// In-memory store so the demo runs without a database.
public class ProductStore
{
    private readonly Dictionary<int, ProductDto> _products = new()
    {
        [1] = new ProductDto(1, "Keyboard", 49.90m, 25),
        [2] = new ProductDto(2, "Mouse", 19.50m, 40),
        [3] = new ProductDto(3, "Monitor", 189.00m, 8),
    };

    private readonly Dictionary<int, int> _orders = new();
    private int _lastOrderId = 1000;

    public ProductDto? Find(int id) => _products.GetValueOrDefault(id);

    public int CreateOrder(int productId, int quantity)
    {
        var id = ++_lastOrderId;
        _orders[id] = productId;
        DecreaseStock(productId, quantity);
        return id;
    }

    public bool CancelOrder(int orderId) => _orders.Remove(orderId);

    public void DecreaseStock(int productId, int quantity)
    {
        if (_products.TryGetValue(productId, out var product))
            _products[productId] = product with { Stock = product.Stock - quantity };
    }
}
