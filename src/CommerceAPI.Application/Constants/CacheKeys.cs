namespace CommerceAPI.Application.Constants;

public static class CacheKeys
{
    public static string Product(int productId)
        => $"product:{productId}";


    public static string ProductNotFound(int productId)
        => $"product:{productId}:not-found";


    public static string ProductLock(int productId)
        => $"lock:product:{productId}";
}