namespace ChdRoslynMediator.Demo.Domain;

public record ProductDto(int Id, string Name, decimal Price, int Stock);

public record OrderResult(int OrderId, int ProductId, int Quantity, decimal Total);

public class OrderValidationException : Exception
{
    public OrderValidationException(string message) : base(message)
    {
    }
}
