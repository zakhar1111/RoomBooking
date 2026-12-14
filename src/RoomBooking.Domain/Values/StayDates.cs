namespace RoomBooking.Domain.Entities;

public sealed record StayDates
{
    public DateTime CheckIn { get; }
    public DateTime CheckOut { get; }
    public int Nights => (CheckOut.Date - CheckIn.Date).Days;

    public StayDates(DateTime checkIn, DateTime checkOut)
    {
        if (checkIn.Date >= checkOut.Date)
            throw new ArgumentException("Check-out must be on a later calendar date than check-in.");

        CheckIn = checkIn;
        CheckOut = checkOut;
    }
}
