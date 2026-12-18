using System.Text.Json;
using RoomBooking.Domain.Entities;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class GuestTests
{
    private static Email Address() => new("Guest@EXAMPLE.COM");
    private static Phone Number() => new("+1 (306) 555-0123");
    private static Guest Create() => Guest.Create("  Guest Name  ", Address(), Number());

    [Fact]
    public void Creation_and_supported_updates_preserve_identity()
    {
        var guest = Create();
        Assert.Equal("Guest Name", guest.Name);
        Assert.Equal("Guest@example.com", guest.Email.Value);
        Assert.Equal("+13065550123", guest.Phone.Value);
        guest.Rename("  New Name  ");
        guest.ChangeEmail(new Email("other@example.com"));
        guest.ChangePhone(new Phone("+442079460123"));
        Assert.Equal("New Name", guest.Name);
        Assert.Equal(new Email("other@example.com"), guest.Email);
        Assert.Equal(new Phone("+442079460123"), guest.Phone);
        guest.UpdateContactDetails(Address(), Number());
        Assert.Equal(Address(), guest.Email);
        Assert.Equal(Number(), guest.Phone);
        Assert.Equal(0, guest.Id);
        var before = JsonSerializer.Serialize(guest);
        guest.Rename(guest.Name);
        guest.UpdateContactDetails(guest.Email, guest.Phone);
        Assert.Equal(before, JsonSerializer.Serialize(guest));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Invalid_names_are_rejected_without_mutation(string? name)
    {
        Assert.Throws<ArgumentException>(() => Guest.Create(name!, Address(), Number()));
        var guest = Create();
        var before = JsonSerializer.Serialize(guest);
        Assert.Throws<ArgumentException>(() => guest.Rename(name!));
        Assert.Equal(before, JsonSerializer.Serialize(guest));
    }

    [Fact]
    public void Missing_contacts_are_rejected_and_combined_updates_are_atomic()
    {
        Assert.Throws<ArgumentNullException>(() => Guest.Create("Guest", null!, Number()));
        Assert.Throws<ArgumentNullException>(() => Guest.Create("Guest", Address(), null!));
        var guest = Create();
        var before = JsonSerializer.Serialize(guest);
        Assert.Throws<ArgumentNullException>(() => guest.ChangeEmail(null!));
        Assert.Throws<ArgumentNullException>(() => guest.ChangePhone(null!));
        Assert.Throws<ArgumentNullException>(() => guest.UpdateContactDetails(new Email("new@example.com"), null!));
        Assert.Throws<ArgumentNullException>(() => guest.UpdateContactDetails(null!, new Phone("+442079460123")));
        Assert.Equal(before, JsonSerializer.Serialize(guest));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("local")]
    [InlineData("guest@")]
    [InlineData("Name <guest@example.com>")]
    [InlineData("one@example.com,two@example.com")]
    [InlineData("guest name@example.com")]
    public void Invalid_or_non_bare_emails_are_rejected(string? value) =>
        Assert.Throws<ArgumentException>(() => new Email(value!));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("3065550123")]
    [InlineData("+012345678")]
    [InlineData("+1234567")]
    [InlineData("+1234567890123456")]
    [InlineData("+13065550123 ext 2")]
    [InlineData("++13065550123")]
    [InlineData("+١٣٠٦٥٥٥٠١٢٣")]
    public void Invalid_phones_are_rejected(string? value) =>
        Assert.Throws<ArgumentException>(() => new Phone(value!));

    [Theory]
    [InlineData("+12345678")]
    [InlineData("+123456789012345")]
    public void Phone_accepts_documented_length_boundaries(string value) =>
        Assert.Equal(value, new Phone(value).Value);

    [Fact]
    public void Contact_values_normalize_and_support_value_equality()
    {
        var email = new Email(" Guest@EXAMPLE.COM ");
        Assert.Equal(email, Address());
        Assert.Equal(email.GetHashCode(), Address().GetHashCode());
        Assert.NotEqual(email, new Email("guest@example.com"));
        Assert.Equal(Number(), new Phone(" +1.306.555.0123 "));
        Assert.Equal(Number().GetHashCode(), new Phone("+13065550123").GetHashCode());
        Assert.NotEqual(Number(), new Phone("+13065550124"));
    }

    [Fact]
    public void Profile_changes_do_not_mutate_bookings_or_take_contact_snapshots()
    {
        var guest = Create();
        // Simulate database identity assignment.
        typeof(Guest).GetProperty(nameof(Guest.Id))!.SetValue(guest, 42);
        var booking = Booking.CreateDraftBooking(guest.Id,
            new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4)), new GuestCounts(1, 0));
        var before = JsonSerializer.Serialize(booking);
        guest.Rename("New Guest Name");
        guest.UpdateContactDetails(new Email("new@example.com"), new Phone("+442079460123"));
        Assert.Equal(42, guest.Id);
        Assert.Equal(guest.Id, booking.GuestId);
        Assert.Equal(before, JsonSerializer.Serialize(booking));
    }

    [Fact]
    public void Public_API_protects_profile_and_immutable_contacts()
    {
        Assert.Empty(typeof(Guest).GetConstructors());
        Assert.All(typeof(Guest).GetProperties(), property => Assert.False(property.SetMethod?.IsPublic == true));
        foreach (var type in new[] { typeof(Email), typeof(Phone) })
        {
            Assert.True(type.IsSealed);
            Assert.All(type.GetProperties(), property => Assert.Null(property.SetMethod));
        }
    }
}
