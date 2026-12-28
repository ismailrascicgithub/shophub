using Microsoft.Extensions.Logging;
using ShopHub.Order.Application.Clients;
using System.Net;
using System.Net.Http.Json;
using ShopHub.Common.Exceptions;

namespace ShopHub.Order.Infrastructure.Clients;

public sealed class BasketClient(
    HttpClient httpClient,
    ILogger<BasketClient> logger) : IBasketClient
{
    public async Task<BasketResponse> GetBasketAsync(
        string authorization,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/basket/checkout");

        request.Headers.TryAddWithoutValidation(
            "Authorization",
            authorization);

        try
        {
            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new BasketResponse([]);
            }

            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
                throw new ShopHub.Order.Domain.OrderRuleException(
                    "Insufficient stock. Review the quantities in your basket.");

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Basket Service returned status {StatusCode}",
                    (int)response.StatusCode);

                throw new DependencyUnavailableException(
                    "Unable to retrieve the shopping basket.");
            }

            var basket = await response.Content
                .ReadFromJsonAsync<BasketResponse>(
                    cancellationToken);

            if (basket?.Items is null)
            {
                throw new DependencyUnavailableException(
                    "Basket Service returned an invalid response.");
            }

            return basket;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Basket Service is unavailable");

            throw new DependencyUnavailableException(
                "Basket Service is temporarily unavailable.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new DependencyUnavailableException(
                "Basket Service request timed out.");
        }
        catch (System.Text.Json.JsonException exception)
        {
            logger.LogWarning(
                exception,
                "Invalid Basket Service response");

            throw new DependencyUnavailableException(
                "Basket Service returned an invalid response.");
        }
    }
}
