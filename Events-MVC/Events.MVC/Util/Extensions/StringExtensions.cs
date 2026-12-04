namespace Events.MVC.Util.Extensions;

public static class StringExtensions
{
    public static string? TrimToNull(this string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
