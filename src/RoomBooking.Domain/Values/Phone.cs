namespace RoomBooking.Domain.Entities;

public sealed record Phone
{
    public string Value { get; }

    public Phone(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Phone cannot be blank.", nameof(value));

        var normalized = string.Concat(value.Trim().Where(character => character is not (' ' or '-' or '(' or ')' or '.')));
        if (normalized.Length is < 9 or > 16 || normalized[0] != '+'
            || normalized[1] is < '1' or > '9'
            || normalized.Skip(1).Any(character => character is < '0' or > '9'))
            throw new ArgumentException("Phone must have an explicit + country code and 8 to 15 digits.", nameof(value));

        Value = normalized;
    }
}
