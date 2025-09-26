namespace OrderTrackingService.Configuration;

public record ShippingServiceConfiguration
{
	public required string Url { get; init; }
}
