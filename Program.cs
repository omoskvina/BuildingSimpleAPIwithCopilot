using Microsoft.OpenApi.Models;
using UserManagementAPI.Repositories;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
builder.Services.AddTransient<ErrorHandlingMiddleware>();
builder.Services.AddTransient<RequestLoggingMiddleware>();
builder.Services.AddTransient<SimpleApiKeyAuthenticationMiddleware>();

builder.Services.AddResponseCaching();
builder.Services.AddEndpointsApiExplorer();
// Enable Swagger / OpenAPI

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "User Management API",
        Description = "An ASP.NET Core Web API for managing users",
        Contact = new OpenApiContact
        {
            Name = "Your Name",
            Email = "your@email.com"
        }
    });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "User Management API v1");
        c.RoutePrefix = string.Empty; // Swagger at root URL
    });
}

// Middleware pipeline
app.UseMiddleware<ErrorHandlingMiddleware>();         // 1) Central exception handler
app.UseMiddleware<SimpleApiKeyAuthenticationMiddleware>(); // 2) Auth (short-circuit if unauthorized)
app.UseMiddleware<RequestLoggingMiddleware>();        // 3) Log incoming request/response

app.UseHttpsRedirection();
app.UseResponseCaching();
app.UseAuthorization();


app.MapControllers();

app.Run();


