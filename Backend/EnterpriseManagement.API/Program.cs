using EnterpriseManagement.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPersistenceServices(builder.Configuration);

var app = builder.Build();

app.UseHttpsRedirection();

app.MapGet("/", () => "EnterpriseManagement API — Step 1 Scaffolding Initialized");

app.Run();
