using MassTransit;
using MediatR;
using OrderTrackingService.Cache;
using OrderTrackingService.Database;
using OrderTrackingService.OrderTracking;
using ShippingService.PublicApi.Events;
using ShippingService.Shared.Models;

namespace OrderTrackingService.ExternalApi.MessageBus;

public class ShipmentCreatedConsumer(
	IMediator mediator,
	ICacheService cacheService,
	ILogger<ShipmentCreatedConsumer> logger)
	: IConsumer<ShipmentCreatedEvent>
{
	public async Task Consume(ConsumeContext<ShipmentCreatedEvent> context)
	{
		var message = context.Message;

		logger.LogInformation("Received shipment created event: {@Event}", message);

		var shipment = CreateShipment(message);
		var command = new CreateTracking.CreateTrackingCommand(shipment);

		var response = await mediator.Send(command, context.CancellationToken);
		if (response.IsError)
		{
			logger.LogDebug("Shipment by tracking number {TrackingNumber} not found", message.Number);
			return;
		}

		await SaveTrackingInCacheAsync(response.Value);
	}

	private static Shipment CreateShipment(ShipmentCreatedEvent message)
	{
		return new Shipment
		{
			Number = message.Number,
			OrderId = message.OrderId,
			Address = message.Address,
			Carrier = message.Carrier,
			Status = ShipmentStatus.Created,
			ReceiverEmail = message.ReceiverEmail
		};
	}

	private async Task SaveTrackingInCacheAsync(Tracking tracking)
	{
		var cacheKey = $"tracking:{tracking.Number}";
		await cacheService.SetAsync(cacheKey, tracking);
	}
}
