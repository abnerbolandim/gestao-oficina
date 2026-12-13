namespace Oficina.Domain.Users;

public static class Roles
{
    public const string Atendente = "atendente";
    public const string Mecanico = "mecanico";

    public static readonly IReadOnlyList<string> All = [Atendente, Mecanico];
}
