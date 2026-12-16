namespace Oficina.Domain.Audit;

public class AuditEntry : Entity
{
    public const int MaxDescription = 300;

    private AuditEntry() { }

    public AuditEntry(Guid subjectId, Guid userId, string userName, string description, DateTime at)
    {
        SubjectId = subjectId;
        UserId = userId;
        UserName = Guard.Required(userName, "Usuário", 120);
        var text = Guard.Required(description, "Descrição", int.MaxValue);
        Description = text.Length > MaxDescription ? text[..(MaxDescription - 1)] + "…" : text;
        At = at;
    }

    public Guid SubjectId { get; private set; }
    public Guid UserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime At { get; private set; }
}
