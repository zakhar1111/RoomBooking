namespace RoomBooking.Domain.Types;

public class BedType
{
    public int Id { get; private set; }
    public string Name { get; private set; }

    private BedType(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public static BedType Create(int id, string name)
    {
        if (id <= 0)
            throw new ArgumentException("Catalog ID must be positive.", nameof(id));
        return new BedType(id, ValidateName(name));
    }

    public void Rename(string name) => Name = ValidateName(name);

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Catalog name cannot be blank.", nameof(name));
        return name.Trim();
    }
}
