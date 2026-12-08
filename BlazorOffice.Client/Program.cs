using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using AGUI.Client;
using Microsoft.Extensions.AI;
using Shiny.Blazor.Controls;
using Shiny.Blazor.Controls.Office;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = Timeout.InfiniteTimeSpan
});
builder.Services.AddScoped<IChatClient>(services =>
    new AGUIChatClient(new AGUIChatClientOptions(
        services.GetRequiredService<HttpClient>(),
        "ag-ui")));
builder.Services.AddShinyControls(_ => { });
builder.Services.AddShinyOfficeDocumentStore();

await builder.Build().RunAsync();

namespace BlazorOffice.Client
{
    public sealed class ClientAssemblyMarker
    {
    }
}
