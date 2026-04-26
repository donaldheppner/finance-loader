var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.MapControllers();

// Fall through to the SPA's index.html for client-side routing.
// If the SPA hasn't been built yet, the placeholder in wwwroot/index.html shows next steps.
app.MapFallbackToFile("index.html");

app.Run();
