using System.Net.Mail;

namespace RoomBooking.Domain.Entities;

public sealed record Email
{
    public string Value { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email cannot be blank.", nameof(value));
        var trimmed = value.Trim();
        if (trimmed.Any(char.IsWhiteSpace)
            || !MailAddress.TryCreate(trimmed, out var parsed)
            || !string.Equals(parsed.Address, trimmed, StringComparison.Ordinal))
            throw new ArgumentException("A single email address without a display name is required.", nameof(value));

        var separator = trimmed.LastIndexOf('@');
        Value = trimmed[..separator] + "@" + trimmed[(separator + 1)..].ToLowerInvariant();
    }
}
