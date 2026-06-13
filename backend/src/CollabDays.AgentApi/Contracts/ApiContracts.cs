namespace CollabDays.AgentApi.Contracts;

public sealed record ChatRequest(string? ConversationId, string? Message);

public sealed record NewConversationResponse(string ConversationId);

public sealed record HealthResponse(string Status, string Mode, string Model);
