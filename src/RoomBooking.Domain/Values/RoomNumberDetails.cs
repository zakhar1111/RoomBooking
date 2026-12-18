namespace RoomBooking.Domain.Entities;

public sealed record RoomNumberDetails
{
    public int Number { get; }
    public int Floor { get;  }
    public RoomNumberDetails(int number, int floor)
    {
        if (number <= 0)
        {
            throw new ArgumentException("Room number must be positive.", nameof(number));
        }

        Number = number;
        Floor = floor;
    }
}
