using Azure.AI.Projects;
using Azure.Core;
using Azure.Identity;
using caveman.core;
using Microsoft.Agents.AI;
using ChatOptions = Microsoft.Extensions.AI.ChatOptions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using BlazorOffice.Api;
using OpenAI;
using OpenAI.Responses;

namespace BlazorOffice.Chat;

public interface IAgentChatService
{
    Task<string> GetReplyAsync(string message, CancellationToken cancellationToken);
}

public sealed class AgentChatConfigurationException(string message) : Exception(message)
{
}

public sealed class FoundryAgentChatService(
    IConfiguration configuration,
    IHostEnvironment hostEnvironment,
    Func<IHostEnvironment, TokenCredential>? credentialFactory = null,
    ILoggerFactory? loggerFactory = null) : IAgentChatService, IDisposable
{
    private const string AzureOpenAiScope = "https://ai.azure.com/.default";

    private readonly object agentLock = new();
    private AIAgent? agent;
    private AgentSkillsProvider? skills;

    public AIAgent GetAgent()
    {
        lock (agentLock)
        {
            try
            {
                return agent ??= CreateAgent();
            }
            catch (CredentialUnavailableException)
            {
                throw new AgentChatConfigurationException(GetCredentialUnavailableMessage());
            }
        }
    }

    public async Task<string> GetReplyAsync(string message, CancellationToken cancellationToken)
    {
        try
        {
            var response = await GetAgent().RunAsync(message, cancellationToken: cancellationToken);
            return response.ToString();
        }
        catch (CredentialUnavailableException)
        {
            throw new AgentChatConfigurationException(GetCredentialUnavailableMessage());
        }
    }

    private AIAgent CreateAgent()
    {
        var missingSettings = new[]
        {
            (Name: "Foundry:ApiUrl", Value: configuration["Foundry:ApiUrl"]),
            (Name: "Foundry:Model", Value: configuration["Foundry:Model"])
        }.Where(setting => string.IsNullOrWhiteSpace(setting.Value)).Select(setting => setting.Name).ToArray();

        if (missingSettings.Length > 0)
        {
            var environmentVariables = string.Join(", ", missingSettings.Select(name => name.Replace(":", "__")));
            throw new AgentChatConfigurationException(
                $"Assistant configuration is incomplete. Set {string.Join(", ", missingSettings)} " +
                $"(environment variables: {environmentVariables}).");
        }

        var instructionsPath = Path.Combine(AppContext.BaseDirectory, "instructions.md");
        if (!File.Exists(instructionsPath))
        {
            throw new AgentChatConfigurationException(
                $"Assistant instruction file is missing. Deploy instructions.md to {AppContext.BaseDirectory}.");
        }

        var instructions = File.ReadAllText(instructionsPath);
        if (string.IsNullOrWhiteSpace(instructions))
        {
            throw new AgentChatConfigurationException("Assistant instruction file instructions.md is empty.");
        }

        var responsesEndpoint = NormalizeResponsesApiEndpoint(configuration["Foundry:ApiUrl"]!);

        var skillSource = new CachingAgentSkillsSource(
            new CompressingAgentSkillsSource(
                new AgentFileSkillsSource(Path.Combine(AppContext.BaseDirectory, "skills"))));
        var createdSkills = new AgentSkillsProvider(
            skillSource,
            options: new AgentSkillsProviderOptions { DisableLoadSkillApproval = true },
            ownsSource: true);

        try
        {
            var model = configuration["Foundry:Model"]!;
            var apiKey = configuration["Foundry:ApiKey"];
            var credential = string.IsNullOrWhiteSpace(apiKey)
                ? new SanitizingTokenCredential(
                    (credentialFactory ?? CreateCredential)(hostEnvironment),
                    GetCredentialUnavailableMessage())
                : null;
            var chatClient = CreateResponsesChatClient(responsesEndpoint, model, apiKey, credential);

            var createdAgent = new ChatClientAgent(
                chatClient,
                new ChatClientAgentOptions
                {
                    Name = "WordAssistant",
                    ChatOptions = new ChatOptions
                    {
                        ModelId = model,
                        Instructions = instructions
                    },
                    AIContextProviders = [createdSkills]
                },
                loggerFactory ?? NullLoggerFactory.Instance);
            var loggedAgent = new AIAgentBuilder(createdAgent)
                .UseLogging(loggerFactory ?? NullLoggerFactory.Instance)
                .Build();

            skills = createdSkills;
            return loggedAgent;
        }
        catch
        {
            createdSkills.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        lock (agentLock)
        {
            skills?.Dispose();
            skills = null;
            agent = null;
        }
    }

    private string GetCredentialUnavailableMessage() =>
        hostEnvironment.IsDevelopment()
            ? "No supported Azure developer credential is available. Sign in with Azure CLI, Visual Studio, VS Code, or Azure PowerShell, then retry."
            : "Managed identity is unavailable. Enable a managed identity for this application and grant it access to the Foundry project.";

    private static TokenCredential CreateCredential(IHostEnvironment environment) =>
        environment.IsDevelopment()
            ? new DefaultAzureCredential()
            : new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

    internal static Uri NormalizeResponsesApiEndpoint(string configuredEndpoint)
    {
        if (!Uri.TryCreate(configuredEndpoint, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme is not ("https" or "http") ||
            !string.IsNullOrEmpty(endpoint.Query) ||
            !string.IsNullOrEmpty(endpoint.Fragment))
        {
            throw new AgentChatConfigurationException(
                "Foundry:ApiUrl must be an absolute HTTP or HTTPS Responses API URL without a query or fragment.");
        }

        var path = endpoint.AbsolutePath.TrimEnd('/');
        if (path.EndsWith("/responses", StringComparison.OrdinalIgnoreCase))
        {
            path = path[..^"/responses".Length];
        }

        if (!path.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase))
        {
            throw new AgentChatConfigurationException(
                "Foundry:ApiUrl must end in /openai/v1 or /openai/v1/responses.");
        }

        return new UriBuilder(endpoint)
        {
            Path = $"{path}/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
    }

#pragma warning disable OPENAI001
    internal static IChatClient CreateResponsesChatClient(
        Uri endpoint,
        string model,
        string? apiKey,
        TokenCredential? credential)
    {
        var options = new OpenAIClientOptions { Endpoint = endpoint };

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            return CreateResponsesChatClient(
                new ResponsesClient(new ApiKeyCredential(apiKey), options),
                model);
        }

        ArgumentNullException.ThrowIfNull(credential);
        return CreateResponsesChatClient(
            new ResponsesClient(new BearerTokenPolicy(credential, AzureOpenAiScope), options),
            model);
    }

    private static IChatClient CreateResponsesChatClient(ResponsesClient responseClient, string model) =>
        responseClient.AsIChatClient(model);

#pragma warning restore OPENAI001

    private sealed class SanitizingTokenCredential(TokenCredential inner, string message) : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            try
            {
                return inner.GetToken(requestContext, cancellationToken);
            }
            catch (CredentialUnavailableException)
            {
                throw new CredentialUnavailableException(message);
            }
        }

        public override async ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken)
        {
            try
            {
                return await inner.GetTokenAsync(requestContext, cancellationToken);
            }
            catch (CredentialUnavailableException)
            {
                throw new CredentialUnavailableException(message);
            }
        }
    }
}

