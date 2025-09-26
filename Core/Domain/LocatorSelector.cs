namespace Core.Domain;


public sealed record LocatorSelector(
string Strategy, // role, text, label, dataTestId, css, url
string? Name = null,
string? Value = null
);