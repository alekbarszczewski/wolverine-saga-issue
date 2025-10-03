using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.Core.Reflection;
using JasperFx.Events;
using JasperFx.Events.Daemon;
using Marten;
using Marten.Exceptions;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using Weasel.Core;
using WebApplication1;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Marten;
using Wolverine.RDBMS;

var builder = WebApplication.CreateBuilder(args);

builder.Services.CritterStackDefaults(x =>
{
    x.Production.GeneratedCodeMode = TypeLoadMode.Static;
    x.Production.ResourceAutoCreate = AutoCreate.All;
    x.Production.AssertAllPreGeneratedTypesExist = true;

    if (Environment.GetEnvironmentVariable("FORCE_STATIC_MODE") == "1")
    {
        x.Development.GeneratedCodeMode = TypeLoadMode.Static;
        x.Development.ResourceAutoCreate = AutoCreate.All;
        x.Development.AssertAllPreGeneratedTypesExist = true;
    }
    else
    {
        x.Development.GeneratedCodeMode = TypeLoadMode.Dynamic;
        x.Development.ResourceAutoCreate = AutoCreate.All;
    }
});

builder.Services.AddMarten(opts =>
{
    opts.Events.StreamIdentity = StreamIdentity.AsString;
    opts.Connection("Host=localhost;Database=critter_test;Password=critter_test;User ID=critter_test;Port=5552");
    opts.UseSystemTextJsonForSerialization(enumStorage: EnumStorage.AsString);
    // opts.UseNodaTime();
    opts.Events.AppendMode = EventAppendMode.Rich;
    opts.Events.UseIdentityMapForAggregates = true;
    opts.Events.UseOptimizedProjectionRebuilds = false; // Do not turn this on, see marten docs

    opts.DatabaseSchemaName = "public";
    opts.Events.DatabaseSchemaName = "events";
            
    opts.DisableNpgsqlLogging = true;
    
    opts.AutoRegister(cfg => cfg.Assembly(typeof(Program).Assembly));
})
.AddAsyncDaemon(DaemonMode.HotCold)
.IntegrateWithWolverine(m =>
{
    m.UseWolverineManagedEventSubscriptionDistribution = true;
    m.TransportSchemaName = "wolverine";
    m.MessageStorageSchemaName = "wolverine";
})
.UseLightweightSessions();

builder.UseWolverine(opts =>
{
    opts.ServiceName = "web";
    opts.Policies.AutoApplyTransactions();
    opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
    opts.Policies.LogMessageStarting(LogLevel.Information);
    opts.Policies.MessageExecutionLogLevel(LogLevel.Debug);
    opts.Policies.MessageSuccessLogLevel(LogLevel.Information);
    opts.UseSystemTextJsonForSerialization(x => { x.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb); });
    opts.Policies.UseDurableLocalQueues();
    opts.Policies.OnException<ConcurrencyException>().Requeue(3);
    opts.Policies.OnException<ExistingStreamIdCollisionException>().RetryOnce();
    opts.Discovery.IncludeAssembly(typeof(Program).Assembly);
    opts.CodeGeneration.ReferenceAssembly(typeof(Program).Assembly);
    opts.AddSagaType<MySaga>();
});

var app = builder.Build();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<IMessageBus>().PublishAsync(new StartSaga());
});

app.MapGet("/", () => "Hello World!");

return await app.RunJasperFxCommands(args);