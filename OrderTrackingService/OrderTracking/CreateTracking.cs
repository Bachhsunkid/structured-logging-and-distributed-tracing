using ErrorOr;
using MediatR;
using MongoDB.Driver;
using OrderTrackingService.Database;

namespace OrderTrackingService.OrderTracking;

internal static class CreateTracking
{
	internal sealed record CreateTrackingCommand(Shipment Shipment)
		: IRequest<ErrorOr<Tracking>>;

	internal sealed class CreateTrackingHandler(MongoDbContext context, ILogger<CreateTrackingHandler> logger)
		: IRequestHandler<CreateTrackingCommand, ErrorOr<Tracking>>
	{
		public async Task<ErrorOr<Tracking>> Handle(CreateTrackingCommand request, CancellationToken cancellationToken)
		{
			var shipmentNumber = request.Shipment.Number;

			var trackingAlreadyExists = await context.Trackings
				.Find(s => s.Number == shipmentNumber)
				.AnyAsync(cancellationToken);

			if (trackingAlreadyExists)
			{
				logger.LogInformation("Tracking for a shipment number '{ShipmentNumber}' is already created", shipmentNumber);
				return Error.Failure($"Tracking for a shipment number '{shipmentNumber}' is already created");
			}

			var createdTime = DateTime.UtcNow;

			var tracking = CreateTracking(request, shipmentNumber, createdTime);
			await context.Trackings.InsertOneAsync(tracking, cancellationToken: cancellationToken);

			logger.LogInformation("Created tracking: {@Tracking}", tracking);

			return tracking;
		}

		private static Tracking CreateTracking(CreateTrackingCommand request, string trackingNumber, DateTime createdTime)
		{
			return new Tracking
			{
				Number = trackingNumber,
				Status = request.Shipment.Status,
				ShipmentDetails = new ShipmentDetails
				{
					Number = request.Shipment.Number,
					OrderId = request.Shipment.OrderId,
					Address = request.Shipment.Address,
					Carrier = request.Shipment.Carrier,
					ReceiverEmail = request.Shipment.ReceiverEmail
				},
				CreatedAt = createdTime,
				UpdatedAt = null,
				HistoryItems = [ new TrackingHistoryItem
					{
						Status = request.Shipment.Status,
						Timestamp = createdTime
					}
				]
			};
		}
	}
}