internal sealed class CompressingAgentSkillsSource(AgentSkillsSource innerSource)
    : DelegatingAgentSkillsSource(innerSource)
{
    private readonly CavemanCompressionService _compressor = new CavemanCompressionService().WithCodeProtection(true);

    public override async Task<IList<AgentSkill>> GetSkillsAsync(
        AgentSkillsSourceContext context,
        CancellationToken cancellationToken = default)
    {
        var skills = await base.GetSkillsAsync(context, cancellationToken);
        var compressedSkills = new List<AgentSkill>(skills.Count);

        foreach (var skill in skills)
        {
            var content = await skill.GetContentAsync(cancellationToken);
            compressedSkills.Add(new CompressedAgentSkill(
                skill,
                await CompressMarkdownAsync(content, cancellationToken)));
        }

        return compressedSkills;
    }

    private async Task<string> CompressMarkdownAsync(string content, CancellationToken cancellationToken)
    {
        var lines = content.Split('\n');
        var compressedLines = new List<string>(lines.Length);
        var inFrontmatter = lines.Length > 0 && lines[0].TrimEnd('\r') == "---";
        var inCodeFence = false;

        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            if (inFrontmatter)
            {
                compressedLines.Add(line);
                if (line.TrimEnd('\r') == "---" && compressedLines.Count > 1)
                {
                    inFrontmatter = false;
                }

                continue;
            }

            if (trimmed.StartsWith("```", StringComparison.Ordinal) ||
                trimmed.StartsWith("~~~", StringComparison.Ordinal))
            {
                inCodeFence = !inCodeFence;
                compressedLines.Add(line);
                continue;
            }

            if (inCodeFence ||
                string.IsNullOrWhiteSpace(line) ||
                trimmed.StartsWith("#", StringComparison.Ordinal) ||
                IsTableSeparator(trimmed))
            {
                compressedLines.Add(line);
                continue;
            }

            var prefixLength = GetMarkdownPrefixLength(line);
            var prefix = line[..prefixLength];
            var prose = line[prefixLength..];
            var result = await _compressor.CompressAsync(
                prose,
                CavemanCompressionLevel.Syntactic,
                cancellationToken);
            compressedLines.Add(prefix + result.CompressedText);
        }

        return string.Join('\n', compressedLines);
    }

    private static bool IsTableSeparator(string line) =>
        line.Length > 0 &&
        line.Contains('|') &&
        line.All(character => character is '|' or '-' or ':' or ' ');

    private static int GetMarkdownPrefixLength(string line)
    {
        var start = line.Length - line.TrimStart().Length;
        var index = start;

        if (index >= line.Length)
        {
            return 0;
        }

        if (line[index] is '-' or '*' or '+' or '>')
        {
            index++;
            if (index < line.Length && line[index] == ' ')
            {
                return index + 1;
            }
        }
        else
        {
            while (index < line.Length && char.IsDigit(line[index]))
            {
                index++;
            }

            if (index > start && index + 1 < line.Length && line[index] == '.' && line[index + 1] == ' ')
            {
                return index + 2;
            }
        }

        return 0;
    }
}

internal sealed class CompressedAgentSkill(AgentSkill innerSkill, string compressedContent) : AgentSkill
{
    public override AgentSkillFrontmatter Frontmatter => innerSkill.Frontmatter;

    public override ValueTask<string> GetContentAsync(CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(compressedContent);

    public override ValueTask<AgentSkillResource?> GetResourceAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        innerSkill.GetResourceAsync(name, cancellationToken);

    public override ValueTask<AgentSkillScript?> GetScriptAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        innerSkill.GetScriptAsync(name, cancellationToken);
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
            return Results.Ok(new BlazorOffice.Api.ChatResponse(reply));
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
