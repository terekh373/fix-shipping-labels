using Warehouse.Labels;

namespace Warehouse.Carrier;

/// <summary>The delivery company's API.</summary>
public interface ICarrierClient
{
    Task<CarrierResponse> CreateLabelAsync(Order order, CancellationToken cancellationToken);
}

public record CarrierResponse(bool Accepted, string? TrackingNumber, string? Reason);
