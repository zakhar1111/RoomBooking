namespace RoomBooking.Domain.Entities;

using RoomBooking.Domain.Statuses;

public class Booking
{
    public int Id { get; private set; }

    public decimal TotalPrice { get; private set; }

    public StayDates StayDates {get; private set; }
    public GuestDetails GuestDetails {get; private set; }

    public int GuestId { get; private set; } //FK

    #region Booking lifecycle
    public BookingStatusEnum Status { get; private set; } 

    private static bool IsValidTransition(BookingStatusEnum current, BookingStatusEnum next)
    {
        return current switch
        {
            BookingStatusEnum.Draft => next == BookingStatusEnum.Confirmed,
            BookingStatusEnum.Confirmed => next == BookingStatusEnum.CheckIn,
            BookingStatusEnum.CheckIn => next == BookingStatusEnum.CheckOut,
            _ => false
        };
    }
    #endregion

    #region Navigation properties
    private readonly List<BookingRoom> _bookingRooms = new();
    public IReadOnlyCollection<BookingRoom> BookingRooms => _bookingRooms.AsReadOnly();

    private readonly List<BookingExtra> _bookingExtras = new();
    public IReadOnlyCollection<BookingExtra> BookingExtras => _bookingExtras.AsReadOnly();


    #endregion

    #region Factory methods
    private Booking() { } // EF Core requires a parameterless constructor for entity materialization.   
    public static Booking CreateDraftBooking(
        int guestId, 
        StayDates stayDates,
        GuestDetails guestDetails)  
    {
        ArgumentNullException.ThrowIfNull(stayDates);
        ArgumentNullException.ThrowIfNull(guestDetails);

        return new Booking
        {
            GuestId = guestId,
            StayDates = stayDates,
            GuestDetails = guestDetails,
            Status = BookingStatusEnum.Draft
        };
    }
    #endregion

    #region Behaviour Commands
    // Requires an assigned booking ID and the complete payment history for this booking.
    // Refunded means fully refunded; only Paid transactions contribute to the balance.
    // A negative balance represents an overpayment.
    public decimal GetBalanceDue(IEnumerable<Payment> payments)
    {
        ArgumentNullException.ThrowIfNull(payments);

        if (Id == default)
            throw new InvalidOperationException("A booking must have an assigned ID before calculating its payment balance.");

        var netPaid = payments
            .Where(payment => payment.BookingId == Id && payment.Status == PayStatusEnum.Paid)
            .Sum(payment => payment.Amount);

        return TotalPrice - netPaid;
    }

    public BookingSettlementStatus GetSettlementStatus(IEnumerable<Payment> payments)
    {
        var balanceDue = GetBalanceDue(payments);

        if (balanceDue <= 0)
            return BookingSettlementStatus.FullyPaid;

        return balanceDue >= TotalPrice
            ? BookingSettlementStatus.Unpaid
            : BookingSettlementStatus.PartiallyPaid;
    }
    #endregion

}
public record GuestDetails
{
    public int Adults { get; init; }
    public int Children { get; init; }  

    public GuestDetails(int adults, int children)
    {
        if (adults < 1)
            throw new ArgumentException("At least one adult is required for a booking.");

        Adults = adults;
        Children = children;
    }
}
public record StayDates
{
    public DateTime CheckIn { get; init; }
    public DateTime CheckOut { get; init; }

    public StayDates(DateTime checkIn, DateTime checkOut)
    {
        if (checkIn >= checkOut)
            throw new ArgumentException("Check-in date must be before check-out date.");

        CheckIn = checkIn;
        CheckOut = checkOut;
    }
}