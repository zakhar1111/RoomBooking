using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Types;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class RoomTypeTests
{
    private static RoomType Create() => RoomType.Create(RoomTypeEnum.Deluxe, new RoomArea(25.5m), new Money(100, "CAD"));

    [Fact]
    public void Valid_creation_and_changes_preserve_identity_and_classification()
    {
        var type = Create();
        Assert.Equal("Deluxe", type.Name);
        Assert.Empty(type.Beds);
        Assert.Empty(type.FeatureIds);
        type.Rename("  Family Suite  ");
        type.ChangeSize(new RoomArea(40));
        type.ChangeBasePrice(new Money(150, "USD"));
        Assert.Equal("Family Suite", type.Name);
        Assert.Equal(new RoomArea(40), type.Size);
        Assert.Equal(new Money(150, "USD"), type.BasePrice);
        Assert.Equal(RoomTypeEnum.Deluxe, type.Type);
        Assert.Equal(0, type.Id);
        Assert.Equal("Custom", RoomType.Create(RoomTypeEnum.Standard,
            new RoomArea(20), new Money(0, "CAD"), " Custom ").Name);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public void Undefined_classifications_are_rejected(int value) =>
        Assert.Throws<ArgumentException>(() => RoomType.Create((RoomTypeEnum)value, new RoomArea(20), new Money(100, "CAD")));

    [Fact]
    public void Invalid_inputs_are_rejected_without_mutation()
    {
        Assert.Throws<ArgumentNullException>(() => RoomType.Create(RoomTypeEnum.Standard, null!, new Money(0, "CAD")));
        Assert.Throws<ArgumentNullException>(() => RoomType.Create(RoomTypeEnum.Standard, new RoomArea(20), null!));
        Assert.Throws<ArgumentException>(() => RoomType.Create(RoomTypeEnum.Standard, new RoomArea(20), new Money(0, "CAD"), " "));
        var type = Create();
        Unchanged<ArgumentException>(type, () => type.Rename(" "));
        Unchanged<ArgumentException>(type, () => type.Rename(null!));
        Unchanged<ArgumentNullException>(type, () => type.ChangeSize(null!));
        Unchanged<ArgumentNullException>(type, () => type.ChangeBasePrice(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Bed_and_feature_validation_preserves_configuration(int invalid)
    {
        var type = Create();
        type.AddBed(1, 2);
        Unchanged<ArgumentException>(type, () => type.AddBed(invalid, 1));
        Unchanged<ArgumentException>(type, () => type.AddBed(2, invalid));
        Unchanged<ArgumentException>(type, () => type.ChangeBedQuantity(1, invalid));
        Unchanged<ArgumentException>(type, () => type.AddFeature(invalid));
    }

    [Fact]
    public void Configuration_is_owned_and_quantity_changes_replace_immutable_entries()
    {
        var type = Create();
        type.AddBed(1, 1);
        type.AddBed(2, 2);
        type.AddFeature(10);
        type.AddFeature(11);
        var original = type.Beds.First(bed => bed.BedTypeId == 2);
        type.ChangeBedQuantity(2, 3);
        Assert.Equal(2, original.Quantity);
        Assert.Contains(new RoomTypeBed(2, 3), type.Beds);
        Assert.Throws<NotSupportedException>(() => ((ICollection<RoomTypeBed>)type.Beds).Clear());
        Assert.Throws<NotSupportedException>(() => ((ICollection<int>)type.FeatureIds).Add(99));
        type.RemoveBed(1);
        type.RemoveFeature(10);
        Assert.Equal(new RoomTypeBed(2, 3), Assert.Single(type.Beds));
        Assert.Equal(11, Assert.Single(type.FeatureIds));
        var other = Create();
        Assert.Empty(other.Beds);
        Assert.Empty(other.FeatureIds);
    }

    [Fact]
    public void Duplicate_and_missing_configuration_operations_are_rejected_atomically()
    {
        var type = Create();
        type.AddBed(1, 2);
        type.AddFeature(10);
        Unchanged<InvalidOperationException>(type, () => type.AddBed(1, 3));
        Unchanged<InvalidOperationException>(type, () => type.AddFeature(10));
        Unchanged<InvalidOperationException>(type, () => type.ChangeBedQuantity(99, 1));
        Unchanged<InvalidOperationException>(type, () => type.RemoveBed(99));
        Unchanged<InvalidOperationException>(type, () => type.RemoveFeature(99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Measured_area_must_be_positive(decimal amount) =>
        Assert.Throws<ArgumentException>(() => new RoomArea(amount));

    [Fact]
    public void Configuration_values_support_equality_and_have_no_mutable_properties()
    {
        Assert.Equal(new RoomArea(25.5m), new RoomArea(25.5m));
        Assert.NotEqual(new RoomArea(25), new RoomArea(26));
        Assert.Equal(new RoomTypeBed(1, 2), new RoomTypeBed(1, 2));
        Assert.NotEqual(new RoomTypeBed(1, 2), new RoomTypeBed(2, 2));
        Assert.NotEqual(new RoomTypeBed(1, 2), new RoomTypeBed(1, 3));
        foreach (var type in new[] { typeof(RoomArea), typeof(RoomTypeBed) })
            Assert.All(type.GetProperties(), property => Assert.Null(property.SetMethod));
        Assert.Empty(typeof(RoomType).GetConstructors());
        Assert.All(typeof(RoomType).GetProperties(), property => Assert.False(property.SetMethod?.IsPublic == true));
    }

    [Fact]
    public void Catalog_updates_do_not_reprice_existing_booking_lines()
    {
        var type = Create();
        var booking = Booking.CreateDraftBooking(1,
            new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4)), new GuestCounts(1, 0));
        booking.AddRoom(10, type.BasePrice);
        booking.ConfirmBooking();
        type.ChangeBasePrice(new Money(200, "USD"));
        type.ChangeSize(new RoomArea(30));
        type.AddBed(1, 2);
        type.AddFeature(10);
        Assert.Equal(new Money(100, "CAD"), booking.BookingRooms.Single().PricePerNight);
        Assert.Equal(new Money(300, "CAD"), booking.TotalPrice);
    }

    private static void Unchanged<T>(RoomType type, Action action) where T : Exception
    {
        var before = JsonSerializer.Serialize(type);
        Assert.Throws<T>(action);
        Assert.Equal(before, JsonSerializer.Serialize(type));
    }
}
