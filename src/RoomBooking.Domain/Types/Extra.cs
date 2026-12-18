namespace RoomBooking.Domain.Types;

using RoomBooking.Domain.Entities;

public class Extra
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public Money Price { get; private set; }

    private Extra(int id, string name, Money price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public static Extra Create(int id, string name, Money price)
    {
        if (id <= 0)
            throw new ArgumentException("Extra ID must be positive.", nameof(id));
        ArgumentNullException.ThrowIfNull(price);
        return new Extra(id, ValidateName(name), price);
    }

    public void Rename(string name) => Name = ValidateName(name);

    public void ChangePrice(Money price)
    {
        ArgumentNullException.ThrowIfNull(price);
        Price = price;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Extra name cannot be blank.", nameof(name));
        return name.Trim();
    }
}
