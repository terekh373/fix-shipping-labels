using Warehouse.Carrier;

namespace Warehouse.Labels;

/// <summary>Gets shipping labels from the carrier. One instance serves the whole warehouse.</summary>
public class LabelService(ICarrierClient carrier)
{
    private const int MaxRequests = 3;

    private readonly RequestLimiter _limiter = new(MaxRequests);

    public async Task<Label> GetLabelAsync(Order order, CancellationToken cancellationToken = default)
    {
        await _limiter.EnterAsync(cancellationToken);

        var response = await carrier.CreateLabelAsync(order, cancellationToken);

        if (!response.Accepted)
        {
            throw new LabelRejectedException(order.Id, response.Reason);
        }

        _limiter.Exit();

        return new Label(order.Id, response.TrackingNumber!);
    }
}
