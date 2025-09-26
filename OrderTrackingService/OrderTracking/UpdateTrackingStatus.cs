using ErrorOr;
using MediatR;
using MongoDB.Driver;
using OrderTrackingService.Database;
using OrderTrackingService.OrderTracking.Notifications;
using ShippingService.Shared.Models;

namespace OrderTrackingService.OrderTracking;

internal static class UpdateTrackingStatus
{
	internal sealed record UpdateTrackingStatusRequest(ShipmentStatus Status);

	internal sealed record UpdateTrackingCommand(string TrackingNumber, ShipmentStatus Status)
		: IRequest<ErrorOr<Tracking>>;

	internal sealed class UpdateTrackingHandler(
		MongoDbContext context,
		IMediator mediator,
		ILogger<UpdateTrackingCommand> logger)
		: IRequestHandler<UpdateTrackingCommand, ErrorOr<Tracking>>
	{
		public async Task<ErrorOr<Tracking>> Handle(UpdateTrackingCommand request, CancellationToken cancellationToken)
		{
			var tracking = await context.Trackings
				.Find(s => s.Number == request.TrackingNumber)
				.FirstOrDefaultAsync(cancellationToken);

			if (tracking is null)
			{
				logger.LogDebug("Tracking with number {TrackingNumber} not found", request.TrackingNumber);
				return Error.Failure("Tracking.NotFound", $"Tracking with number '{request.TrackingNumber}' not found");
			}

			tracking.UpdatedAt = DateTime.UtcNow;
			tracking.Status = request.Status;
			tracking.HistoryItems.Add(new TrackingHistoryItem
			{
				Status = request.Status,
				Timestamp = DateTime.UtcNow
			});

			var result = await context.Trackings.ReplaceOneAsync(x => x.Number == request.TrackingNumber, tracking, cancellationToken: cancellationToken);
			if (result.MatchedCount == 0)
			{
				logger.LogDebug("Tracking with number {TrackingNumber} not found", request.TrackingNumber);
				return Error.Failure("Tracking.NotFound", $"Tracking with number '{request.TrackingNumber}' not found");
			}

			logger.LogInformation("Updated state of tracking {TrackingNumber} to {NewState}", request.TrackingNumber, request.Status);

			var notification = new ShipmentStatusUpdatedNotification(tracking.Number, tracking.Status, DateTime.Now, tracking.ShipmentDetails.ReceiverEmail);
			await mediator.Publish(notification, cancellationToken);

			return tracking;
		}
	}
}
