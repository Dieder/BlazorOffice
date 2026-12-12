using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using BlazorOffice.Api;
using Microsoft.Agents.AI;
using BlazorOffice.Chat;
using BlazorOffice.Client.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OpenAI.Responses;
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
                ["Foundry:Model"] = ""
            })
            .Build();
        var service = new FoundryAgentChatService(configuration, CreateHostEnvironment("Development"));

        var exception = await Assert.ThrowsAsync<AgentChatConfigurationException>(
            () => service.GetReplyAsync("Hello", CancellationToken.None));

        Assert.Contains("Foundry:Model", exception.Message);
        Assert.Contains("Foundry__Model", exception.Message);
    }

    [Fact]
    public void FoundryChatServiceResolvesFromHostDependencyInjection()
    {
        using var serviceProvider = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IHostEnvironment>(CreateHostEnvironment("Development"))
            .AddSingleton<IAgentChatService, FoundryAgentChatService>()
            .BuildServiceProvider();

        Assert.IsType<FoundryAgentChatService>(serviceProvider.GetRequiredService<IAgentChatService>());
    }

    [Fact]
    public void AguiAgentUsesLoggingWrapperForStreamingFailures()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Foundry:ApiUrl"] = "https://example.services.ai.azure.com/openai/v1/responses",
                ["Foundry:Model"] = "gpt-6-luna"
            })
            .Build();
        using var loggerFactory = LoggerFactory.Create(_ => { });
        using var service = new FoundryAgentChatService(
            configuration,
            CreateHostEnvironment("Development"),
            _ => new UnavailableTokenCredential(),
            loggerFactory);

        Assert.IsType<LoggingAgent>(service.GetAgent());
    }

    [Theory]
    [InlineData(
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/responses",
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/")]
    [InlineData(
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/",
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/")]
    [InlineData(
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/responses/",
        "https://dtimmerman-8480-resource.services.ai.azure.com/openai/v1/")]
    public void ResponsesEndpointIsNormalizedToVersionedApiRoot(string endpoint, string expected)
    {
        var normalized = FoundryAgentChatService.NormalizeResponsesApiEndpoint(endpoint);

        Assert.Equal(new Uri(expected), normalized);
    }

    [Fact]
#pragma warning disable OPENAI001
    public void ResponsesProviderUsesNormalizedEndpointAndStreamingChatAdapter()
    {
        var endpoint = FoundryAgentChatService.NormalizeResponsesApiEndpoint(
            "https://example.services.ai.azure.com/openai/v1/responses");
        using var chatClient = FoundryAgentChatService.CreateResponsesChatClient(
            endpoint,
            "gpt-6-luna",
            apiKey: null,
            new UnavailableTokenCredential());
        var responsesClient = chatClient.GetService(typeof(ResponsesClient)) as ResponsesClient;

        Assert.NotNull(responsesClient);
        Assert.Equal(endpoint, responsesClient.Endpoint);
        Assert.Equal("OpenAIResponsesChatClient", chatClient.GetType().Name);
    }
#pragma warning restore OPENAI001

    [Theory]
    [InlineData("https://example.services.ai.azure.com/openai/v1/chat/completions")]
    [InlineData("https://example.services.ai.azure.com/api/projects/test")]
    public void NonResponsesEndpointsAreRejected(string endpoint)
    {
        var exception = Assert.Throws<AgentChatConfigurationException>(
            () => FoundryAgentChatService.NormalizeResponsesApiEndpoint(endpoint));

        Assert.Contains("/openai/v1/responses", exception.Message);
    }

    [Theory]
    [InlineData("Development", "Azure developer credential")]
    [InlineData("Production", "Managed identity")]
    public async Task UnavailableCredentialsReturnActionableConfigurationErrors(
        string environmentName,
        string expectedMessage)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Foundry:ApiUrl"] = "https://example.services.ai.azure.com/openai/v1/responses",
                ["Foundry:Model"] = "gpt-6-luna"
            })
            .Build();
        var environment = CreateHostEnvironment(environmentName);
        IHostEnvironment? environmentReceivedByCredentialFactory = null;
        using var service = new FoundryAgentChatService(
            configuration,
            environment,
            credentialEnvironment =>
            {
                environmentReceivedByCredentialFactory = credentialEnvironment;
                return new UnavailableTokenCredential();
            });
        Assert.Same(service.GetAgent(), service.GetAgent());

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(
                new ChatRequest("Hello"),
                service,
                NullLogger<ChatApi>.Instance,
                CancellationToken.None));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCode);
        Assert.Contains(expectedMessage, error, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private token detail", error);
        Assert.Same(environment, environmentReceivedByCredentialFactory);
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
        var service = new FakeAgentChatService { Exception = new HttpRequestException("private Responses API details") };

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest("Hello"), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status502BadGateway, statusCode);
        Assert.Contains("provider could not complete", error);
        Assert.DoesNotContain("private Responses API details", error);
    }

    [Fact]
    public async Task MissingConfigurationReturnsAServiceUnavailableError()
    {
        var service = new FakeAgentChatService
        {
            Exception = new AgentChatConfigurationException("Set Foundry:ApiUrl and Foundry:Model.")
        };

        var (statusCode, error) = await ExecuteAsync(
            await ChatApi.HandleAsync(new ChatRequest("Hello"), service, NullLogger<ChatApi>.Instance, CancellationToken.None));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCode);
        Assert.Contains("Foundry:ApiUrl", error);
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
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        await using var body = new MemoryStream();
        context.Response.Body = body;

        await result.ExecuteAsync(context);
        body.Position = 0;
        using var reader = new StreamReader(body);
        return (context.Response.StatusCode, await reader.ReadToEndAsync());
    }

    private static IHostEnvironment CreateHostEnvironment(string environmentName) =>
        new TestHostEnvironment
        {
            EnvironmentName = environmentName,
            ApplicationName = nameof(ChatFeatureTests),
            ContentRootPath = AppContext.BaseDirectory,
            ContentRootFileProvider = new NullFileProvider()
        };

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = string.Empty;
        public string ApplicationName { get; set; } = string.Empty;
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class UnavailableTokenCredential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            throw new CredentialUnavailableException("private token detail");

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken) =>
            ValueTask.FromException<AccessToken>(new CredentialUnavailableException("private token detail"));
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
