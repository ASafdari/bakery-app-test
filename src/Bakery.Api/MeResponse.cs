namespace Bakery.Api;

/// <summary>The signed-in caller as the API sees them.</summary>
public sealed record MeResponse(string Subject, IReadOnlyList<string> Permissions);
