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
        Printable(text, field);
        Polite(text, field);
        return text;
    }

    public static void Printable(string text, string field)
    {
        if (text.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')))
            throw new DomainException($"{field} tem caracteres inválidos.");
    }

    public static void Polite(string text, string field)
    {
        if (Profanity.Contains(text))
            throw new DomainException($"{field} tem uma palavra que não pode ser usada aqui.");
    }

    public static string Digits(string? value) =>
        new((value ?? string.Empty).Where(char.IsDigit).ToArray());

    public static decimal Money(decimal value, string field)
    {
        if (value < 0)
            throw new DomainException(field + " não pode ser negativo.");
        if (value > 1_000_000)
            throw new DomainException(field + " está acima do limite.");
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    public const int MaxQuantity = 10_000;

    public static int Quantity(int value)
    {
        if (value <= 0)
            throw new DomainException("Quantidade deve ser maior que zero.");
        if (value > MaxQuantity)
            throw new DomainException("Quantidade pode ser no máximo 10.000.");
        return value;
    }
}
