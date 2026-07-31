namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Limit, int Offset, long Total);
