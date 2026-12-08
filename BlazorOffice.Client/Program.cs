using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Shiny.Blazor.Controls;
using Shiny.Blazor.Controls.Office;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddShinyControls(_ => { });
builder.Services.AddShinyOfficeDocumentStore();

await builder.Build().RunAsync();

namespace BlazorOffice.Client
{
    public sealed class ClientAssemblyMarker
    {
    }
}
