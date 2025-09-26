using OrderTrackingService.Database;
using Refit;

namespace OrderTrackingService.ExternalApi.WebApi;

public interface IShippingService
{
	[Get("/api/shipments/{shipmentNumber}")]
	Task<Shipment?> GetShipmentAsync(string shipmentNumber);
}
