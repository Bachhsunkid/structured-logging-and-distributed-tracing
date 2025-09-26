using ErrorOr;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using ShippingService.Database;
using ShippingService.PublicApi.Events;
using ShippingService.Shared.Models;

namespace ShippingService.Shipments;

internal static class UpdateShipmentStatus
{
	private sealed record UpdateShipmentStatusRequest(ShipmentStatus Status);

	internal sealed record UpdateShipmentStatusCommand(string ShipmentNumber, ShipmentStatus Status)
		: IRequest<ErrorOr<Success>>;

	internal sealed class UpdateShipmentStatusHandler(
		MongoDbContext context,
		IBus bus,
		ILogger<UpdateShipmentStatusCommand> logger)
		: IRequestHandler<UpdateShipmentStatusCommand, ErrorOr<Success>>
	{
		public async Task<ErrorOr<Success>> Handle(UpdateShipmentStatusCommand request, CancellationToken cancellationToken)
		{
			var update = Builders<Shipment>.Update.Set(s => s.Status, request.Status);
			var result = await context.Shipments.UpdateOneAsync(x => x.Number == request.ShipmentNumber, update, cancellationToken: cancellationToken);

			if (result.MatchedCount == 0)
			{
				logger.LogDebug("Shipment with number {ShipmentNumber} not found", request.ShipmentNumber);
				return Error.Failure("Shipment.NotFound", $"Shipment with number '{request.ShipmentNumber}' not found");
			}

			logger.LogInformation("Updated state of shipment {ShipmentNumber} to {NewState}", request.ShipmentNumber, request.Status);

			var shipmentCreatedEvent = new ShipmentStatusUpdatedEvent(request.ShipmentNumber, request.Status);
			await bus.Publish(shipmentCreatedEvent, cancellationToken);

			return Result.Success;
		}
	}

	internal static void MapUpdateShipmentStatusEndpoint(this WebApplication app)
	{
		app.MapPost("/api/shipments/update-status/{shipmentNumber}",
			async ([FromRoute] string shipmentNumber, [FromBody] UpdateShipmentStatusRequest request, IMediator mediator) =>
			{
				var command = new UpdateShipmentStatusCommand(shipmentNumber, request.Status);

				var response = await mediator.Send(command);
				if (response.IsError)
				{
					return Results.BadRequest(response.Errors);
				}

				return Results.NoContent();
			});
	}
}
