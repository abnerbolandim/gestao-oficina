namespace Oficina.Api.Contracts;

public record WeeklyRevenue(DateOnly WeekStart, decimal Revenue, int Orders);

public record DashboardResponse(
    decimal RevenueThisMonth,
    decimal RevenueLastMonth,
    int DoneThisMonth,
    decimal AverageTicket,
    int Open,
    int InProgress,
    IReadOnlyList<WeeklyRevenue> Weeks,
    IReadOnlyList<PartResponse> LowStock,
    IReadOnlyList<ServiceOrderSummary> Waiting);
