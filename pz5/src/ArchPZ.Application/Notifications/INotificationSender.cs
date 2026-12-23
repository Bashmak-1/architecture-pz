namespace ArchPZ.Application.Notifications;

/// <summary>Абстракція надсилання сповіщень; конкретний канал (email, SMS) - у Infrastructure.</summary>
public interface INotificationSender
{
    void Send(string recipient, string subject, string body);
}
