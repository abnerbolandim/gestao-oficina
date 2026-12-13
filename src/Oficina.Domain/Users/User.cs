namespace Oficina.Domain.Users;

public class User : Entity
{
    private User() { }

    public User(string name, string email, string role)
    {
        Name = Guard.Required(name, "Nome", 120);
        Email = Guard.Required(email, "E-mail", 160).ToLowerInvariant();
        if (!Roles.All.Contains(role))
            throw new DomainException("Perfil inválido.");
        Role = role;
    }

    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    public void SetPasswordHash(string hash) => PasswordHash = hash;
}
