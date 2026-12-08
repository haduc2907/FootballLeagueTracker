using FootballLeagueTracker.Data;

var builder = WebApplication.CreateBuilder(args);

var databasePath = builder.Configuration["Database:Path"] ?? "App_Data/football-league.db";
var store = new CompetitionStore(Path.GetFullPath(databasePath, builder.Environment.ContentRootPath));
store.Initialize(builder.Configuration.GetValue("Database:SeedDemoData", true));
builder.Services.AddSingleton(store);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => TypedResults.Ok(new { status = "ok" }))
    .WithName("GetHealth");

app.Run();
