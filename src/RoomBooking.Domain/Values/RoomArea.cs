namespace RoomBooking.Domain.Entities;

public sealed record RoomArea
{
    public decimal SquareMeters { get; }

    public RoomArea(decimal squareMeters)
    {
        if (squareMeters <= 0)
            throw new ArgumentException("Room area must be positive.", nameof(squareMeters));
        SquareMeters = squareMeters;
    }
}
