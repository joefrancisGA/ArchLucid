using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;

using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using SecureNow.Api;

WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    EnvironmentName = Environments.Development
});
builder.Configuration.Sources.Clear();
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Hosting:Role"] = "Api",
    ["ArchLucid:StorageProvider"] = "InMemory",
    ["AgentExecution:Mode"] = "Simulator",
    ["ProductLine:Deployment"] = "Security"
});
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.AddHealthChecks();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IScopeContextProvider, HttpScopeContextProvider>();
SecureNowHostCompileCheck.Compose(builder.Services, builder.Configuration);

WebApplication app;

try
{
    app = builder.Build();
}
catch (AggregateException exception)
{
    Console.Error.WriteLine($"FND-196: DI rejected {exception.InnerExceptions.Count} registrations; no host started.");

    foreach (IGrouping<string, Exception> failure in exception.InnerExceptions
                 .GroupBy(error => error.GetBaseException().Message, StringComparer.Ordinal))
        Console.Error.WriteLine($"{failure.Count(),3} {failure.Key}");

    return 1;
}

await using (app)
{
    app.MapHealthChecks("/health");
    using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(30));
    await app.StartAsync(deadline.Token);

    using HttpClient client = new();
    using HttpResponseMessage response = await client.GetAsync($"{app.Urls.Single()}/health", deadline.Token);
    response.EnsureSuccessStatusCode();
    Console.WriteLine($"FND-196: Three-facade host responded {(int)response.StatusCode} on /health.");
}

return 0;
