namespace RoomBooking.Domain.Entities;

using RoomBooking.Domain.Statuses;

public class Payment
{ 
    public int Id { get; private set; }

    public Money Amount {get; private set; } = null!;
    public DateTime PayAt { get; private set; }


    public int BookingId { get; private set; } //FK
    public PayStatusEnum Status { get; private set; }

    private Payment() { } // For EF Core
    public static Payment Create(Money amount, DateTime payAt, int bookingId, PayStatusEnum status)
    {
        if (amount == null)
            throw new ArgumentNullException(nameof(amount), "Amount cannot be null.");
        if (bookingId <= 0)
            throw new ArgumentException("Booking ID must be positive.", nameof(bookingId));
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Undefined payment status.");
        return new Payment
        {
            Amount = amount,
            PayAt = payAt,
            BookingId = bookingId,
            Status = status
        };
    }
}
