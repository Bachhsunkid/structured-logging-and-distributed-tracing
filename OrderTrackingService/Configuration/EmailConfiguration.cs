namespace OrderTrackingService.Configuration;

public record EmailConfiguration
{
	public required string FromName { get; init; }

	public required string FromAddress { get; init; }

	public required string Host { get; init; }

	public int Port { get; init; }

	public bool UseSsl { get; init; }

	public required string UserName { get; init; }

	public required string Password { get; init; }
}
