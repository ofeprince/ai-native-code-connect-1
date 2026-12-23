using Backend.Features.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddAuthFeature();

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();

app.Run();
