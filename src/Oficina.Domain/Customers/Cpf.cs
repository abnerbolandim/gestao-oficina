namespace Oficina.Domain.Customers;

public static class Cpf
{
    public static string Normalize(string? value)
    {
        var digits = Guard.Digits(value);
        if (!IsValid(digits))
            throw new DomainException("CPF inválido.");
        return digits;
    }

    public static bool IsValid(string digits)
    {
        if (digits.Length != 11 || digits.Distinct().Count() == 1)
            return false;

        return CheckDigit(digits, 9) == digits[9] - '0'
            && CheckDigit(digits, 10) == digits[10] - '0';
    }

    private static int CheckDigit(string digits, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
            sum += (digits[i] - '0') * (length + 1 - i);

        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }
}
