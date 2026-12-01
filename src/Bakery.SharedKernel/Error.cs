namespace Bakery.SharedKernel;

/// <summary>What kind of expected failure an <see cref="Error"/> is; decides the HTTP status.</summary>
public enum ErrorKind
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
}

/// <summary>An expected failure with a stable code such as <c>ordering.slot_full</c>.</summary>
public sealed record Error(string Code, string Message, ErrorKind Kind, IReadOnlyDictionary<string, string[]>? Fields = null);
