using MediatR;
using ShippingService.Shared.Models;

namespace OrderTrackingService.OrderTracking.Notifications;

public record ShipmentStatusUpdatedNotification(
	string ShipmentNumber,
	ShipmentStatus Status,
	DateTime DateTime,
	string Email)
	: INotification;
