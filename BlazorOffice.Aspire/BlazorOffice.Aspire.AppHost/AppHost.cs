var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject(
        "api",
        Path.Combine("..", "..", "BlazorOffice.Api", "BlazorOffice.Api.csproj"))
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithHttpEndpoint(port: 5101)
    .WithHttpHealthCheck("/health");

builder.AddDotnetProject(
        "office",
        Path.Combine("..", "..", "BlazorOffice", "BlazorOffice.csproj"))
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithHttpEndpoint(port: 5274)
    .WithHttpsEndpoint(port: 7100)
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

builder.Build().Run();
