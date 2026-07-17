using Banking.Application.Common.Interfaces;
using Banking.Infrastructure.Auth;
using Banking.Infrastructure.Caching;
using Banking.Infrastructure.Messaging;
using Banking.Infrastructure.Mongo;
using Banking.Infrastructure.Persistence;
using Banking.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using StackExchange.Redis;

namespace Banking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // MSSQL (write database)
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("SqlServer")));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // MongoDB (customer profile documents)
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        var mongo = configuration.GetSection(MongoSettings.SectionName).Get<MongoSettings>() ?? new MongoSettings();
        services.AddSingleton<IMongoClient>(new MongoClient(mongo.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(mongo.Database));
        services.AddScoped<ICustomerProfileRepository, CustomerProfileRepository>();

        // Redis (query cache)
        var redisConnectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));
        services.AddSingleton<ICacheService, RedisCacheService>();

        // Kafka (integration events)
        var kafka = configuration.GetSection(KafkaSettings.SectionName).Get<KafkaSettings>() ?? new KafkaSettings();
        services.AddSingleton(kafka);
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        // ClickHouse (read database, fed by Debezium CDC)
        var clickHouse = configuration.GetSection(ClickHouseSettings.SectionName).Get<ClickHouseSettings>()
                         ?? new ClickHouseSettings();
        services.AddSingleton(clickHouse);
        services.AddScoped<IReportReader, ClickHouseReportReader>();

        // Auth
        var jwt = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        services.AddSingleton(jwt);
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        return services;
    }
}
