using API_RitehTS.Extensions;
using Infrastructure_RitehTS;
using Infrastructure_RitehTS.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApiWithBearer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DbSeeder.MigrateAndSeedAsync(app.Services);

    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "API_RitehTS v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
