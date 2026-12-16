using System.Globalization;

namespace Oficina.Domain;

public static class BrazilianFormat
{
    public static string Money(decimal value) => "R$ " + Swap(value.ToString("#,##0.00", CultureInfo.InvariantCulture));

    public static string Number(int value) => Swap(value.ToString("#,##0", CultureInfo.InvariantCulture));

    private static string Swap(string text) =>
        string.Concat(text.Select(c => c switch { ',' => '.', '.' => ',', _ => c }));
}
