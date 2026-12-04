namespace ShopHub.Common.Exceptions;

public sealed class ConflictException(string message)
    : Exception(message);