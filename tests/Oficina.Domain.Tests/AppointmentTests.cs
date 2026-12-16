using Oficina.Domain;
using Oficina.Domain.Appointments;
using Oficina.Domain.ServiceOrders;

namespace Oficina.Domain.Tests;

public class AppointmentTests
{
    private static readonly DateTime MondayMorning = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Tuesday = new(2026, 12, 15);

    [Fact]
    public void Stores_the_time_in_utc()
    {
        var appointment = new Appointment(Guid.NewGuid(), Tuesday, new TimeOnly(10, 0), "Revisão", MondayMorning);

        Assert.Equal(new DateTime(2026, 12, 15, 13, 0, 0, DateTimeKind.Utc), appointment.StartsAt);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    [Theory]
    [InlineData(1, 18)]
    [InlineData(6, 8)]
    [InlineData(0, 0)]
    public void Weekdays_run_until_half_past_four_and_saturday_until_half_past_eleven(int day, int expected)
    {
        var slots = ShopHours.Slots((DayOfWeek)day);

        Assert.Equal(expected, slots.Count);
        if (expected > 0)
            Assert.Equal(new TimeOnly(8, 0), slots[0]);
    }

    [Theory]
    [InlineData("2026-12-20", "10:00", "domingos")]
    [InlineData("2026-12-15", "07:30", "8h às 16h30")]
    [InlineData("2026-12-15", "17:00", "8h às 16h30")]
    [InlineData("2026-12-15", "10:15", "meia em meia hora")]
    [InlineData("2026-12-19", "12:00", "sábados")]
    [InlineData("2026-12-14", "08:30", "já passou")]
    [InlineData("2027-03-15", "10:00", "90 dias")]
    [InlineData("9999-12-31", "10:00", "90 dias")]
    public void Refuses_times_the_shop_cannot_take(string date, string time, string reason)
    {
        var error = Assert.Throws<DomainException>(() =>
            new Appointment(Guid.NewGuid(), DateOnly.Parse(date), TimeOnly.Parse(time), "Revisão", MondayMorning));

        Assert.Contains(reason, error.Message);
    }

    [Fact]
    public void Books_up_to_ninety_days_ahead()
    {
        var appointment = new Appointment(Guid.NewGuid(), new DateOnly(2027, 3, 13), new TimeOnly(8, 0), "Revisão", MondayMorning);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    [Fact]
    public void Turns_into_a_service_order_for_the_same_car_and_reason()
    {
        var vehicleId = Guid.NewGuid();
        var appointment = new Appointment(vehicleId, Tuesday, new TimeOnly(9, 30), "Barulho na suspensão", MondayMorning);

        var order = appointment.OpenOrder();

        Assert.Equal(vehicleId, order.VehicleId);
        Assert.Equal("Barulho na suspensão", order.Complaint);
        Assert.Equal(ServiceOrderStatus.Open, order.Status);
        Assert.Equal(order.Id, appointment.ServiceOrderId);
        Assert.Equal(AppointmentStatus.Arrived, appointment.Status);
    }

    [Fact]
    public void Cannot_open_two_orders_or_cancel_after_the_car_arrived()
    {
        var appointment = new Appointment(Guid.NewGuid(), Tuesday, new TimeOnly(9, 30), "Revisão", MondayMorning);
        appointment.OpenOrder();

        Assert.Throws<DomainException>(() => appointment.OpenOrder());
        Assert.Throws<DomainException>(() => appointment.Cancel());
    }

    [Fact]
    public void A_cancelled_appointment_cannot_become_an_order()
    {
        var appointment = new Appointment(Guid.NewGuid(), Tuesday, new TimeOnly(9, 30), "Revisão", MondayMorning);
        appointment.Cancel();

        var error = Assert.Throws<DomainException>(() => appointment.OpenOrder());
        Assert.Contains("cancelado", error.Message);
    }
}
