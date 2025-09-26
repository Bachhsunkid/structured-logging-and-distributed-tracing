using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ShippingService.Shared.Models;

namespace ShippingService.Database;

public class Shipment
{
	[BsonId]
	[BsonRepresentation(BsonType.ObjectId)]
	public string Id { get; set; } = null!;

	public required string Number { get; set; }

	public required string OrderId { get; set; }

	public required Address Address { get; set; }

	public required string Carrier { get; set; }

	public required string ReceiverEmail { get; set; }

	public required ShipmentStatus Status { get; set; }

	public required List<ShipmentItem> Items { get; set; } = [];

	public required DateTime CreatedAt { get; set; }

	public required DateTime? UpdatedAt { get; set; }
}
