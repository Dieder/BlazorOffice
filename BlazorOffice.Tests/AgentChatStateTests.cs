using BlazorOffice.Client.Components;
using Xunit;

namespace BlazorOffice.Tests;

public class AgentChatStateTests
{
    [Theory]
    [InlineData("", false, false)]
    [InlineData("  ", false, false)]
    [InlineData("Hello", false, true)]
    [InlineData("Hello", true, false)]
    public void CanSendMatchesMessageAndLoadingState(string message, bool isSending, bool expected)
    {
        Assert.Equal(expected, AgentChatState.CanSend(message, isSending));
    }

    [Fact]
    public void CanSendRejectsNullMessage()
    {
        Assert.False(AgentChatState.CanSend(null, isSending: false));
    }
}
