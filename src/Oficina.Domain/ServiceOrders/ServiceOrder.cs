using Oficina.Domain.Parts;

namespace Oficina.Domain.ServiceOrders;

public class ServiceOrder : Entity
{
    public const int MaxItems = 50;

    private readonly List<ServiceItem> _services = [];
    private readonly List<PartItem> _parts = [];

    private ServiceOrder() { }

    public ServiceOrder(Guid vehicleId, string complaint)
    {
        VehicleId = vehicleId;
        Complaint = Guard.Required(complaint, "Defeito relatado", 500);
        Status = ServiceOrderStatus.Open;
    }

    public int Number { get; private set; }
    public Guid VehicleId { get; private set; }
    public string Complaint { get; private set; } = string.Empty;
    public ServiceOrderStatus Status { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public uint Version { get; private set; }
    public IReadOnlyList<ServiceItem> Services => _services;
    public IReadOnlyList<PartItem> Parts => _parts;
    public decimal Total => _services.Sum(s => s.Price) + _parts.Sum(p => p.Subtotal);

    public ServiceItem AddService(string description, decimal price)
    {
        EnsureEditable();
        if (_services.Count >= MaxItems)
            throw new DomainException("Uma OS pode ter no máximo 50 serviços.");
        var item = new ServiceItem(Id, description, price);
        _services.Add(item);
        return item;
    }

    public void RemoveService(Guid itemId)
    {
        EnsureEditable();
        var item = _services.FirstOrDefault(s => s.Id == itemId)
            ?? throw new DomainException("Serviço não encontrado nesta ordem.");
        _services.Remove(item);
    }

    public PartItem AddPart(Part part, int quantity)
    {
        EnsureEditable();
        if (_parts.Count >= MaxItems)
            throw new DomainException("Uma OS pode ter no máximo 50 peças lançadas.");
        part.Take(quantity);
        var item = new PartItem(Id, part, quantity);
        _parts.Add(item);
        return item;
    }

    public void RemovePart(Guid itemId, Part part)
    {
        EnsureEditable();
        var item = _parts.FirstOrDefault(p => p.Id == itemId && p.PartId == part.Id)
            ?? throw new DomainException("Peça não encontrada nesta ordem.");
        part.Return(item.Quantity);
        _parts.Remove(item);
    }

    public void Start()
    {
        if (Status != ServiceOrderStatus.Open)
            throw new DomainException("Só uma ordem aberta pode ser iniciada.");
        Status = ServiceOrderStatus.InProgress;
        StartedAt = DateTime.UtcNow;
    }

    public void Complete()
    {
        if (Status != ServiceOrderStatus.InProgress)
            throw new DomainException("Só uma ordem em andamento pode ser concluída.");
        if (_services.Count == 0 && _parts.Count == 0)
            throw new DomainException("Adicione pelo menos um serviço ou peça antes de concluir.");
        Status = ServiceOrderStatus.Done;
        FinishedAt = DateTime.UtcNow;
    }

    public void Cancel(IReadOnlyCollection<Part> parts)
    {
        EnsureEditable();
        foreach (var item in _parts)
        {
            var part = parts.FirstOrDefault(p => p.Id == item.PartId)
                ?? throw new InvalidOperationException($"Part {item.PartId} was not loaded.");
            part.Return(item.Quantity);
        }
        Status = ServiceOrderStatus.Cancelled;
        FinishedAt = DateTime.UtcNow;
    }

    private void EnsureEditable()
    {
        if (Status is ServiceOrderStatus.Done or ServiceOrderStatus.Cancelled)
            throw new DomainException("Ordem concluída ou cancelada não pode ser alterada.");
    }
}
