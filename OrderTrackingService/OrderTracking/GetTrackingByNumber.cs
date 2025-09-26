using MediatR;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using OrderTrackingService.Cache;
using OrderTrackingService.Database;
using OrderTrackingService.ExternalApi.WebApi;
using ShippingService.Shared.Models;

namespace OrderTrackingService.OrderTracking;

internal static class GetTrackingByNumber
{
	internal sealed record GetTrackingByNumberQuery(string TrackingNumber)
		: IRequest<TrackingResponse?>;

	internal sealed record TrackingResponse(
		string Number,
		ShipmentStatus Status,
		ShipmentDetails ShipmentDetails,
		List<TrackingHistoryItem> HistoryItems);

	internal sealed class GetTrackingByNumberHandler(
		MongoDbContext context,
		IShippingService shippingService,
		ICacheService cacheService,
		IMediator mediator,
		ILogger<GetTrackingByNumberHandler> logger)
		: IRequestHandler<GetTrackingByNumberQuery, TrackingResponse?>
	{
		public async Task<TrackingResponse?> Handle(GetTrackingByNumberQuery request, CancellationToken cancellationToken)
		{
			var tracking = await GetTrackingFromCacheAsync(request.TrackingNumber);
			if (tracking is not null)
			{
				return CreateTrackingResponse(tracking);
			}

			tracking = await GetTrackingFromDbAsync(request, cancellationToken);
			if (tracking is not null)
			{
				await SaveTrackingInCacheAsync(tracking);
				return CreateTrackingResponse(tracking);
			}

			logger.LogInformation("Tracking with number {TrackingNumber} not found in the database. Sending request to shipping-service", request.TrackingNumber);

			var shipment = await shippingService.GetShipmentAsync(request.TrackingNumber);
			if (shipment is null)
			{
				logger.LogDebug("Shipment by tracking number {TrackingNumber} not found", request.TrackingNumber);
				return null;
			}

			var command = new CreateTracking.CreateTrackingCommand(shipment);

			var response = await mediator.Send(command, cancellationToken);
			if (response.IsError)
			{
				logger.LogDebug("Tracking with number {TrackingNumber} not found", request.TrackingNumber);
				return null;
			}

			tracking = response.Value;

			await SaveTrackingInCacheAsync(tracking);
			return CreateTrackingResponse(tracking);
		}

		private async Task<Tracking?> GetTrackingFromCacheAsync(string trackingNumber)
		{
			var cacheKey = $"tracking:{trackingNumber}";
			return await cacheService.GetAsync<Tracking>(cacheKey);
		}

		private async Task<Tracking?> GetTrackingFromDbAsync(GetTrackingByNumberQuery request, CancellationToken cancellationToken)
		{
			return await context.Trackings
				.Find(s => s.Number == request.TrackingNumber)
				.FirstOrDefaultAsync(cancellationToken);
		}

		private async Task SaveTrackingInCacheAsync(Tracking tracking)
		{
			var cacheKey = $"tracking:{tracking.Number}";
			await cacheService.SetAsync(cacheKey, tracking);
		}

		private static TrackingResponse CreateTrackingResponse(Tracking tracking)
		{
			return new TrackingResponse(tracking.Number, tracking.Status, tracking.ShipmentDetails, tracking.HistoryItems);
		}
	}

	internal static void MapGetTrackingByNumberEndpoint(this WebApplication app)
	{
		app.MapGet("/api/tracking/{trackingNumber}",
			async ([FromRoute] string trackingNumber, IMediator mediator) =>
		{
			var response = await mediator.Send(new GetTrackingByNumberQuery(trackingNumber));
			return response is not null ? Results.Ok(response) : Results.NotFound($"Tracking with number '{trackingNumber}' not found");
		});
	}
}
