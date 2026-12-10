namespace Elephanta.Application.Common;

public static class StringHelper
{
    public static string GetDigitsOnly(string? value)
    {
        return new string((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
    }
}