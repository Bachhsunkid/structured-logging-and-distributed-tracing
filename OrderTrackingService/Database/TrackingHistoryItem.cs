using ShippingService.Shared.Models;

namespace OrderTrackingService.Database;

public class TrackingHistoryItem
{
	public required ShipmentStatus Status { get; set; }

	public required DateTime Timestamp { get; set; }
}
