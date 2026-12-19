using Frontend.Features.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options => options.RootDirectory = "/Features");
builder.Services.AddAuthFeature();

var app = builder.Build();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
