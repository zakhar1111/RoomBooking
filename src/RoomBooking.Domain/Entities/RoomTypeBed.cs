namespace RoomBooking.Domain.Entities;

public sealed record RoomTypeBed
{
    public int BedTypeId { get; }
    public int Quantity { get; }

    public RoomTypeBed(int bedTypeId, int quantity)
    {
        if (bedTypeId <= 0)
            throw new ArgumentException("Bed type ID must be positive.", nameof(bedTypeId));
        if (quantity <= 0)
            throw new ArgumentException("Bed quantity must be positive; remove the entry instead of setting zero.", nameof(quantity));
        BedTypeId = bedTypeId;
        Quantity = quantity;
    }
}
