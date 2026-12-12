using BlazorOffice.Chat;
using BlazorOffice.Client;
using BlazorOffice.Components;
using Microsoft.AspNetCore.Components.Web;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
var apiBaseAddress = builder.Configuration["services:api:http:0"];
if (!Uri.TryCreate(apiBaseAddress, UriKind.Absolute, out var apiEndpoint))
{
    throw new InvalidOperationException(
        "The API service endpoint is missing. Start the Office app through the Aspire AppHost.");
}

builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = apiEndpoint;
    client.Timeout = Timeout.InfiniteTimeSpan;
});

var app = builder.Build();
app.MapDefaultEndpoints();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapPost("/api/chat", ApiEndpointProxy.ForwardAsync);
app.MapPost("/ag-ui", ApiEndpointProxy.ForwardAsync);
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorOffice.Client.ClientAssemblyMarker).Assembly);

app.Run();
