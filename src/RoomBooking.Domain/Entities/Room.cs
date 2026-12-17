namespace RoomBooking.Domain.Entities;

using RoomBooking.Domain.Statuses;

public class Room 
{
    public int Id { get; private  set; }
    public RoomNumberDetails RoomNumberDetails { get; private  set; }
    //public int Number { get; set; }
    //public int Floor { get; set; }

    public HousekeepingStatus HousekeepingStatus { get; private  set; }
    public RoomOperationalStatus OperationalStatus { get; private  set; }
    public int RoomTypeId { get; private  set; }   //FK
    public int HotelId { get; private  set; }      //FK

    private Room() { } // EF Core requires a parameterless constructor for entity types
    public static Room Create(
        RoomNumberDetails roomNumberDetails, 
        HousekeepingStatus housekeepingStatus, 
        RoomOperationalStatus operationalStatus, 
        int roomTypeId, 
        int hotelId)
    {
        ArgumentNullException.ThrowIfNull(roomNumberDetails, nameof(roomNumberDetails));
        ArgumentNullException.ThrowIfNull(housekeepingStatus, nameof(housekeepingStatus));
        ArgumentNullException.ThrowIfNull(operationalStatus, nameof(operationalStatus));

        if (roomTypeId <= 0)
        {
            throw new ArgumentException("Room type ID must be positive.", nameof(roomTypeId));
        }
        if (hotelId <= 0)
        {
            throw new ArgumentException("Hotel ID must be positive.", nameof(hotelId));
        }

        return new Room
        {
            RoomNumberDetails = roomNumberDetails,
            HousekeepingStatus = housekeepingStatus,
            OperationalStatus = operationalStatus,
            RoomTypeId = roomTypeId,
            HotelId = hotelId
        };
    }
}

public record RoomNumberDetails
{
    public int Number { get; }
    public int Floor { get;  }
    public RoomNumberDetails(int number, int floor)
    {
        if (number <= 0)
        {
            throw new ArgumentException("Room number must be positive.", nameof(number));
        }
        if (floor < 0)
        {
            throw new ArgumentException("Floor number cannot be negative.", nameof(floor));
        }

        Number = number;
        Floor = floor;
    }
}