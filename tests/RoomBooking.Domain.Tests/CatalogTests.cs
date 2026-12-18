using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Types;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class CatalogTests
{
    private static object Create(string kind, int id, string name) => kind switch
    {
        "BedType" => BedType.Create(id, name),
        "Feature" => Feature.Create(id, name),
        "Extra" => Extra.Create(id, name, new Money(10, "CAD")),
        _ => throw new ArgumentException("Unknown catalog.")
    };

    private static void Rename(object entry, string name)
    {
        switch (entry)
        {
            case BedType bed: bed.Rename(name); break;
            case Feature feature: feature.Rename(name); break;
            case Extra extra: extra.Rename(name); break;
            default: throw new ArgumentException("Unknown catalog.");
        }
    }

    [Theory]
    [InlineData("BedType")]
    [InlineData("Feature")]
    [InlineData("Extra")]
    public void Catalog_creation_and_rename_normalize_names_and_preserve_identity(string kind)
    {
        var entry = Create(kind, 42, "  Initial Name  ");
        var type = entry.GetType();
        Assert.Equal("Initial Name", type.GetProperty("Name")!.GetValue(entry));
        Rename(entry, "  New Name  ");
        Assert.Equal("New Name", type.GetProperty("Name")!.GetValue(entry));
        Assert.Equal(42, type.GetProperty("Id")!.GetValue(entry));
        var before = JsonSerializer.Serialize(entry);
        Rename(entry, "New Name");
        Assert.Equal(before, JsonSerializer.Serialize(entry));
        var other = Create(kind, 43, "New Name");
        Assert.Equal("New Name", type.GetProperty("Name")!.GetValue(other));
        Assert.Equal(43, type.GetProperty("Id")!.GetValue(other));
        Assert.Empty(type.GetConstructors());
        Assert.All(type.GetProperties(), property => Assert.False(property.SetMethod?.IsPublic == true));
    }

    [Theory]
    [InlineData("BedType")]
    [InlineData("Feature")]
    [InlineData("Extra")]
    public void Invalid_names_and_ids_are_rejected_without_mutation(string kind)
    {
        Assert.Throws<ArgumentException>(() => Create(kind, 0, "Name"));
        Assert.Throws<ArgumentException>(() => Create(kind, -1, "Name"));
        var entry = Create(kind, 42, "Original");
        var before = JsonSerializer.Serialize(entry);
        foreach (var name in new string?[] { null, "", " \t " })
        {
            Assert.Throws<ArgumentException>(() => Create(kind, 43, name!));
            Assert.Throws<ArgumentException>(() => Rename(entry, name!));
            Assert.Equal(before, JsonSerializer.Serialize(entry));
        }
    }

    [Fact]
    public void Extra_price_changes_preserve_identity_and_allow_zero_and_currency_changes()
    {
        Assert.Throws<ArgumentNullException>(() => Extra.Create(1, "Breakfast", null!));
        var extra = Extra.Create(1, "Breakfast", new Money(10, "CAD"));
        var before = JsonSerializer.Serialize(extra);
        Assert.Throws<ArgumentNullException>(() => extra.ChangePrice(null!));
        Assert.Equal(before, JsonSerializer.Serialize(extra));
        extra.ChangePrice(new Money(0, "USD"));
        Assert.Equal(new Money(0, "USD"), extra.Price);
        Assert.Equal(1, extra.Id);
        Assert.Equal("Breakfast", extra.Name);
    }

    [Fact]
    public void Purchased_extras_retain_price_quantity_and_total_after_catalog_changes()
    {
        var extra = Extra.Create(1, "Breakfast", new Money(10, "CAD"));
        var booking = Booking.CreateDraftBooking(1,
            new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4)), new GuestCounts(1, 0));
        booking.AddRoom(10, new Money(100, "CAD"));
        booking.AddExtra(extra.Id, extra.Price, 2);
        booking.ConfirmBooking();
        extra.Rename("Premium breakfast");
        extra.ChangePrice(new Money(50, "USD"));
        var line = Assert.Single(booking.BookingExtras);
        Assert.Equal(extra.Id, line.ExtraId);
        Assert.Equal(new Money(10, "CAD"), line.UnitPrice);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(new Money(320, "CAD"), booking.TotalPrice);
    }

    [Fact]
    public void Catalog_renames_preserve_room_type_references()
    {
        var bed = BedType.Create(1, "King");
        var feature = Feature.Create(2, "TV");
        var type = RoomType.Create(RoomTypeEnum.Deluxe, new RoomArea(25), new Money(100, "CAD"));
        type.AddBed(bed.Id, 1);
        type.AddFeature(feature.Id);
        bed.Rename("King bed");
        feature.Rename("Smart TV");
        Assert.Equal(new RoomTypeBed(1, 1), Assert.Single(type.Beds));
        Assert.Equal(2, Assert.Single(type.FeatureIds));
    }
}
