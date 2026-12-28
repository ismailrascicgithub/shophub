using ShopHub.Basket.Domain.Entities;

namespace ShopHub.Basket.Application.Features.Checkout;

public enum ConfirmationStatus { Duplicate, BasketNotFound, EmptyBasket, NoMatch, Changed }

public sealed record CheckoutConfirmationResult(
    ConfirmationStatus Status,
    IReadOnlyList<BasketItemChange> Changes);
