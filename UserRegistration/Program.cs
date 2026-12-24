using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using StackExchange.Redis;
using System.Text;
using UserRegistration.Hubs;
using UserRegistration.Messaging;
using UserRegistration.Models;
using UserRegistration.Services;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["JWTKey"]
    ?? throw new InvalidOperationException("JWTKey is not configured");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("JWTKey must be at least 32 bytes for HMAC-SHA256");

var redisConnection = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("ConnectionStrings:Redis is not configured");

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

const string corsPolicy = "client";

builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicy, policy =>
    {
        if (allowedOrigins.Length == 0)
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        else
            policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader().AllowCredentials();
    });
});

builder.Services.Configure<DatabaseSetting>(builder.Configuration.GetSection("UserReg"));

builder.Services.AddSingleton<IMongoClient>(provider =>
    new MongoClient(provider.GetRequiredService<IOptions<DatabaseSetting>>().Value.ConnectionString));

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConnection));

builder.Services.AddSingleton<UserService>();
builder.Services.AddSingleton<MessageService>();
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<UnreadService>();
builder.Services.AddSingleton<RabbitConnection>();
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddHostedService<MongoIndexInitializer>();
builder.Services.AddHostedService<PresenceStartupCleanup>();
builder.Services.AddHostedService<UnreadCountConsumer>();
builder.Services.AddControllers();
builder.Services.AddSingleton<ConversationService>();
builder.Services.Configure<StorageSetting>(builder.Configuration.GetSection("Storage"));
builder.Services.AddSingleton<StorageService>();
builder.Services.AddHostedService<StorageInitializer>();


builder.Services
    .AddSignalR()
    .AddStackExchangeRedis(redisConnection, options =>
    {
        options.Configuration.ChannelPrefix = RedisChannel.Literal("chat");
    });

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var forwarded = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};

forwarded.KnownIPNetworks.Clear();
forwarded.KnownProxies.Clear();

var app = builder.Build();

app.UseForwardedHeaders(forwarded);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors(corsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapFallbackToFile("index.html");

app.Run();