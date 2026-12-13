namespace Oficina.Domain;

public static class Guard
{
    public static string Required(string? value, string field, int maxLength)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            throw new DomainException($"{field} é obrigatório.");
        if (text.Length > maxLength)
            throw new DomainException($"{field} pode ter no máximo {maxLength} caracteres.");
        return text;
    }

    public static string Digits(string? value) =>
        new((value ?? string.Empty).Where(char.IsDigit).ToArray());
}
