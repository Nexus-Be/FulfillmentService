namespace Fulfillment.Application.Services.Shipment;

using System;

public sealed record ShipmentResponse(
    Guid Id,
    Guid OrderId,
    Guid WarehouseId,
    Guid CarrierId,
    string? TrackingNumber,
    string Status,
    string ReceiverName,
    string ReceiverPhone,
    string ReceiverAddress);

public sealed record CreateShipmentResponse(
    Guid ShipmentId,
    string TrackingNumber,
    string LabelUrl,
    string Status,
    bool AlreadyExisted = false);

public sealed record ConfirmReturnData(
    Guid OrderId,
    int RestoredStock);

public sealed record ConfirmReturnResponse(
    bool Success,
    string Code,
    string Message,
    ConfirmReturnData Data);

public sealed record GhnSyncAttemptResult(
    bool Attempted,
    bool Success,
    string? Message = null,
    string? GhnStatus = null);

public sealed record SimulateShipperStatusResponse(
    string TrackingNumber,
    Guid OrderId,
    string PreviousStatus,
    string CurrentStatus,
    string? CommerceStatusNotified,
    bool IsSuccess,
    string Message,
    GhnSyncAttemptResult? GhnSync = null);

public sealed record SwitchCarrierStatusResponse(
    string TrackingNumber,
    Guid OrderId,
    string PreviousStatus,
    string CurrentStatus,
    string GhnStatus,
    string? CommerceStatusNotified,
    bool IsSuccess,
    string Message);

public sealed record CarrierLiveStatusDto(
    bool IsAvailable,
    string? OrderCode,
    string? RawStatus,
    string? MappedStatus,
    string? Description,
    DateTimeOffset? UpdatedAt,
    string? ErrorMessage = null);

public sealed record ShipmentStatusOverviewResponse(
    Guid ShipmentId,
    Guid OrderId,
    string? SubOrderNo,
    string? TrackingNumber,
    string? GhnOrderCode,
    string SystemShipmentStatus,
    string ExpectedSubOrderStatus,
    DateTimeOffset SystemUpdatedAt,
    CarrierLiveStatusDto CarrierStatus,
    bool IsSynchronized,
    string SyncMessage);

