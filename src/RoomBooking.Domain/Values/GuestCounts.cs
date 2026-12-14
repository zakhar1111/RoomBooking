namespace RoomBooking.Domain.Entities;

public sealed record GuestCounts
{
    public int Adults { get; }
    public int Children { get; } 

    public GuestCounts(int adults, int children)
    {
        if (adults < 1)
            throw new ArgumentException("At least one adult is required for a booking.");

        if(children < 0)
            throw new ArgumentException("Number of children cannot be negative.");

        Adults = adults;
        Children = children;
    }
}
