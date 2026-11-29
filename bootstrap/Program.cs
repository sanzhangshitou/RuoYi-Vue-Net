// 应用入口（对应 Go 版 main.go + bootstrap / Java 版 RuoYiApplication）。
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNetEnv;
using Microsoft.Extensions.FileProviders;
using RuoYi.Config;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// 1. 配置：config/appsettings*.json -> .env（DotNetEnv，不覆盖已有系统环境变量）-> 系统环境变量
builder.Configuration
    .AddJsonFile(Path.Combine("config", "appsettings.json"), optional: true, reloadOnChange: true)
    .AddJsonFile(Path.Combine("config", $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true);
var envPath = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(envPath))
{
    Env.Load(envPath, Env.NoClobber());
}
AppConfig.Load();
var cfg = AppConfig.Current;

// 2. 日志（对应 zap + lumberjack：控制台 + 按天滚动文件）
var logDir = Path.Combine(builder.Environment.ContentRootPath, cfg.Log.Path);
Directory.CreateDirectory(logDir);
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Is(ParseLevel(cfg.Log.Level))
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logDir, "log-.txt"), rollingInterval: RollingInterval.Day, shared: true)
    .CreateLogger();
builder.Host.UseSerilog();

// 3. 端口（与前端 vite proxy target 保持一致）
builder.WebHost.UseUrls($"http://0.0.0.0:{cfg.Server.Port}");

// 4. MVC + JSON（camelCase，保留 null 字段，与 Java/Go 输出一致）
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o => o.SuppressModelStateInvalidFilter = true);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});
builder.Services.AddOpenApi();

var app = builder.Build();

// 5. 基础设施
Db.Init();
Cache.Init();

// 6. 上传目录 + 静态资源映射（对应 /profile/**）
var profileDir = cfg.Ruoyi.Profile;
Directory.CreateDirectory(profileDir);

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<CorsMiddleware>();
app.UseMiddleware<XssMiddleware>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(profileDir),
    RequestPath = "/profile",
    ServeUnknownFileTypes = true
});
app.UseRouting();
app.UseMiddleware<AuthMiddleware>();
app.UseMiddleware<PermissionMiddleware>();
app.UseMiddleware<RepeatSubmitMiddleware>();
app.UseMiddleware<OperLogMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();

static LogEventLevel ParseLevel(string level) => level.ToLowerInvariant() switch
{
    "debug" => LogEventLevel.Debug,
    "warn" or "warning" => LogEventLevel.Warning,
    "error" => LogEventLevel.Error,
    _ => LogEventLevel.Information
};
