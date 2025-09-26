using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ShippingService.Shared.Models;

namespace OrderTrackingService.Database;

public class Tracking
{
	[BsonId]
	[BsonRepresentation(BsonType.ObjectId)]
	public string Id { get; set; } = null!;

	public required string Number { get; set; }

	public required ShipmentStatus Status { get; set; }

	public required ShipmentDetails ShipmentDetails { get; set; }

	public required List<TrackingHistoryItem> HistoryItems { get; set; } = [];

	public required DateTime CreatedAt { get; set; }

	public required DateTime? UpdatedAt { get; set; }
}
