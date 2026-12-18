using RoomBooking.Domain.Entities;

namespace RoomBooking.Domain.Types;

public class RoomType
{
    public int Id { get; private set; }
    public RoomTypeEnum Type { get; private set; }
    public string Name { get; private set; }
    public RoomArea Size { get; private set; }
    public Money BasePrice { get; private set; }
    private readonly List<RoomTypeBed> _beds = new();
    private readonly List<int> _featureIds = new();
    public IReadOnlyCollection<RoomTypeBed> Beds => _beds.AsReadOnly();
    public IReadOnlyCollection<int> FeatureIds => _featureIds.AsReadOnly();

    #region Factory Methods
    private RoomType(RoomTypeEnum type, RoomArea size, Money basePrice, string name)
    {
        Type = type;
        Name = name;
        Size = size;
        BasePrice = basePrice;
    }

    public static RoomType Create(
        RoomTypeEnum type, 
        RoomArea size,
        Money basePrice,
        string? name = null)
    {
        ValidateRoomTypeEnum(type);
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(basePrice, nameof(basePrice));

        return new RoomType(type, size, basePrice, ValidateName(name ?? type.ToString()));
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
    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Room type name cannot be blank.", nameof(name));
        return name.Trim();
    }
    #endregion

    public void Rename(string name) => Name = ValidateName(name);

    public void ChangeSize(RoomArea size)
    {
        ArgumentNullException.ThrowIfNull(size);
        Size = size;
    }

    public void ChangeBasePrice(Money basePrice)
    {
        ArgumentNullException.ThrowIfNull(basePrice);
        BasePrice = basePrice;
    }

    public void AddBed(int bedTypeId, int quantity)
    {
        var bed = new RoomTypeBed(bedTypeId, quantity);
        if (_beds.Any(existing => existing.BedTypeId == bedTypeId))
            throw new InvalidOperationException("Bed type already configured; change its quantity instead.");
        _beds.Add(bed);
    }

    public void ChangeBedQuantity(int bedTypeId, int quantity)
    {
        var replacement = new RoomTypeBed(bedTypeId, quantity);
        var index = _beds.FindIndex(bed => bed.BedTypeId == bedTypeId);
        if (index < 0)
            throw new InvalidOperationException("Bed type is not configured.");
        _beds[index] = replacement;
    }

    public void RemoveBed(int bedTypeId)
    {
        var index = _beds.FindIndex(bed => bed.BedTypeId == bedTypeId);
        if (index < 0)
            throw new InvalidOperationException("Bed type is not configured.");
        _beds.RemoveAt(index);
    }

    public void AddFeature(int featureId)
    {
        if (featureId <= 0)
            throw new ArgumentException("Feature ID must be positive.", nameof(featureId));
        if (_featureIds.Contains(featureId))
            throw new InvalidOperationException("Feature is already configured.");
        _featureIds.Add(featureId);
    }

    public void RemoveFeature(int featureId)
    {
        if (!_featureIds.Remove(featureId))
            throw new InvalidOperationException("Feature is not configured.");
    }
}

public enum RoomTypeEnum
{
    Standard,
    Deluxe,
    Suite
}
