namespace RoomBooking.Domain.Entities;

public record RoomNumberDetails
{
    public int Number { get; }
    public int Floor { get;  }
    public RoomNumberDetails(int number, int floor)
    {
        if (number <= 0)
        {
            throw new ArgumentException("Room number must be positive.", nameof(number));
        }
        if (floor <= 0)
        {
            throw new ArgumentException("Floor number cannot be negative.", nameof(floor));
        }

        Number = number;
        Floor = floor;
    }
}