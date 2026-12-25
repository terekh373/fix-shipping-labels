namespace Warehouse.Labels;

public class LabelRejectedException(int orderId, string? reason)
    : Exception($"The carrier rejected order {orderId}: {reason}")
{
    public int OrderId { get; } = orderId;
}
