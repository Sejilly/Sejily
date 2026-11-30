namespace Sejily.API.Services.Notifications;

/// <summary>
/// Hides part of a patient's name when it is shown to a doctor: the first name stays, every other
/// name is cut to its first letter followed by "***" (the length is never revealed).
/// Example: "Ahmed Mohamed Ali" becomes "Ahmed M*** A***".
/// Same format as the access-request list.
/// </summary>
public class NameMasker : INameMasker
{
    public string Mask(string fullName)
    {
        var parts = (fullName ?? string.Empty).Split(
            ' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length switch
        {
            0 => "***",
            1 => $"{parts[0]} ***",
            _ => string.Join(' ', parts.Select((part, index) => index == 0 ? part : $"{part[0]}***"))
        };
    }
}
