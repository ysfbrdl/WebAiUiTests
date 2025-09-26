namespace Core.Agents;

using Core.Domain;

public sealed record PlayAction(
    string Action,                      // goto, click, type, waitForVisible, ...
    LocatorSelector? Selector = null,
    string? Value = null,               // text to type, url, etc.
    bool IsSecret = false               // if value comes from secret/env
);

public sealed record ApiAction(
    string Method,                      // GET, POST, PUT, DELETE
    string Path,                        // "/api/account"
    Dictionary<string, string>? Headers = null,
    Dictionary<string, object>? Query = null,
    object? Body = null,
    string? SaveAs = null,              // save response in ContextStore under this key
    string RunMode = "Always"           // "Always" | "RecordOnly" | "ReplayOnly"
);

public sealed record AssertionAction(
    string Type,                        // textVisible, urlContains, ...
    string? Text = null,
    string? Value = null
);

public sealed record ActionPlan(
    IReadOnlyList<PlayAction> Actions,
    string? Rationale = null,
    IReadOnlyList<ApiAction>? ApiActions = null
);

public sealed record AssertionPlan(
    IReadOnlyList<AssertionAction> Actions,
    string? Rationale = null
);
