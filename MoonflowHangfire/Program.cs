
using Hangfire;
using Hangfire.SqlServer;
using MoonflowHangfire.Data;
using MoonflowHangfire.Jobs;
using MoonflowHangfire.Services;
using Serilog;

// Configuracion del Servidor LOG
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Seq("http://localhost:5341")
    //.WriteTo.Console()
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog(); // Conecta serilog al host

// 🔹 Configurar Hangfire con SQL Server
builder.Services.AddHangfire(config =>
{
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
          .UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseSqlServerStorage(builder.Configuration.GetConnectionString("HangfireConnection"), new SqlServerStorageOptions
          {
              CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
              SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
              QueuePollInterval = TimeSpan.FromSeconds(15),
              UseRecommendedIsolationLevel = true,
              DisableGlobalLocks = true
          });
});

// 🔹 Habilitar procesamiento de tareas
builder.Services.AddHangfireServer();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Servicio
builder.Services.AddScoped<ClienteRepository>();
builder.Services.AddScoped<ClienteJob>();
builder.Services.AddScoped<ClienteBatchJob>();

builder.Services.AddScoped<OrdenPagoRepository>();
builder.Services.AddScoped<OrdenPagoJob>();
builder.Services.AddScoped<OrdenPagoBatchJob>();

// Agregado para interacciones
builder.Services.AddScoped<InteraccionRepository>();
builder.Services.AddScoped<InteraccionJob>();
builder.Services.AddScoped<InteraccionesPullService>();



builder.Services.AddHttpClient();
builder.Services.AddSingleton<DbConnectionProvider>();

// HttpClient nombrado para el GET /api/interaction/list
builder.Services.AddHttpClient("moonflow-interactions", client =>
{
    var baseUrl = builder.Configuration["ApiPullInteractions:BaseUrl"] ?? "https://api.moonflow.ai";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(int.Parse(builder.Configuration["ApiPullInteractions:TimeoutSeconds"] ?? "60"));
    client.DefaultRequestHeaders.Add("Accept", "application/json");

    var header = builder.Configuration["ApiPullInteractions:AuthHeaderName"] ?? "moonflow-authorization";
    var apiKey = builder.Configuration["ApiPullInteractions:ApiKey"];
    if (!string.IsNullOrWhiteSpace(apiKey))
        client.DefaultRequestHeaders.Add(header, apiKey);
});
// ========= <<< Interacciones (nuevo) =========

var app = builder.Build();

// 🔹 Programar jobs recurrentes después de construir la app

using (var scope = app.Services.CreateScope())
{
    var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    var peruTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
    
    // 1) ClienteBatchJob 01:02 a. m.
    recurringJobs.AddOrUpdate<ClienteBatchJob>(
        "enviar-clientes-0102",
        job => job.EnviarClientesBatchAsync(),
        "2 1 * * *",
        peruTimeZone
    );

    // 2) ClienteBatchJob 11:30 a. m.
    recurringJobs.AddOrUpdate<ClienteBatchJob>(
        "enviar-clientes-1130",
        job => job.EnviarClientesBatchAsync(),
        "30 11 * * *",
        peruTimeZone
    );

    // 3) ClienteBatchJob 15:00 (3:00 p. m.)
    recurringJobs.AddOrUpdate<ClienteBatchJob>(
        "enviar-clientes-1500",
        job => job.EnviarClientesBatchAsync(),
        "0 15 * * *",
        peruTimeZone
    );

    // 1)  OrdenPagoBatchJob : 01:30
    recurringJobs.AddOrUpdate<OrdenPagoBatchJob>(
        "enviar-pagos-0130",
        job => job.EnviarOrdenPagosBatchAsync(),
        "30 01 * * *",
        peruTimeZone
    );

    // 2)  OrdenPagoBatchJob  12:00 (mediodía)
    recurringJobs.AddOrUpdate<OrdenPagoBatchJob>(
        "enviar-pagos-1200",
        job => job.EnviarOrdenPagosBatchAsync(),
        "0 12 * * *",
        peruTimeZone
    );

    // 3)  OrdenPagoBatchJob 15:30 (3:30 p. m.)
    recurringJobs.AddOrUpdate<OrdenPagoBatchJob>(
        "enviar-pagos-1530",
        job => job.EnviarOrdenPagosBatchAsync(),
        "30 15 * * *",
        peruTimeZone
    );

    // 4)  OrdenPagoBatchJob 13:50 (1:50 p. m.)
    recurringJobs.AddOrUpdate<OrdenPagoBatchJob>(
        "enviar-pagos-1350",
        job => job.EnviarOrdenPagosBatchAsync(),
        "50 13 * * *",
        peruTimeZone
    );

    // >>> Interacciones (nuevo)
    // Cron por defecto: cada 15 minutos; cámbialo si lo quieres diario a una hora fija.
    var cronInteracciones = builder.Configuration["PullInteractionsJob:Cron"] ?? "0 */3 * * *";
    recurringJobs.AddOrUpdate<InteraccionJob>(
        "pe_mflow-interacciones-pull",
        job => job.SincronizarAsync(),
        cronInteracciones,
        peruTimeZone
    );
    // <<< Interacciones (nuevo)
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

// Monitoreo
app.UseHangfireDashboard();

// 🔹 Job a Ejecutar

//BackgroundJob.Enqueue<ClienteJob>(job => job.EnviarClientesAsync());

//BackgroundJob.Enqueue<ClienteBatchJob>(job => job.EnviarClientesBatchAsync());

//BackgroundJob.Enqueue<OrdenPagoJob>(job => job.EnviarPagosAsync());

//BackgroundJob.Enqueue<OrdenPagoBatchJob>(job => job.EnviarOrdenPagosBatchAsync());




app.MapControllers();

app.Run();

Log.CloseAndFlush();

