namespace RoomBooking.Domain.Entities;

public class Guest
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public Email Email { get; private set; }
    public Phone Phone { get; private set; }

    private Guest(string name, Email email, Phone phone)
    {
        Name = name;
        Email = email;
        Phone = phone;
    }

    public static Guest Create(string name, Email email, Phone phone)
    {
        var validatedName = ValidateName(name);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(phone);
        return new Guest(validatedName, email, phone);
    }

    public void Rename(string name) => Name = ValidateName(name);

    public void ChangeEmail(Email email)
    {
        ArgumentNullException.ThrowIfNull(email);
        Email = email;
    }

    public void ChangePhone(Phone phone)
    {
        ArgumentNullException.ThrowIfNull(phone);
        Phone = phone;
    }

    public void UpdateContactDetails(Email email, Phone phone)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(phone);
        Email = email;
        Phone = phone;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Guest name cannot be blank.", nameof(name));
        return name.Trim();
    }
}
