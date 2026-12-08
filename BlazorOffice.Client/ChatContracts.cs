namespace BlazorOffice.Client;

public sealed record ChatRequest(string? Message);

public sealed record ChatResponse(string Reply);

public sealed record ChatError(string Error);
