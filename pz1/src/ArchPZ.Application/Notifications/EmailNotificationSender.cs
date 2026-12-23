namespace ArchPZ.Application.Notifications;

/// <summary>Імітація надсилання листа (вивід у консоль).</summary>
public sealed class EmailNotificationSender
{
    public void Send(string recipient, string subject, string body) =>
        Console.WriteLine($"[EMAIL] to={recipient} subject=\"{subject}\": {body}");
}
