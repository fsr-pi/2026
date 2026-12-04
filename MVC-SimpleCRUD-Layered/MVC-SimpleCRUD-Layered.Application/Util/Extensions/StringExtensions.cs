namespace MVC_SimpleCRUD_Layered.Application.Util.Extensions;

public static class StringExtensions
{
    public static string? NullIfWhiteSpace(this string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
