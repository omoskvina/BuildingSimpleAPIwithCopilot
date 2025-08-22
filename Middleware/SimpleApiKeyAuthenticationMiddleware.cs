using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware;

public class SimpleApiKeyAuthenticationMiddleware : IMiddleware
{
    private readonly ILogger<SimpleApiKeyAuthenticationMiddleware> _logger;
    private readonly string? _validApiKey;

    public SimpleApiKeyAuthenticationMiddleware(ILogger<SimpleApiKeyAuthenticationMiddleware> logger, IConfiguration configuration)
    {
        _logger = logger;
        // read configured key
        _validApiKey = configuration["ApiKeySettings:Key"];
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // If no key is configured, allow through (useful for local dev).
        if (string.IsNullOrEmpty(_validApiKey))
        {
            _logger.LogWarning("No API key configured -- authentication middleware allowing requests (development mode).");
            await next(context);
            return;
        }

        var hasHeaderKey = context.Request.Headers.TryGetValue("X-Api-Key", out var headerKey);
        var hasAuthBearer = context.Request.Headers.TryGetValue("Authorization", out var authHeader);

        string? provided = null;
        if (hasHeaderKey)
            provided = headerKey.ToString();
        else if (hasAuthBearer && authHeader.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            provided = authHeader.ToString().Substring("Bearer ".Length).Trim();

        if (string.IsNullOrEmpty(provided) || !string.Equals(provided, _validApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("Unauthorized request to {Path}. Missing or invalid API key.", context.Request.Path);

            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;

            var problem = new
            {
                type = "about:blank",
                title = "Unauthorized",
                status = context.Response.StatusCode,
                detail = "Missing or invalid API key."
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
            return;
        }

        // Optionally: set a simple identity so controllers can inspect User.Identity.Name
        var claims = new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "ApiKeyUser") };
        var identity = new System.Security.Claims.ClaimsIdentity(claims, "ApiKey");
        context.User = new System.Security.Claims.ClaimsPrincipal(identity);

        await next(context);
    }
}
