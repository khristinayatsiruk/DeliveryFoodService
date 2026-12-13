using System.Globalization;
using System.Text.Json.Serialization;
using FoodDelivery.Api.Extensions;
using FoodDelivery.Api.Hubs;
using FoodDelivery.Api.Workers;
using FoodDelivery.Api.Infrastructure;
using FoodDelivery.Api.Services;
using FoodDelivery.Application;
using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Infrastructure;
using FoodDelivery.Infrastructure.Persistence;
using Microsoft.AspNetCore.SignalR;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
builder.Services.AddSingleton<INotifier, SignalRNotifier>();
builder.Services.AddHostedService<DeliverySimulationWorker>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSwaggerWithJwt();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<FoodDeliveryDbContext>("database");
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.ApplyMigrationsAsync();
}

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationsHub>(NotificationsHub.Path);
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
