using RoomBooking.Domain.Entities;

namespace RoomBooking.Domain.Types;

public class RoomType
{
    public int Id { get; private set; }
    public RoomTypeEnum Type { get; private set; }
    public int BedRoomNumber { get; private set; }
    public Money BasePrice { get; private set; }

    private RoomType() { } // EF Core requires a parameterless constructor for entity types 

    public static RoomType Create(RoomTypeEnum type, int bedRoomNumber, Money basePrice)
    {
        if(!Enum.IsDefined(typeof(RoomTypeEnum), type))
        {
            throw new ArgumentException("Invalid room type.", nameof(type));
        }
        if (bedRoomNumber <= 0)
        {
            throw new ArgumentException("Bedroom number must be positive.", nameof(bedRoomNumber));
        }
        ArgumentNullException.ThrowIfNull(basePrice, nameof(basePrice));

        return new RoomType
        {
            Type = type,
            BedRoomNumber = bedRoomNumber,
            BasePrice = basePrice
        };
    }
}

public enum RoomTypeEnum
{
    Standard,
    Deluxe,
    Suite
}