using Microsoft.Agents.AI;
using BlazorOffice.Client;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace BlazorOffice.Chat;

public interface IAgentChatService
{
    Task<string> GetReplyAsync(string message, CancellationToken cancellationToken);
}

public sealed class AgentChatConfigurationException(string message) : Exception(message)
{
}

public sealed class FoundryAgentChatService(IConfiguration configuration) : IAgentChatService
{
    public async Task<string> GetReplyAsync(string message, CancellationToken cancellationToken)
    {
        var missingSettings = new[]
        {
            (Name: "Foundry:ApiUrl", Value: configuration["Foundry:ApiUrl"]),
            (Name: "Foundry:ApiKey", Value: configuration["Foundry:ApiKey"]),
            (Name: "Foundry:Model", Value: configuration["Foundry:Model"])
        }.Where(setting => string.IsNullOrWhiteSpace(setting.Value)).Select(setting => setting.Name).ToArray();

        if (missingSettings.Length > 0)
        {
            var environmentVariables = string.Join(", ", missingSettings.Select(name => name.Replace(":", "__")));
            throw new AgentChatConfigurationException(
                $"Assistant configuration is incomplete. Set {string.Join(", ", missingSettings)} " +
                $"(environment variables: {environmentVariables}).");
        }

        var endpoint = configuration["Foundry:ApiUrl"]!;
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) ||
            endpointUri.Scheme is not ("https" or "http"))
        {
            throw new AgentChatConfigurationException("Foundry:ApiUrl must be an absolute HTTP or HTTPS URL.");
        }

        var client = new OpenAIClient(
            new ApiKeyCredential(configuration["Foundry:ApiKey"]!),
            new OpenAIClientOptions { Endpoint = endpointUri });
        AgentSkillsProvider skills = new(
            Path.Combine(AppContext.BaseDirectory, "skills"),
            options: new AgentSkillsProviderOptions { DisableLoadSkillApproval = true });
        AIAgent agent = client.GetChatClient(configuration["Foundry:Model"]!).AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "WordAssistant",
                ChatOptions = new()
                {
                    Instructions = "You are a helpful assistant. Respond clearly and use Markdown when it improves readability."
                },
                AIContextProviders = [skills]
            });

        var response = await agent.RunAsync(message, cancellationToken: cancellationToken);
        return response.ToString();
    }
}

public sealed class ChatApi
{
    public static async Task<IResult> HandleAsync(
        ChatRequest? request,
        IAgentChatService chatService,
        ILogger<ChatApi> logger,
        CancellationToken cancellationToken)
    {
        var message = request?.Message;
        if (string.IsNullOrWhiteSpace(message))
        {
            return Results.Json(new ChatError("Enter a message before sending it."), statusCode: StatusCodes.Status400BadRequest);
        }

        if (message.Length > 4000)
        {
            return Results.Json(new ChatError("Messages must be 4,000 characters or fewer."), statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            var reply = await chatService.GetReplyAsync(message, cancellationToken);
            return Results.Ok(new ChatResponse(reply));
        }
        catch (AgentChatConfigurationException exception)
        {
            logger.LogError(exception, "Assistant configuration is incomplete or invalid");
            return Results.Json(new ChatError(exception.Message), statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Assistant provider request failed");
            return Results.Json(
                new ChatError("The assistant provider could not complete the request. Check the configured endpoint, model, and credentials."),
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
