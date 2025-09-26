using System.Text.Json.Serialization;
using MassTransit;
using Microsoft.AspNetCore.Http.Json;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;
using MongoDB.Driver.Core.Extensions.DiagnosticSources;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrderTrackingService.Cache;
using OrderTrackingService.Configuration;
using OrderTrackingService.Database;
using OrderTrackingService.Emails;
using OrderTrackingService.ExternalApi.MessageBus;
using OrderTrackingService.ExternalApi.WebApi;
using Refit;
using Serilog;
using StackExchange.Redis;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class HostDiExtensions
{
	private const string ServiceName = "OrderTrackingService";

	public static IServiceCollection AddWebHostInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		services
			.AddMongoDb(configuration)
			.AddRedis(configuration)
			.AddRefit(configuration)
			.AddMessageQueue(configuration)
			.AddHostOpenTelemetry();

		services
			.AddScoped<IEmailService, EmailService>()
			.Decorate<IEmailService, OpenTelemetryEmailService>();

		services
			.AddEndpointsApiExplorer()
			.AddSwaggerGen();

		services.AddOptions<EmailConfiguration>()
			.Bind(configuration.GetSection(nameof(EmailConfiguration)));

		services.AddMediatR(options =>
		{
			options.RegisterServicesFromAssemblyContaining<MongoDbContext>();
		});

		services.Configure<JsonOptions>(opt =>
		{
			opt.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
		});

		return services;
	}

	public static void AddHostLogging(this WebApplicationBuilder builder)
	{
		builder.Host.UseSerilog((context, loggerConfig) => loggerConfig.ReadFrom.Configuration(context.Configuration));
	}

	private static IServiceCollection AddMongoDb(this IServiceCollection services, IConfiguration configuration)
	{
		var mongoConnectionString = configuration.GetConnectionString("MongoDb");
		var mongoClientSettings = MongoClientSettings.FromConnectionString(mongoConnectionString);

		mongoClientSettings.ClusterConfigurator = c => c.Subscribe(
			new DiagnosticsActivityEventSubscriber(
				new InstrumentationOptions
				{
					CaptureCommandText = true
				}));

		var pack = new ConventionPack
		{
			new EnumRepresentationConvention(BsonType.String)
		};

		ConventionRegistry.Register("EnumStringConvention", pack, _ => true);

		services.AddSingleton<IMongoClient>(new MongoClient(mongoClientSettings));
		services.AddSingleton<MongoDbContext>();

		return services;
	}

	private static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration)
	{
		var redisConnectionString = configuration.GetConnectionString("Redis")!;

		services
			.AddSingleton<ICacheService, CacheService>()
			.AddSingleton<IConnectionMultiplexer>(provider =>
			{
				var configurationOptions = ConfigurationOptions.Parse(redisConnectionString);
				configurationOptions.AbortOnConnectFail = false;
				configurationOptions.ConnectRetry = 3;
				configurationOptions.ConnectTimeout = 5000;
				return ConnectionMultiplexer.Connect(configurationOptions);
			})
			.AddStackExchangeRedisCache(options =>
			{
				options.Configuration = redisConnectionString;
			});

		return services;
	}

	private static IServiceCollection AddRefit(this IServiceCollection services, IConfiguration configuration)
	{
		var shippingServiceConfiguration = configuration.GetSection(nameof(ShippingServiceConfiguration)).Get<ShippingServiceConfiguration>()!;

		services.AddRefitClient<IShippingService>()
			.ConfigureHttpClient(c => c.BaseAddress = new Uri(shippingServiceConfiguration.Url));

		return services;
	}

	private static IServiceCollection AddMessageQueue(this IServiceCollection services, IConfiguration configuration)
	{
		var rabbitMqConfiguration = configuration.GetSection(nameof(RabbitMQConfiguration)).Get<RabbitMQConfiguration>()!;

		services.AddMassTransit(busConfig =>
		{
			busConfig.SetKebabCaseEndpointNameFormatter();

			busConfig.AddConsumer<ShipmentCreatedConsumer>()
				.Endpoint(c => c.InstanceId = ServiceName);

			busConfig.AddConsumer<ShipmentStatusUpdatedConsumer>()
				.Endpoint(c => c.InstanceId = ServiceName);

			busConfig.UsingRabbitMq((context, cfg) =>
			{
				cfg.Host(new Uri(rabbitMqConfiguration.Host), h =>
				{
					h.Username(rabbitMqConfiguration.Username);
					h.Password(rabbitMqConfiguration.Password);
				});

				cfg.UseMessageRetry(r => r.Exponential(10, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(5)));

				cfg.ConfigureEndpoints(context);
			});
		});

		return services;
	}

	private static IServiceCollection AddHostOpenTelemetry(this IServiceCollection services)
	{
		services
			.AddOpenTelemetry()
			.ConfigureResource(resource => resource.AddService(ServiceName))
			.WithTracing(tracing =>
			{
				tracing
					.AddAspNetCoreInstrumentation()
					.AddHttpClientInstrumentation()
					.AddRedisInstrumentation()
					.AddSource(MassTransit.Logging.DiagnosticHeaders.DefaultListenerName)
					.AddSource("MongoDB.Driver.Core.Extensions.DiagnosticSources")
					.AddSource("MailKit");

				tracing.AddOtlpExporter();
			});

		return services;
	}
}
