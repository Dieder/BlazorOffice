using System.Text.Json;
using BlazorOffice.Chat;
using BlazorOffice.Client;
using BlazorOffice.Client.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BlazorOffice.Tests;

public class ChatFeatureTests
{
    [Fact]
    public async Task MissingProviderSettingsAreReportedWithoutCallingProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Foundry:ApiUrl"] = "https://example.openai.azure.com/openai/v1",
                ["Foundry:ApiKey"] = "",
                ["Foundry:Model"] = ""
            })
            .Build();
        var service = new FoundryAgentChatService(configuration);

        var exception = await Assert.ThrowsAsync<AgentChatConfigurationException>(
            () => service.GetReplyAsync("Hello", CancellationToken.None));

        Assert.Contains("Foundry:ApiKey", exception.Message);
        Assert.Contains("Foundry:Model", exception.Message);
        Assert.Contains("Foundry__ApiKey", exception.Message);
        Assert.Contains("Foundry__Model", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task EmptyMessagesAreRejectedWithoutCallingProvider(string? message)
    {
        var service = new FakeAgentChatService();

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest(message), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Contains("Enter a message", error);
        Assert.Equal(0, service.CallCount);
    }

    [Fact]
    public async Task ProviderFailuresReturnAnExplicitGatewayError()
    {
        var service = new FakeAgentChatService { Exception = new InvalidOperationException("provider details") };

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest("Hello"), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status502BadGateway, statusCode);
        Assert.Contains("provider could not complete", error);
        Assert.DoesNotContain("provider details", error);
    }

    [Fact]
    public async Task MissingConfigurationReturnsAServiceUnavailableError()
    {
        var service = new FakeAgentChatService
        {
            Exception = new AgentChatConfigurationException("Set Foundry:ApiKey and Foundry:Model.")
        };

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest("Hello"), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCode);
        Assert.Contains("Foundry:ApiKey", error);
    }

    [Fact]
    public async Task ValidMessagesReturnTheAgentResponse()
    {
        var service = new FakeAgentChatService();

        var (statusCode, body) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest("Hello"), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("**Assistant**", json.RootElement.GetProperty("reply").GetString());
        Assert.Equal(1, service.CallCount);
    }

    [Fact]
    public void MarkdownOutputPreservesFormattingAndEscapesHtml()
    {
        var html = MarkdownRenderer.ToHtml(
            "**Bold**\n\n<script>alert(1)</script>\n\n![x](x \" onerror=alert(1)\")\n\n[unsafe](javascript:alert(1))");

        Assert.Contains("<strong>Bold</strong>", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror=\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("href=\"javascript:", html, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(int StatusCode, string Body)> ExecuteAsync(IResult result)
    {
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var body = new MemoryStream();
        context.Response.Body = body;

        await result.ExecuteAsync(context);
        body.Position = 0;
        using var reader = new StreamReader(body);
        return (context.Response.StatusCode, await reader.ReadToEndAsync());
    }

    private sealed class FakeAgentChatService : IAgentChatService
    {
        public int CallCount { get; private set; }
        public Exception? Exception { get; init; }

        public Task<string> GetReplyAsync(string message, CancellationToken cancellationToken)
        {
            CallCount++;
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult("**Assistant**");
        }
    }
}
