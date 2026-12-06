namespace Bakery.SharedKernel;

/// <summary>Rate-limit policy names (design Q2); the API host defines them, modules attach them to endpoints.</summary>
public static class RateLimits
{
    /// <summary>Anonymous writes (placing and cancelling orders): 10 per 10 minutes per customer address.</summary>
    public const string PublicWrites = "public-writes";
}
