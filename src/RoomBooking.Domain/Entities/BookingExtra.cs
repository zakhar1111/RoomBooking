namespace RoomBooking.Domain.Entities;

public sealed class BookingExtra
{
    private readonly Booking _booking;

    public int Quantity { get; }
    public Money UnitPrice { get; }
    public int BookingId => _booking.Id;
    public int ExtraId { get; }

    internal BookingExtra(Booking booking, int extraId, Money unitPrice, int quantity)
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(unitPrice);
        if (extraId <= 0)
            throw new ArgumentException("Extra ID must be positive.", nameof(extraId));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));

        _booking = booking;
        ExtraId = extraId;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
