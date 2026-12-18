namespace RoomBooking.Domain.Entities;

public class Hotel
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Address { get; private set; }

    private Hotel(string name, string address)
    {
        Name = name;
        Address = address;
    }

    public static Hotel Create(string name, string address)
    {
        return new Hotel(ValidateText(name, nameof(name)), ValidateText(address, nameof(address)));
    }

    public void Rename(string name) => Name = ValidateText(name, nameof(name));

    public void ChangeAddress(string address) => Address = ValidateText(address, nameof(address));

    private static string ValidateText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Hotel details cannot be null or blank.", parameterName);

        return value.Trim();
    }
}
