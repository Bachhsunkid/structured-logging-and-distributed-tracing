using MassTransit;
using MediatR;
using OrderTrackingService.Cache;
using OrderTrackingService.Database;
using OrderTrackingService.OrderTracking;
using ShippingService.PublicApi.Events;

namespace OrderTrackingService.ExternalApi.MessageBus;

public class ShipmentStatusUpdatedConsumer(
	IMediator mediator,
	ICacheService cacheService,
	ILogger<ShipmentStatusUpdatedConsumer> logger)
	: IConsumer<ShipmentStatusUpdatedEvent>
{
	public async Task Consume(ConsumeContext<ShipmentStatusUpdatedEvent> context)
	{
		var message = context.Message;

		logger.LogInformation("Received shipment status updated event: {@Event}", message);

		var command = new UpdateTrackingStatus.UpdateTrackingCommand(message.ShipmentNumber, message.Status);

		var response = await mediator.Send(command);
		if (response.IsError)
		{
			logger.LogDebug("Shipment by tracking number {TrackingNumber} not found", message.ShipmentNumber);
			return;
		}

		await SaveTrackingInCacheAsync(response.Value);
	}

	private async Task SaveTrackingInCacheAsync(Tracking tracking)
	{
		var cacheKey = $"tracking:{tracking.Number}";
		await cacheService.SetAsync(cacheKey, tracking);
	}
}
