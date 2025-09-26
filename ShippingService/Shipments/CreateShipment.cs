using Bogus;
using ErrorOr;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using ShippingService.Database;
using ShippingService.PublicApi.Events;
using ShippingService.Shared.Models;

namespace ShippingService.Shipments;

internal static class CreateShipment
{
	private sealed record CreateShipmentRequest(
		string OrderId,
		Address Address,
		string Carrier,
		string ReceiverEmail,
		List<ShipmentItem> Items);

	internal sealed record CreateShipmentResponse(string ShipmentNumber);

	internal sealed record CreateShipmentCommand(
		string OrderId,
		Address Address,
		string Carrier,
		string ReceiverEmail,
		List<ShipmentItem> Items)
		: IRequest<ErrorOr<CreateShipmentResponse>>;

	internal sealed class CreateShipmentHandler(
		MongoDbContext context,
		IBus bus,
		ILogger<CreateShipmentHandler> logger)
		: IRequestHandler<CreateShipmentCommand, ErrorOr<CreateShipmentResponse>>
	{
		public async Task<ErrorOr<CreateShipmentResponse>> Handle(
			CreateShipmentCommand request,
			CancellationToken cancellationToken)
		{
			var shipmentAlreadyExists = await context.Shipments
				.Find(s => s.OrderId == request.OrderId)
				.AnyAsync(cancellationToken);

			if (shipmentAlreadyExists)
			{
				logger.LogInformation("Shipment for order '{OrderId}' is already created", request.OrderId);
				return Error.Failure($"Shipment for order '{request.OrderId}' is already created");
			}

			var shipmentNumber = new Faker().Commerce.Ean8();
			var shipment = CreateShipment(request, shipmentNumber);

			await context.Shipments.InsertOneAsync(shipment, cancellationToken: cancellationToken);

			logger.LogInformation("Created shipment: {@Shipment}", shipment);

			var shipmentCreatedEvent = CreateShipmentCreatedEvent(shipment);
			await bus.Publish(shipmentCreatedEvent, cancellationToken);

			return new CreateShipmentResponse(shipment.Number);
		}

		private static Shipment CreateShipment(CreateShipmentCommand request, string shipmentNumber)
		{
			return new Shipment
			{
				Number = shipmentNumber,
				OrderId = request.OrderId,
				Address = request.Address,
				Carrier = request.Carrier,
				ReceiverEmail = request.ReceiverEmail,
				Items = request.Items,
				Status = ShipmentStatus.Created,
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = null
			};
		}

		private static ShipmentCreatedEvent CreateShipmentCreatedEvent(Shipment shipment)
		{
			var shipmentCreatedEvent = new ShipmentCreatedEvent(
				shipment.Number,
				shipment.OrderId,
				shipment.Address,
				shipment.Carrier,
				shipment.ReceiverEmail,
				shipment.Status);

			return shipmentCreatedEvent;
		}
	}

	internal static void MapCreateShipmentEndpoint(this WebApplication app)
	{
		app.MapPost("/api/shipments",
			async ([FromBody] CreateShipmentRequest request, IMediator mediator) =>
			{
				var command = new CreateShipmentCommand(
					request.OrderId,
					request.Address,
					request.Carrier,
					request.ReceiverEmail,
					request.Items);

				var response = await mediator.Send(command);
				if (response.IsError)
				{
					return Results.BadRequest(response.Errors);
				}

				return Results.Ok(response.Value);
			});
	}
}
