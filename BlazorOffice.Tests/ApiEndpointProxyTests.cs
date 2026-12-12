using System.Net;
using System.Text;
using BlazorOffice.Chat;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BlazorOffice.Tests;

public sealed class ApiEndpointProxyTests
{
    [Fact]
    public async Task AgUiProxyPreservesRequestAndStreamsEventResponse()
    {
        const string requestBody = """{"messages":[{"role":"user","content":"Hi"}]}""";
        const string eventStream = "data: {\"type\":\"RUN_STARTED\"}\n\ndata: {\"type\":\"RUN_FINISHED\"}\n\n";
        string? forwardedBody = null;
        Uri? forwardedUri = null;
        string? forwardedAccept = null;
        string? forwardedContentType = null;
        string? forwardedContentLength = null;
        var forwardedContentLengthCount = 0;
        var handler = new DelegateHandler(async (request, cancellationToken) =>
        {
            forwardedUri = request.RequestUri;
            forwardedBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            forwardedAccept = request.Headers.Accept.ToString();
            forwardedContentType = request.Content.Headers.ContentType?.MediaType;
            if (request.Content.Headers.TryGetValues("Content-Length", out var contentLengths))
            {
                forwardedContentLengthCount = contentLengths.Count();
                forwardedContentLength = contentLengths.SingleOrDefault();
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(eventStream, Encoding.UTF8, "text/event-stream")
            };
        });
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api/"),
            Timeout = Timeout.InfiniteTimeSpan
        };
        var context = CreateContext("/ag-ui", requestBody);
        context.Request.QueryString = new QueryString("?trace=on");
        context.Request.Headers.Accept = "text/event-stream";

        await ApiEndpointProxy.ForwardAsync(
            context,
            new StaticHttpClientFactory(client),
            NullLogger<ApiEndpointProxy>.Instance);

        Assert.Equal(new Uri("https://api/ag-ui?trace=on"), forwardedUri);
        Assert.Equal(requestBody, forwardedBody);
        Assert.Equal("text/event-stream", forwardedAccept);
        Assert.Equal("application/json", forwardedContentType);
        Assert.Equal(1, forwardedContentLengthCount);
        Assert.Equal(Encoding.UTF8.GetByteCount(requestBody).ToString(), forwardedContentLength);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.StartsWith("text/event-stream", context.Response.ContentType);
        Assert.Equal(eventStream, await ReadBodyAsync(context));
    }

    [Fact]
    public async Task UnavailableApiReturnsActionableServiceError()
    {
        var handler = new DelegateHandler((_, _) =>
            throw new HttpRequestException("private service-discovery detail"));
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api/"),
            Timeout = Timeout.InfiniteTimeSpan
        };
        var context = CreateContext("/ag-ui", "{}");

        await ApiEndpointProxy.ForwardAsync(
            context,
            new StaticHttpClientFactory(client),
            NullLogger<ApiEndpointProxy>.Instance);

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
        var body = await ReadBodyAsync(context);
        Assert.Contains("assistant service is unavailable", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private service-discovery detail", body);
    }

    private static DefaultHttpContext CreateContext(string path, string body)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = path;
        context.Request.Body = new MemoryStream(bytes);
        context.Request.ContentLength = bytes.Length;
        context.Request.ContentType = "application/json";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    private sealed class StaticHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class DelegateHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            sendAsync(request, cancellationToken);
    }
}
