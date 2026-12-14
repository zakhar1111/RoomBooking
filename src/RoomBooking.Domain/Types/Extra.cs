namespace RoomBooking.Domain.Types;

public class Extra 
{
    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }

    private Extra() { } // For EF Core
    public static  Extra Create(int id, string name, decimal price)
    {
        if (id <= 0)
            throw new ArgumentException("Extra ID must be positive.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Extra name cannot be empty.", nameof(name));
        if (price < 0)
            throw new ArgumentException("Extra price cannot be negative.", nameof(price));
        return new Extra
        {
            Id = id,
            Name = name,
            Price = price
        };
    }
}