namespace RoomBooking.Domain.Entities;

using RoomBooking.Domain.Statuses;

public class Booking
{
    public int Id { get; private set; }

    public Money TotalPrice { get; private set; }
    public StayDates StayDates { get; private set; }
    public GuestCounts GuestDetails { get; private set; }

    public int GuestId { get; private set; } //FK

    #region Booking lifecycle
    public BookingStatusEnum Status { get; private set; }

    private static bool IsValidTransition(BookingStatusEnum current, BookingStatusEnum next)
    {
        return current switch
        {
            BookingStatusEnum.Draft => next == BookingStatusEnum.Confirmed,
            BookingStatusEnum.Confirmed => next == BookingStatusEnum.CheckedIn,
            BookingStatusEnum.CheckedIn => next == BookingStatusEnum.CheckedOut,
            _ => false
        };
    }

    private void ChangeStatus(BookingStatusEnum newStatus)
    {
        if (!IsValidTransition(Status, newStatus))
            throw new InvalidOperationException($"Invalid status transition from {Status} to {newStatus}.");

        Status = newStatus;
    }

    public void ConfirmBooking()
    {
        EnsureDraft();
        if (BookingRooms.Count == 0)
            throw new InvalidOperationException("Cannot confirm a booking without any rooms.");

        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms, _bookingExtras);
        ChangeStatus(BookingStatusEnum.Confirmed);
        TotalPrice = totalPrice;
    }

    // Sandbox policy: prior status is the only operational guard; staff control timing externally.
    public void CheckIn() => ChangeStatus(BookingStatusEnum.CheckedIn);

    public void CheckOut() => ChangeStatus(BookingStatusEnum.CheckedOut);

    #endregion

    #region Navigation properties
    private readonly List<BookingRoom> _bookingRooms = new();
    public IReadOnlyCollection<BookingRoom> BookingRooms => _bookingRooms.AsReadOnly();

    private readonly List<BookingExtra> _bookingExtras = new();
    public IReadOnlyCollection<BookingExtra> BookingExtras => _bookingExtras.AsReadOnly();


    #endregion

    #region Factory methods
    private Booking(int guestId, StayDates stayDates, GuestCounts guestDetails, Money totalPrice)
    {
        GuestId = guestId;
        StayDates = stayDates;
        GuestDetails = guestDetails;
        TotalPrice = totalPrice;
        Status = BookingStatusEnum.Draft;
    }
    public static Booking CreateDraftBooking(
        int guestId,
        StayDates stayDates,
        GuestCounts guestDetails,
        string currency = "CAD")
    {
        if (guestId <= 0)
            throw new ArgumentException("Guest ID must be a positive integer.", nameof(guestId));

        ArgumentNullException.ThrowIfNull(stayDates);
        ArgumentNullException.ThrowIfNull(guestDetails);

        return new Booking(guestId, stayDates, guestDetails, new Money(0, currency));
    }
    #endregion

    #region Behaviour Commands
    // Supply exactly one latest-state record per transaction, with assigned booking/payment IDs.
    // The caller must load all relevant transactions; historical snapshots/ledger events are not supported.
    // Refunded means fully refunded; only Paid transactions contribute to the balance.
    // A negative balance represents an overpayment.
    public decimal GetBalanceDue(IEnumerable<Payment> payments)
    {
        ArgumentNullException.ThrowIfNull(payments);

        if (Id == default)
            throw new InvalidOperationException("A booking must have an assigned ID before calculating its payment balance.");

        var transactionIds = new HashSet<int>();
        decimal netPaid = 0;
        foreach (var payment in payments)
        {
            if (payment is null)
                throw new ArgumentException("Payment records cannot be null.", nameof(payments));
            if (payment.BookingId != Id)
                continue;
            if (payment.Id <= 0)
                throw new ArgumentException("Payment records must have assigned positive IDs.", nameof(payments));
            if (!transactionIds.Add(payment.Id))
                throw new ArgumentException($"Duplicate payment transaction ID {payment.Id}. Supply its latest state only.", nameof(payments));
            if (payment.Status != PayStatusEnum.Paid)
                continue;

            EnsureCurrency(payment.Amount);
            netPaid += payment.Amount.Amount;
        }

        return TotalPrice.Amount - netPaid;
    }

    public BookingSettlementStatus GetSettlementStatus(IEnumerable<Payment> payments)
    {
        var balanceDue = GetBalanceDue(payments);

        if (balanceDue <= 0)
            return BookingSettlementStatus.FullyPaid;

        return balanceDue >= TotalPrice.Amount
            ? BookingSettlementStatus.Unpaid
            : BookingSettlementStatus.PartiallyPaid;
    }

    public void ChangeStayPeriod(StayDates newStayDates)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(newStayDates);

        var totalPrice = CalculateTotalPrice(newStayDates, _bookingRooms, _bookingExtras);
        StayDates = newStayDates;
        TotalPrice = totalPrice;
    }
    public void ChangeGuestCounts(GuestCounts newGuestCounts)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(newGuestCounts);

        GuestDetails = newGuestCounts;
    }
    public void AddRoom(int roomId, Money pricePerNight)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(pricePerNight);
        EnsureCurrency(pricePerNight);
        var bookingRoom = new BookingRoom(this, roomId, pricePerNight);

        if (_bookingRooms.Any(br => br.RoomId == bookingRoom.RoomId))
            throw new InvalidOperationException($"Room with ID {bookingRoom.RoomId} is already added to the booking.");

        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms.Append(bookingRoom), _bookingExtras);
        _bookingRooms.Add(bookingRoom);
        TotalPrice = totalPrice;
    }

    public void RemoveRoom(int roomId)
    {
        EnsureDraft();
        var bookingRoom = _bookingRooms.FirstOrDefault(br => br.RoomId == roomId);
        if (bookingRoom == null)
            throw new InvalidOperationException($"Room with ID {roomId} is not part of the booking.");

        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms.Where(room => room != bookingRoom), _bookingExtras);
        _bookingRooms.Remove(bookingRoom);
        TotalPrice = totalPrice;
    }

    public void AddExtra(int extraId, Money unitPrice, int quantity)
    {
        EnsureExtrasCanChange();
        ArgumentNullException.ThrowIfNull(unitPrice);
        EnsureCurrency(unitPrice);
        var bookingExtra = new BookingExtra(this, extraId, unitPrice, quantity);

        if (_bookingExtras.Any(be => be.ExtraId == bookingExtra.ExtraId))
            throw new InvalidOperationException($"Extra with ID {bookingExtra.ExtraId} is already added to the booking.");

        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms, _bookingExtras.Append(bookingExtra));
        _bookingExtras.Add(bookingExtra);
        TotalPrice = totalPrice;
    }

    public void RemoveExtra(int extraId)
    {
        EnsureExtrasCanChange();
        var bookingExtra = _bookingExtras.FirstOrDefault(be => be.ExtraId == extraId);
        if (bookingExtra == null)
            throw new InvalidOperationException($"Extra with ID {extraId} is not part of the booking.");

        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms, _bookingExtras.Where(extra => extra != bookingExtra));
        _bookingExtras.Remove(bookingExtra);
        TotalPrice = totalPrice;
    }

    public void ChangeExtraQuantity(int extraId, int newQuantity)
    {
        EnsureExtrasCanChange();
        if (newQuantity <= 0)
            throw new ArgumentException("Quantity must be positive. Use RemoveExtra to remove an extra.", nameof(newQuantity));

        var bookingExtra = _bookingExtras.FirstOrDefault(be => be.ExtraId == extraId);
        if (bookingExtra == null)
            throw new InvalidOperationException($"Extra with ID {extraId} is not part of the booking.");

        var replacement = new BookingExtra(this, bookingExtra.ExtraId, bookingExtra.UnitPrice, newQuantity);
        var totalPrice = CalculateTotalPrice(StayDates, _bookingRooms,
            _bookingExtras.Select(extra => extra == bookingExtra ? replacement : extra));

        _bookingExtras[_bookingExtras.IndexOf(bookingExtra)] = replacement;
        TotalPrice = totalPrice;
    }

    private Money CalculateTotalPrice(
        StayDates dates, IEnumerable<BookingRoom> rooms, IEnumerable<BookingExtra> extras)
    {
        var amount = rooms.Sum(room => room.PricePerNight.Amount * dates.Nights)
            + extras.Sum(extra => extra.UnitPrice.Amount * extra.Quantity);
        return new Money(amount, TotalPrice.Currency);
    }

    #endregion

    #region Guards
    private void EnsureDraft()
    {
        if (Status != BookingStatusEnum.Draft)
            throw new InvalidOperationException("Stay dates, guest counts, and rooms can only change while the booking is a draft.");
    }

    private void EnsureExtrasCanChange()
    {
        if (Status is not (BookingStatusEnum.Draft or BookingStatusEnum.Confirmed or BookingStatusEnum.CheckedIn))
            throw new InvalidOperationException("Extras cannot change after checkout.");
    }

    private void EnsureCurrency(Money money)
    {
        if (money.Currency != TotalPrice.Currency)
            throw new ArgumentException($"Expected {TotalPrice.Currency}, received {money.Currency}.", nameof(money));
    }
    #endregion
}
