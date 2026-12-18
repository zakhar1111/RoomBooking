using System.Text.Json;
using RoomBooking.Domain.Entities;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class HotelTests
{
    [Fact]
    public void Create_and_updates_normalize_details_and_preserve_identity()
    {
        var hotel = Hotel.Create("  Grand Hotel  ", "  10 Main Street  ");
        Assert.Equal("Grand Hotel", hotel.Name);
        Assert.Equal("10 Main Street", hotel.Address);
        hotel.Rename("  New Hotel  ");
        hotel.ChangeAddress("  20 Other Street  ");
        Assert.Equal("New Hotel", hotel.Name);
        Assert.Equal("20 Other Street", hotel.Address);
        Assert.Equal(0, hotel.Id);
        hotel.Rename(hotel.Name);
        hotel.ChangeAddress(hotel.Address);
        Assert.Equal("New Hotel", hotel.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Blank_details_are_rejected_at_creation_and_update_without_mutation(string? value)
    {
        Assert.Throws<ArgumentException>(() => Hotel.Create(value!, "Address"));
        Assert.Throws<ArgumentException>(() => Hotel.Create("Hotel", value!));
        var hotel = Hotel.Create("Hotel", "Address");
        var before = JsonSerializer.Serialize(hotel);
        Assert.Throws<ArgumentException>(() => hotel.Rename(value!));
        Assert.Equal(before, JsonSerializer.Serialize(hotel));
        Assert.Throws<ArgumentException>(() => hotel.ChangeAddress(value!));
        Assert.Equal(before, JsonSerializer.Serialize(hotel));
    }

    [Fact]
    public void Hotel_cannot_be_constructed_or_changed_through_public_setters()
    {
        Assert.Empty(typeof(Hotel).GetConstructors());
        Assert.All(typeof(Hotel).GetProperties(), property => Assert.False(property.SetMethod?.IsPublic));
    }
}
