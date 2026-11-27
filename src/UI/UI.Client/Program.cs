using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using UI.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5264";
builder.Services.AddConcertTicketingClientServices(apiBaseUrl);

await builder.Build().RunAsync();
