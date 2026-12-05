namespace ShopHub.Common.Exceptions;

public sealed class DependencyUnavailableException(
    string message) : Exception(message);