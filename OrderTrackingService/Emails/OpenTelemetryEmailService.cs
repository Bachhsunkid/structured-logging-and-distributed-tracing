using OpenTelemetry.Trace;

namespace OrderTrackingService.Emails;

public class OpenTelemetryEmailService(IEmailService emailService) : IEmailService
{
	public async Task SendAsync(EmailRequest request, CancellationToken cancellationToken)
	{
		var tracer = TracerProvider.Default.GetTracer("MailKit");

		using var span = tracer.StartActiveSpan("MailKit.SendEmail");
		span.SetAttribute("email.subject", request.Subject);

		try
		{
			await emailService.SendAsync(request, cancellationToken);
			span.SetStatus(Status.Ok);
		}
		catch (Exception ex)
		{
			span.SetStatus(Status.Error.WithDescription(ex.Message));
			throw;
		}
	}
}
