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

    #region Commands
    public void UpdateRoomNumberDetails(RoomNumberDetails newRoomNumberDetails)
    {
        ArgumentNullException.ThrowIfNull(newRoomNumberDetails, nameof(newRoomNumberDetails));
        RoomNumberDetails = newRoomNumberDetails;
    }
    public void ChangeRoomType(int newRoomTypeId)
    {
        if (newRoomTypeId <= 0)
        {
            throw new ArgumentException("Room type ID must be positive.", nameof(newRoomTypeId));
        }
        RoomTypeId = newRoomTypeId;
    }
    #endregion

    #region Invariants
    private static void ValidateHousekeepingStatus(HousekeepingStatus newStatus)
    {
        if(!Enum.IsDefined(typeof(HousekeepingStatus), newStatus))
        {
            throw new ArgumentException("Invalid housekeeping status.", nameof(newStatus));
        }
    }
    private static void ValidateOperationalStatus(RoomOperationalStatus newStatus)
    {
        if(!Enum.IsDefined(typeof(RoomOperationalStatus), newStatus))
        {
            throw new ArgumentException("Invalid operational status.", nameof(newStatus));
        }
    }
    private static void ValidateRoomTypeId(int newRoomTypeId)
    {
        if (newRoomTypeId <= 0)
        {
            throw new ArgumentException("Room type ID must be positive.", nameof(newRoomTypeId));
        }
    }
    private static void ValidateHotelId(int newHotelId)
    {
        if (newHotelId <= 0)
        {
            throw new ArgumentException("Hotel ID must be positive.", nameof(newHotelId));
        }
    }
    #endregion

    #region Factory Method
    private Room() { } // EF Core requires a parameterless constructor for entity types
    public static Room Create(
        RoomNumberDetails roomNumberDetails, 
        HousekeepingStatus housekeepingStatus, 
        RoomOperationalStatus operationalStatus, 
        int roomTypeId, 
        int hotelId)
    {
        ArgumentNullException.ThrowIfNull(roomNumberDetails, nameof(roomNumberDetails));
        ValidateHousekeepingStatus(housekeepingStatus);
        ValidateOperationalStatus(operationalStatus);
        ValidateRoomTypeId(roomTypeId);
        ValidateHotelId(hotelId);

        return new Room
        {
            RoomNumberDetails = roomNumberDetails,
            HousekeepingStatus = housekeepingStatus,
            OperationalStatus = operationalStatus,
            RoomTypeId = roomTypeId,
            HotelId = hotelId
        };
    }
    #endregion

    #region FSM
    public void MarkAsCleaned()
    {
        if (HousekeepingStatus != HousekeepingStatus.Dirty)
        {
            throw new InvalidOperationException("Room can only be marked as cleaned if it is currently dirty.");
        }
        HousekeepingStatus = HousekeepingStatus.Clean;
    }
    public void MarkAsDirty()
    {
        if (HousekeepingStatus != HousekeepingStatus.Clean)
        {
            throw new InvalidOperationException("Room can only be marked as dirty if it is currently clean.");
        }
        HousekeepingStatus = HousekeepingStatus.Dirty;
    }
    public void MarkAsInService()
    {
        if (OperationalStatus != RoomOperationalStatus.OutOfService)
        {
            throw new InvalidOperationException("Room can only be marked as in service if it is currently out of service.");
        }
        OperationalStatus = RoomOperationalStatus.InService;
    }
    public void MarkAsOutOfService()
    {
        if (OperationalStatus != RoomOperationalStatus.InService)
        {
            throw new InvalidOperationException("Room can only be marked as out of service if it is currently in service.");
        }
        OperationalStatus = RoomOperationalStatus.OutOfService;
    }
    #endregion
}
