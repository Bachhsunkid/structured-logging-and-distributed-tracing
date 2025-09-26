namespace OrderTrackingService.Emails;

public interface IEmailService
{
	Task SendAsync(EmailRequest request, CancellationToken cancellationToken);
}
