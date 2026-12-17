using RoomBooking.Domain.Entities;

namespace RoomBooking.Domain.Types;

public class RoomType
{
    public int Id { get; private set; }
    public RoomTypeEnum Type { get; private set; }
    public RoomSizeEnum Size { get; private set; }
    public Money BasePrice { get; private set; }

    #region Factory Methods
    private RoomType() { } // EF Core requires a parameterless constructor for entity types 

    public static RoomType Create(
        RoomTypeEnum type, 
        RoomSizeEnum size, 
        Money basePrice)
    {
        ValidateRoomTypeEnum(type);
        ValidateRoomSizeEnum(size);
        ArgumentNullException.ThrowIfNull(basePrice, nameof(basePrice));

        return new RoomType
        {
            Type = type,
            Size = size,
            BasePrice = basePrice
        };
    }
    #endregion

    #region Invariants
    private static void ValidateRoomTypeEnum(RoomTypeEnum type)
    {
        if(!Enum.IsDefined(typeof(RoomTypeEnum), type))
        {
            throw new ArgumentException("Invalid room type.", nameof(type));
        }
    }
    private static void ValidateRoomSizeEnum(RoomSizeEnum size)
    {
        if(!Enum.IsDefined(typeof(RoomSizeEnum), size))
        {
            throw new ArgumentException("Invalid room size.", nameof(size));
        }
    }
    #endregion
}

public enum RoomTypeEnum
{
    Standard,
    Deluxe,
    Suite
}
public enum RoomSizeEnum
{
    Small,
    Medium,
    Large
}