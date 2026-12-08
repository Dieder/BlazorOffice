namespace BlazorOffice.Client.Components;

public static class AgentChatState
{
    public static bool CanSend(string? message, bool isSending)
        => !isSending && !string.IsNullOrWhiteSpace(message);
}
