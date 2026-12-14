using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Statuses;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class SettlementTests
{
    private static Booking BookingWithTotal(decimal amount = 300)
    {
        var booking = Booking.CreateDraftBooking(1,
            new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 2)), new GuestCounts(1, 0));
        booking.AddRoom(10, new Money(amount, "CAD"));
        typeof(Booking).GetProperty(nameof(Booking.Id))!.SetValue(booking, 42);
        return booking;
    }

    // Simulate database identities, including distinct instances representing the same transaction.
    private static Payment Transaction(int id, decimal amount = 300, PayStatusEnum status = PayStatusEnum.Paid,
        int bookingId = 42, string currency = "CAD")
    {
        var payment = Payment.Create(new Money(amount, currency), new DateTime(2027, 1, 1), bookingId, status);
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(payment, id);
        return payment;
    }

    private static void AssertSettlement(Booking booking, Payment[] payments,
        decimal balance, BookingSettlementStatus status)
    {
        Assert.Equal(balance, booking.GetBalanceDue(payments));
        Assert.Equal(status, booking.GetSettlementStatus(payments));
    }

    [Fact]
    public void Multiple_distinct_successful_transactions_are_summed() =>
        AssertSettlement(BookingWithTotal(), [Transaction(1, 100), Transaction(2, 200)],
            0, BookingSettlementStatus.FullyPaid);

    [Fact]
    public void Separate_transactions_with_identical_amounts_and_dates_are_not_duplicates() =>
        AssertSettlement(BookingWithTotal(), [Transaction(1, 100), Transaction(2, 100)],
            100, BookingSettlementStatus.PartiallyPaid);

    [Fact]
    public void Empty_collection_leaves_positive_total_unpaid() =>
        AssertSettlement(BookingWithTotal(), [], 300, BookingSettlementStatus.Unpaid);

    [Theory]
    [InlineData(PayStatusEnum.Created)]
    [InlineData(PayStatusEnum.Authorized)]
    [InlineData(PayStatusEnum.Failed)]
    [InlineData(PayStatusEnum.Canceled)]
    [InlineData(PayStatusEnum.Refunded)]
    public void Non_paid_transactions_contribute_zero(PayStatusEnum status) =>
        AssertSettlement(BookingWithTotal(), [Transaction(1, status: status)],
            300, BookingSettlementStatus.Unpaid);

    [Fact]
    public void Latest_full_refund_updates_balance_and_status()
    {
        var booking = BookingWithTotal();
        AssertSettlement(booking, [Transaction(1)], 0, BookingSettlementStatus.FullyPaid);
        AssertSettlement(booking, [Transaction(1, status: PayStatusEnum.Refunded)],
            300, BookingSettlementStatus.Unpaid);
    }

    [Fact]
    public void Full_refund_retains_other_successful_transactions()
    {
        var booking = BookingWithTotal();
        AssertSettlement(booking, [Transaction(1, 100), Transaction(2, 200)],
            0, BookingSettlementStatus.FullyPaid);
        AssertSettlement(booking, [Transaction(1, 100), Transaction(2, 200, PayStatusEnum.Refunded)],
            200, BookingSettlementStatus.PartiallyPaid);
    }

    [Fact]
    public void Zero_cost_booking_is_fully_paid_without_transactions() =>
        AssertSettlement(BookingWithTotal(0), [], 0, BookingSettlementStatus.FullyPaid);

    [Fact]
    public void Null_collection_is_rejected_by_both_methods()
    {
        var booking = BookingWithTotal();
        Assert.Throws<ArgumentNullException>(() => booking.GetBalanceDue(null!));
        Assert.Throws<ArgumentNullException>(() => booking.GetSettlementStatus(null!));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Duplicate_transaction_is_rejected_even_for_distinct_object_instances(bool sameInstance)
    {
        var first = Transaction(1);
        AssertRejectedWithoutMutation([first, sameInstance ? first : Transaction(1)]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Paid_and_refunded_snapshots_of_one_transaction_are_rejected_in_either_order(bool paidFirst)
    {
        var paid = Transaction(1);
        var refunded = Transaction(1, status: PayStatusEnum.Refunded);
        AssertRejectedWithoutMutation(paidFirst ? [paid, refunded] : [refunded, paid]);
    }

    [Fact]
    public void Duplicate_non_paid_records_are_also_rejected() =>
        AssertRejectedWithoutMutation([Transaction(1, status: PayStatusEnum.Created),
            Transaction(1, status: PayStatusEnum.Canceled)]);

    [Theory]
    [InlineData(0, PayStatusEnum.Paid)]
    [InlineData(-1, PayStatusEnum.Paid)]
    [InlineData(0, PayStatusEnum.Refunded)]
    public void Matching_records_require_assigned_positive_payment_ids(int id, PayStatusEnum status) =>
        AssertRejectedWithoutMutation([Transaction(id, status: status)]);

    [Fact]
    public void Null_elements_are_rejected() => AssertRejectedWithoutMutation([null!]);

    [Fact]
    public void Unrelated_transactions_are_ignored_before_identity_and_currency_validation() =>
        AssertSettlement(BookingWithTotal(),
            [Transaction(0, bookingId: 43, currency: "USD"), Transaction(1, 100)],
            200, BookingSettlementStatus.PartiallyPaid);

    [Fact]
    public void Paid_currency_mismatch_is_rejected() =>
        AssertRejectedWithoutMutation([Transaction(1, currency: "USD")]);

    [Fact]
    public void Settlement_enumerates_each_input_once()
    {
        var booking = BookingWithTotal();
        var enumerations = 0;
        IEnumerable<Payment> Input()
        {
            if (++enumerations > 1) throw new InvalidOperationException("Input enumerated twice.");
            yield return Transaction(1);
        }
        Assert.Equal(BookingSettlementStatus.FullyPaid, booking.GetSettlementStatus(Input()));
        Assert.Equal(1, enumerations);
    }

    private static void AssertRejectedWithoutMutation(Payment[] payments)
    {
        var booking = BookingWithTotal();
        var before = JsonSerializer.Serialize(booking);
        Assert.Throws<ArgumentException>(() => booking.GetBalanceDue(payments));
        Assert.Throws<ArgumentException>(() => booking.GetSettlementStatus(payments));
        Assert.Equal(before, JsonSerializer.Serialize(booking));
    }
}
