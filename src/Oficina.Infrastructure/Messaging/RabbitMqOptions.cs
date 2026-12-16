using System.ComponentModel.DataAnnotations;
using RabbitMQ.Client;

namespace Oficina.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public const string Section = "RabbitMq";

    [Required]
    public string Host { get; init; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string VirtualHost { get; init; } = "/";

    public bool UseTls { get; init; }

    [Required]
    public string Exchange { get; init; } = "oficina.events";

    public ConnectionFactory CreateConnectionFactory(string clientName) => new()
    {
        HostName = Host,
        Port = Port,
        UserName = Username,
        Password = Password,
        VirtualHost = VirtualHost,
        Ssl = new SslOption(Host, enabled: UseTls),
        ClientProvidedName = clientName
    };
}
