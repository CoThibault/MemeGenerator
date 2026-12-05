using MudBlazor.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MemeGenerator.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddLocalization();
builder.Services.AddMudServices();
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress), Timeout = TimeSpan.FromSeconds(45) });
builder.Services.AddScoped<ITemplateApiClient, TemplateApiClient>();
builder.Services.AddScoped<IStudioBrowser, StudioBrowser>();
builder.Services.AddScoped<IStudioService, StudioService>();
builder.Services.AddScoped<StudioViewModel>();
await builder.Build().RunAsync().ConfigureAwait(false);
