using ShippingService.Shared.Models;

namespace OrderTrackingService.Database;

public class Shipment
{
	public required string Number { get; set; }

	public required string OrderId { get; set; }

	public required Address Address { get; set; }

	public required string Carrier { get; set; }

	public required string ReceiverEmail { get; set; }

	public required ShipmentStatus Status { get; set; }
}
