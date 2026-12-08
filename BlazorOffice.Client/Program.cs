using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Shiny.Blazor.Controls;
using Shiny.Blazor.Controls.Office;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddShinyControls(_ => { });
builder.Services.AddShinyOfficeDocumentStore();

await builder.Build().RunAsync();

namespace BlazorOffice.Client
{
    public sealed class ClientAssemblyMarker
    {
    }
}
