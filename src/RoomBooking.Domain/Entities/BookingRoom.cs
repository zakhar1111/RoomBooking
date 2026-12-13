namespace RoomBooking.Domain.Entities;

public sealed class BookingRoom
{
    private readonly Booking _booking;

    public Money PricePerNight { get; }
    public int RoomId { get; }
    public int BookingId => _booking.Id;

    internal BookingRoom(Booking booking, int roomId, Money pricePerNight)
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(pricePerNight);
        if (roomId <= 0)
            throw new ArgumentException("Room ID must be positive.", nameof(roomId));

        _booking = booking;
        RoomId = roomId;
        PricePerNight = pricePerNight;
    }
}
