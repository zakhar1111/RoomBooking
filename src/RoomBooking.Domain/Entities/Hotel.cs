namespace RoomBooking.Domain.Entities;

public class Hotel
{ 
    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Address { get; private set; }

    public IReadOnlyCollection<Room> Rooms => _rooms.AsReadOnly();
    private readonly List<Room> _rooms = new List<Room>();

    private Hotel() { } // EF Core requires a parameterless constructor for entity types    

    public static Hotel Create(string name, string address)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Hotel name cannot be null or empty.", nameof(name));
        }
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Hotel address cannot be null or empty.", nameof(address));
        }

        return new Hotel
        {
            Name = name,
            Address = address
        };
    }

    public void AddRoom(Room room)
    {
        ArgumentNullException.ThrowIfNull(room, nameof(room));
        _rooms.Add(room);
    }
}