using Horoscopo.Api.Middleware;
using Horoscopo.Application.Commands;
using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Queries;
using Horoscopo.Domain.Common;
using Horoscopo.Infrastructure;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure: EF Core, Identity, JWT, repos, HTTP client, cache
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<IDispatcher, ServiceLocatorDispatcher>();
builder.Services.AddScoped<IHandler<RegisterUserCommand, Result<UserDto>>, RegisterUserCommandHandler>();
builder.Services.AddScoped<IHandler<LoginCommand, Result<TokenDto>>, LoginCommandHandler>();
builder.Services.AddScoped<IHandler<UpdateProfileCommand, Result<UserDto>>, UpdateProfileCommandHandler>();
builder.Services.AddScoped<IHandler<GetDashboardQuery, Result<DashboardDto>>, GetDashboardQueryHandler>();
builder.Services.AddScoped<IHandler<GetProfileQuery, Result<UserDto>>, GetProfileQueryHandler>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Horoscopo API", Version = "v1" });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter: Bearer {token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    };
    options.AddSecurityDefinition("Bearer", bearerScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// CORS: allow Angular dev server
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Horoscopo API v1"));
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposed for WebApplicationFactory in integration tests
public partial class Program { }
