using MediatR;
using OrderTrackingService.Emails;

namespace OrderTrackingService.OrderTracking.Notifications;

public class ShipmentStatusUpdatedNotificationHandler(IEmailService emailService)
	: INotificationHandler<ShipmentStatusUpdatedNotification>
{
	public async Task Handle(ShipmentStatusUpdatedNotification notification, CancellationToken cancellationToken)
	{
		var subject = $"Shipment {notification.ShipmentNumber} Status Update";
		var body = $"Shipment {notification.ShipmentNumber} status has been updated to {notification.Status:G} at {notification.DateTime:dd.MM.yyyy HH:mm}.";

		var emailRequest = new EmailRequest(notification.Email, subject, body);
		await emailService.SendAsync(emailRequest, cancellationToken);
	}
}
