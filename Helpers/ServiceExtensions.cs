namespace VlcNeo.Helpers;

public static class ServiceExtensions
{
    public static T GetRequired<T>(this IServiceProvider provider)
        => (T)(provider.GetService(typeof(T))
               ?? throw new InvalidOperationException($"Service {typeof(T).Name} not registered"));
}
