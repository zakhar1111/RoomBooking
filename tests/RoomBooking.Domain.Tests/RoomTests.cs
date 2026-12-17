using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Statuses;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class RoomTests
{
    private static Room Create(HousekeepingStatus housekeeping = HousekeepingStatus.Dirty,
        RoomOperationalStatus operational = RoomOperationalStatus.InService) =>
        Room.Create(new RoomNumberDetails(101, 0), housekeeping, operational, 1, 2);

    [Theory]
    [InlineData(HousekeepingStatus.Dirty, RoomOperationalStatus.InService)]
    [InlineData(HousekeepingStatus.Clean, RoomOperationalStatus.InService)]
    [InlineData(HousekeepingStatus.Dirty, RoomOperationalStatus.OutOfService)]
    [InlineData(HousekeepingStatus.Clean, RoomOperationalStatus.OutOfService)]
    public void All_initial_combinations_allow_independent_transitions_and_configuration(
        HousekeepingStatus housekeeping, RoomOperationalStatus operational)
    {
        var room = Create(housekeeping, operational);
        Assert.Equal(housekeeping, room.HousekeepingStatus);
        Assert.Equal(operational, room.OperationalStatus);
        Assert.Equal(0, room.Id);
        Assert.Equal(2, room.HotelId);
        Assert.Equal(1, room.RoomTypeId);
        var details = new RoomNumberDetails(202, -1);
        room.UpdateRoomNumberDetails(details);
        room.ChangeRoomType(3);
        Assert.Equal(details, room.RoomNumberDetails);
        Assert.Equal(3, room.RoomTypeId);
        Assert.Equal(housekeeping, room.HousekeepingStatus);
        Assert.Equal(operational, room.OperationalStatus);

        if (housekeeping == HousekeepingStatus.Dirty) room.MarkAsCleaned();
        else room.MarkAsDirty();
        Assert.NotEqual(housekeeping, room.HousekeepingStatus);
        Assert.Equal(operational, room.OperationalStatus);
        var changedHousekeeping = room.HousekeepingStatus;
        if (operational == RoomOperationalStatus.InService) room.MarkAsOutOfService();
        else room.MarkAsInService();
        Assert.NotEqual(operational, room.OperationalStatus);
        Assert.Equal(changedHousekeeping, room.HousekeepingStatus);
        Assert.Equal(details, room.RoomNumberDetails);
        Assert.Equal(3, room.RoomTypeId);
        Assert.Equal(2, room.HotelId);
        Assert.Equal(0, room.Id);
    }

    [Fact]
    public void Repeated_status_operations_are_rejected_without_mutation()
    {
        var room = Create();
        UnchangedAfter<InvalidOperationException>(room, room.MarkAsDirty);
        UnchangedAfter<InvalidOperationException>(room, room.MarkAsInService);
        room.MarkAsCleaned();
        UnchangedAfter<InvalidOperationException>(room, room.MarkAsCleaned);
        room.MarkAsOutOfService();
        UnchangedAfter<InvalidOperationException>(room, room.MarkAsOutOfService);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_references_are_rejected_at_creation_and_update(int id)
    {
        var details = new RoomNumberDetails(101, 1);
        Assert.Throws<ArgumentException>(() => Room.Create(details, HousekeepingStatus.Dirty,
            RoomOperationalStatus.InService, id, 2));
        Assert.Throws<ArgumentException>(() => Room.Create(details, HousekeepingStatus.Dirty,
            RoomOperationalStatus.InService, 1, id));
        var room = Create();
        UnchangedAfter<ArgumentException>(room, () => room.ChangeRoomType(id));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public void Undefined_statuses_are_rejected(int status)
    {
        var details = new RoomNumberDetails(101, 1);
        Assert.Throws<ArgumentException>(() => Room.Create(details, (HousekeepingStatus)status,
            RoomOperationalStatus.InService, 1, 2));
        Assert.Throws<ArgumentException>(() => Room.Create(details, HousekeepingStatus.Dirty,
            (RoomOperationalStatus)status, 1, 2));
    }

    [Fact]
    public void Identification_is_required_and_rejected_updates_leave_state_unchanged()
    {
        Assert.Throws<ArgumentNullException>(() => Room.Create(null!, HousekeepingStatus.Dirty,
            RoomOperationalStatus.InService, 1, 2));
        var room = Create();
        UnchangedAfter<ArgumentNullException>(room, () => room.UpdateRoomNumberDetails(null!));
        var before = JsonSerializer.Serialize(room);
        room.UpdateRoomNumberDetails(room.RoomNumberDetails);
        room.ChangeRoomType(room.RoomTypeId);
        Assert.Equal(before, JsonSerializer.Serialize(room));
    }

    [Fact]
    public void Room_and_identification_do_not_expose_mutation_bypasses()
    {
        Assert.Empty(typeof(Room).GetConstructors());
        Assert.All(typeof(Room).GetProperties(), property => Assert.False(property.SetMethod?.IsPublic));
        Assert.All(typeof(RoomNumberDetails).GetProperties(), property => Assert.Null(property.SetMethod));
        Assert.True(typeof(RoomNumberDetails).IsSealed);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(0)]
    [InlineData(3)]
    public void Floor_supports_basements_ground_and_upper_levels(int floor)
    {
        var details = new RoomNumberDetails(101, floor);
        Assert.Equal(101, details.Number);
        Assert.Equal(floor, details.Floor);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Room_numbers_must_be_positive(int number) =>
        Assert.Throws<ArgumentException>(() => new RoomNumberDetails(number, 0));

    [Fact]
    public void Identification_equality_uses_number_and_floor()
    {
        var first = new RoomNumberDetails(101, 0);
        var second = new RoomNumberDetails(101, 0);
        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(new HashSet<RoomNumberDetails> { first }.Add(second));
        Assert.NotEqual(first, new RoomNumberDetails(102, 0));
        Assert.NotEqual(first, new RoomNumberDetails(101, 1));
    }

    private static void UnchangedAfter<T>(Room room, Action action) where T : Exception
    {
        var before = JsonSerializer.Serialize(room);
        Assert.Throws<T>(action);
        Assert.Equal(before, JsonSerializer.Serialize(room));
    }
}
