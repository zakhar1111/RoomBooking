using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Statuses;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class PaymentTests
{
    [Fact]
    public void Factory_preserves_money_booking_timestamp_and_status()
    {
        var amount = new Money(125, "usd");
        var paidAt = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var payment = Payment.Create(amount, paidAt, 42, PayStatusEnum.Paid);

        Assert.Equal(amount, payment.Amount);
        Assert.Equal("USD", payment.Amount.Currency);
        Assert.Equal(paidAt, payment.PayAt);
        Assert.Equal(42, payment.BookingId);
        Assert.Equal(PayStatusEnum.Paid, payment.Status);
        Assert.Equal(0, payment.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Factory_rejects_unassigned_or_negative_booking_references(int bookingId) =>
        Assert.Throws<ArgumentException>(() => Payment.Create(
            new Money(100, "CAD"), new DateTime(2027, 1, 1), bookingId, PayStatusEnum.Paid));

    [Fact]
    public void Factory_requires_money() =>
        Assert.Throws<ArgumentNullException>(() => Payment.Create(
            null!, new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid));

    [Fact]
    public void Payment_cannot_be_constructed_or_mutated_directly_by_callers()
    {
        Assert.Empty(typeof(Payment).GetConstructors());
        Assert.All(typeof(Payment).GetProperties(), property => Assert.False(property.SetMethod?.IsPublic));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public void Factory_rejects_undefined_statuses(int status)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Payment.Create(
            new Money(100, "CAD"), new DateTime(2027, 1, 1), 42, (PayStatusEnum)status));
        Assert.Equal("status", exception.ParamName);
    }

    [Theory]
    [InlineData(PayStatusEnum.Created)]
    [InlineData(PayStatusEnum.Authorized)]
    [InlineData(PayStatusEnum.Paid)]
    [InlineData(PayStatusEnum.Failed)]
    [InlineData(PayStatusEnum.Refunded)]
    [InlineData(PayStatusEnum.Canceled)]
    public void Factory_accepts_defined_statuses(PayStatusEnum status) =>
        Assert.Equal(status, Payment.Create(new Money(100, "CAD"), new DateTime(2027, 1, 1), 42, status).Status);
}
