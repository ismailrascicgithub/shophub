namespace ShopHub.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = "localhost";

    public int Port { get; init; } = 5672;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public Uri CreateConnectionUri()
    {
        if (string.IsNullOrWhiteSpace(Host) ||
            string.IsNullOrWhiteSpace(Username) ||
            string.IsNullOrWhiteSpace(Password) ||
            Port is < 1 or > 65535)
        {
            throw new InvalidOperationException(
                "RabbitMQ configuration is invalid.");
        }

        var builder = new UriBuilder("amqp", Host, Port)
        {
            UserName = Uri.EscapeDataString(Username),
            Password = Uri.EscapeDataString(Password),
            Path = "/%2F"
        };

        return builder.Uri;
    }
}