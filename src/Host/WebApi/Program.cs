using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Pipelines;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Infrastructure;
using BuildingBlocks.Infrastructure.Outbox;
using Hangfire;
using Hangfire.PostgreSql;
using MediatR;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Modules.Catalog;
using Modules.Identity;
using Modules.Identity.Features;
using Modules.ProgressPayment.Contracts;
using Modules.ProgressPayment.Infrastructure;
using Modules.Projects;
using Modules.Takeoff;
using Modules.Takeoff.Contracts;
using Modules.Tender;
using Modules.Tender.Contracts;
using Serilog;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using WebApi.Contracts;
using WebApi.Demo;
using WebApi.Filters;
using WebApi.Hubs;
using WebApi.Middleware;
using WebApi.Resources;
using WebApi.Services;
using WebApi.Startup;

// Serilog'un kendi iç hatalarını (ör. bir sink bağlanamıyorsa) stderr'e yazdır; aksi halde sessizce loglamayı bırakabilir.
Serilog.Debugging.SelfLog.Enable(msg => Console.Error.WriteLine($"[Serilog SelfLog] {msg}"));

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    var configuration = builder.Configuration;
    var hangfireEnabled = configuration.GetValue("Hangfire:Enabled", true);

    // preserveStaticLogger: entegrasyon testleri aynı süreçte birden fazla host açar.
    builder.Host.UseSerilog((context, services, logger) => logger
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        // Canlı karşılaştırma isteği binlerce eleman taşır; loga ilk birkaçı yazılır.
        .Destructure.ToMaximumCollectionCount(20), preserveStaticLogger: true);

    // --- MODÜLLER ---
    builder.Services.AddBuildingBlocks();
    builder.Services.AddIdentityModule(configuration);
    builder.Services.AddProjectsModule(configuration);
    builder.Services.AddCatalogModule(configuration);
    builder.Services.AddProgressPaymentModule(configuration);
    builder.Services.AddTakeoffModule(configuration);
    builder.Services.AddTenderModule(configuration);
    builder.Services.AddSingleton(new IntegrationEventRegistry(
        typeof(PaymentApprovedIntegrationEvent).Assembly, typeof(TakeoffRevisionApprovedIntegrationEvent).Assembly,
        typeof(TenderPricedIntegrationEvent).Assembly));

    builder.Services.AddMediatR(mediatr =>
    {
        mediatr.RegisterServicesFromAssemblies(
            typeof(Program).Assembly,
            typeof(ProjectsModule).Assembly,
            typeof(CatalogModule).Assembly,
            typeof(TakeoffModule).Assembly,
            typeof(TenderModule).Assembly,
            ProgressPaymentModule.ApplicationAssembly);
        mediatr.AddOpenBehavior(typeof(PerformanceLoggingPipelineBehaviour<,>));
        mediatr.AddOpenBehavior(typeof(CachingPipelineBehaviour<,>));
        mediatr.AddOpenBehavior(typeof(ValidationPipelineBehaviour<,>));
        mediatr.AddOpenBehavior(typeof(Modules.ProgressPayment.Application.Pipelines.TransactionPipelineBehaviour<,>));
    });

    builder.Services.AddDistributedMemoryCache();
    builder.Services.AddSignalR();
    builder.Services.AddScoped<INotificationService, SignalRNotificationService>();
    builder.Services.AddSingleton<VadeBildirimi>();

    // --- ARKA PLAN İŞLERİ ---
    if (hangfireEnabled)
    {
        builder.Services.AddHangfire(hangfire => hangfire
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(c => c.UseNpgsqlConnection(configuration.GetConnectionString("HangfireConnection"))));
        builder.Services.AddHangfireServer();
        builder.Services.AddScoped(typeof(OutboxJob<>));
    }

    builder.Services.Configure<DemoOptions>(configuration.GetSection(DemoOptions.Section));
    builder.Services.AddScoped<DemoDataSeeder>();
    builder.Services.AddScoped<DemoChain>();
    DemoGeometry.Decorate(builder.Services);

    // --- DİL ---
    // ResourcesPath VERİLMEMELİ: SharedResource zaten WebApi.Resources ad alanında; verilirse hiçbir çeviri bulunamaz.
    builder.Services.AddLocalization();
    var supportedCultures = new[] { new CultureInfo("tr"), new CultureInfo("en") };
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        options.DefaultRequestCulture = new RequestCulture("tr");
        options.SupportedCultures = supportedCultures;
        options.SupportedUICultures = supportedCultures;
    });

    // --- OTURUM ---
    // API yönlendirme değil JSON hata döner; istemci tek bir hata sözleşmesiyle çalışır.
    builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
    {
        options.Events.OnRedirectToLogin = context => WriteErrorAsync(context.HttpContext, HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => WriteErrorAsync(context.HttpContext, HttpStatusCode.Forbidden, ErrorCodes.Forbidden);
    });

    // Çerezleri şifreleyen anahtarlar container dışında tutulmalı; yoksa her dağıtımda herkesin oturumu düşer.
    var dataProtection = builder.Services.AddDataProtection().SetApplicationName("HakedisTakip");
    if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

    builder.Services.AddRateLimiter(options =>
    {
        var permitLimit = configuration.GetValue("Identity:AuthRequestsPerMinute", 10);
        options.AddPolicy(AuthController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1) }));
        options.OnRejected = async (context, _) =>
            await WriteErrorAsync(context.HttpContext, HttpStatusCode.TooManyRequests, ErrorCodes.TooManyRequests);
    });

    // Ters vekil (Caddy) TLS'i sonlandırır; gerçek istemci IP'si ve şeması başlıklardan okunur. Uygulama portu dışarı
    // açılmadığı ve tek erişim yolu vekil olduğu için ağ kısıtı kaldırılır; bu ayar yalnız vekil arkasında açılmalıdır.
    var behindProxy = configuration.GetValue<bool>("ReverseProxy:Enabled");
    if (behindProxy)
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

    builder.Services.AddControllers()
        .AddApplicationPart(typeof(IdentityModule).Assembly)
        .AddApplicationPart(typeof(ProjectsModule).Assembly)
        .AddApplicationPart(typeof(CatalogModule).Assembly)
        .AddApplicationPart(typeof(ProgressPaymentModule).Assembly)
        .AddApplicationPart(typeof(TakeoffModule).Assembly)
        .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
        options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo { Title = "HakedisTakip API", Version = "v1" }));
    builder.Services.AddHealthChecks();

    builder.Services.AddTransient<CorrelationIdMiddleware>();
    builder.Services.AddTransient<GlobalExceptionHandlingMiddleware>();

    var app = builder.Build();

    if (configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        await DatabaseMigrator.MigrateAsync(app.Services);
        await DemoDataSeeder.InitializeAsync(app.Services);
    }

    if (behindProxy)
        app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // Üretimde derlenmiş React arayüzü aynı uygulamadan (wwwroot) sunulur.
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.UseRouting();

    // En dışta: her isteğin bir correlation id'si olsun, loglara ve hata yanıtlarına eklensin.
    app.UseMiddleware<CorrelationIdMiddleware>();
    // Hata yakalayıcının dışında: loga istemcinin gördüğü durum kodu yazılır.
    app.UseSerilogRequestLogging();
    // Dil, hata yakalayıcıdan ÖNCE belirlenmeli: aksi halde hata mesajları her zaman varsayılan dilde döner.
    app.UseRequestLocalization();
    app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
    app.UseAuthentication();
    app.UseRateLimiter();
    app.UseAuthorization();

    app.MapHealthChecks("/health").AllowAnonymous();
    app.MapControllers();
    app.MapHub<NotificationHub>("/notification-hub");

    if (hangfireEnabled)
    {
        if (app.Environment.IsDevelopment())
            app.MapHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [new HangfireAuthorizationFilter()] });
        BackgroundJobs.Schedule(app.Services);
    }

    // Bilinmeyen /api adresleri arayüzü değil 404 döndürür; kalan her yol React yönlendiricisine gider.
    app.Map("/api/{**path}", () => Results.NotFound()).AllowAnonymous();
    app.MapFallbackToFile("index.html").AllowAnonymous();

    app.Run();
}
// HostAbortedException: 'dotnet ef' gibi araçlar host'u bilerek durdurur; gerçek bir hata değildir.
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    throw; // container'ın hatalı çıkış koduyla kapanıp yeniden başlaması için
}
finally
{
    Log.CloseAndFlush();
}

static Task WriteErrorAsync(HttpContext httpContext, HttpStatusCode statusCode, string errorCode)
{
    var localizer = httpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
    var traceId = httpContext.Items[CorrelationIdMiddleware.HttpContextItemKey]?.ToString() ?? httpContext.TraceIdentifier;
    var response = new ErrorResponse(false, errorCode, localizer[errorCode].Value, traceId, (int)statusCode);

    httpContext.Response.StatusCode = (int)statusCode;
    return httpContext.Response.WriteAsJsonAsync(response, JsonSerializerOptions.Web);
}

public partial class Program;
