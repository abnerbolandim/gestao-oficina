namespace Oficina.Domain.Appointments;

public static class ShopHours
{
    public const int CarsPerSlot = 2;
    public static readonly TimeOnly Opens = new(8, 0);
    public static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static IReadOnlyList<TimeOnly> Slots(DayOfWeek day)
    {
        var closes = day switch
        {
            DayOfWeek.Sunday => Opens,
            DayOfWeek.Saturday => new TimeOnly(12, 0),
            _ => new TimeOnly(17, 0)
        };

        var slots = new List<TimeOnly>();
        for (var time = Opens; time < closes; time = time.Add(SlotLength))
            slots.Add(time);
        return slots;
    }

    public static void EnsureBookable(DateOnly date, TimeOnly time, DateTime utcNow)
    {
        if (date.DayOfWeek == DayOfWeek.Sunday)
            throw new DomainException("A oficina não abre aos domingos.");

        if (!Slots(date.DayOfWeek).Contains(time))
            throw new DomainException(date.DayOfWeek == DayOfWeek.Saturday
                ? "Aos sábados os horários vão das 8h às 11h30, de meia em meia hora."
                : "Os horários vão das 8h às 16h30, de meia em meia hora.");

        if (ToUtc(date, time) <= utcNow)
            throw new DomainException("Esse horário já passou.");
    }

    public static DateTime ToUtc(DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), Zone);

    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateOnly Today(DateTime utcNow) => DateOnly.FromDateTime(ToLocal(utcNow));
}
