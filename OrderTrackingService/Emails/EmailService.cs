using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using OrderTrackingService.Configuration;

namespace OrderTrackingService.Emails;

public class EmailService(IOptions<EmailConfiguration> options) : IEmailService
{
	public async Task SendAsync(EmailRequest request, CancellationToken cancellationToken)
	{
		using var message = new MimeMessage();
		message.From.Add(new MailboxAddress(options.Value.FromName, options.Value.FromAddress));
		message.To.Add(new MailboxAddress(request.EmailTo, request.EmailTo));
		message.Subject = request.Subject;

		message.Body = new TextPart("plain")
		{
			Text = request.Body
		};

		using var client = new SmtpClient();
		client.ServerCertificateValidationCallback = (_, _, _, _) => true;

		await client.ConnectAsync(options.Value.Host, options.Value.Port, cancellationToken: cancellationToken);
		await client.AuthenticateAsync(options.Value.UserName, options.Value.Password, cancellationToken);

		await client.SendAsync(message, cancellationToken);
		await client.DisconnectAsync(true, cancellationToken);
	}
}
