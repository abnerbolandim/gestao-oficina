using System.Text.RegularExpressions;

namespace Oficina.Domain.Vehicles;

public static partial class Plate
{
    public static string Normalize(string? value)
    {
        var plate = new string((value ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (!Format().IsMatch(plate))
            throw new DomainException("Placa inválida. Use o padrão ABC1234 ou ABC1D23.");
        return plate;
    }

    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$")]
    private static partial Regex Format();
}
