#r "nuget: Npgsql, 8.0.3"

using Npgsql;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Linq;

var scriptArgs = Environment.GetCommandLineArgs();
Runner.RunAsync(scriptArgs).GetAwaiter().GetResult();

static class Runner
{
    public static async Task RunAsync(string[] args)
    {
        var options = SeedOptions.Parse(args);
        Console.WriteLine($"[SeedScript] Using connection: {options.ConnectionString}\n");

        var dataset = SeedDataset.Build();

        await using var connection = new NpgsqlConnection(options.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await ResetDatabaseAsync(connection, transaction);
        await UpsertAdminsAsync(connection, transaction, dataset.Admins);
        await UpsertClientsAsync(connection, transaction, dataset.Clients);

        foreach (var eventSeed in dataset.Events)
        {
            var eventId = await UpsertEventAsync(connection, transaction, eventSeed);

            foreach (var standSeed in eventSeed.Stands)
            {
                var standId = await UpsertStandAsync(connection, transaction, eventId, standSeed);
                await UpsertProductsAsync(connection, transaction, standId, standSeed.Products);
            }
        }

        await transaction.CommitAsync();
        Console.WriteLine("[SeedScript] Done.");
    }

    private static async Task UpsertClientsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IReadOnlyCollection<ClientSeed> clients)
    {
        foreach (var client in clients)
        {
            const string selectSql = @"select ""Id"" from clients where ""Email"" = @email limit 1";
            await using var select = new NpgsqlCommand(selectSql, connection, transaction);
            select.Parameters.AddWithValue("email", client.Email);
            var existingObj = await select.ExecuteScalarAsync();

            if (existingObj is Guid existingId)
            {
                const string updateSql = @"update clients set
                    ""Name"" = @name,
                    ""Password"" = @password,
                    ""Age"" = @age
                    where ""Id"" = @id";

                await using var update = new NpgsqlCommand(updateSql, connection, transaction);
                AddClientParameters(update, client, existingId);
                await update.ExecuteNonQueryAsync();
                Console.WriteLine($"[SeedScript] Client '{client.Email}' updated.");
                continue;
            }

            var newId = Guid.NewGuid();
            const string insertSql = @"insert into clients
                (""Id"", ""Name"", ""Email"", ""Password"", ""Age"")
                values (@id, @name, @email, @password, @age)";

            await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
            AddClientParameters(insert, client, newId);
            await insert.ExecuteNonQueryAsync();
            Console.WriteLine($"[SeedScript] Client '{client.Email}' created.");
        }
    }

    private static async Task UpsertAdminsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IReadOnlyCollection<AdminSeed> admins)
    {
        foreach (var admin in admins)
        {
            const string selectSql = @"select ""Id"" from admins where ""Email"" = @email limit 1";
            await using var select = new NpgsqlCommand(selectSql, connection, transaction);
            select.Parameters.AddWithValue("email", admin.Email);
            var existingObj = await select.ExecuteScalarAsync();

            if (existingObj is Guid existingId)
            {
                const string updateSql = @"update admins set
                    ""Name"" = @name,
                    ""Password"" = @password,
                    ""Role"" = @role
                    where ""Id"" = @id";

                await using var update = new NpgsqlCommand(updateSql, connection, transaction);
                AddAdminParameters(update, admin, existingId);
                await update.ExecuteNonQueryAsync();
                Console.WriteLine($"[SeedScript] Admin '{admin.Email}' updated.");
                continue;
            }

            var newId = Guid.NewGuid();
            const string insertSql = @"insert into admins
                (""Id"", ""Name"", ""Email"", ""Password"", ""Role"")
                values (@id, @name, @email, @password, @role)";

            await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
            AddAdminParameters(insert, admin, newId);
            await insert.ExecuteNonQueryAsync();
            Console.WriteLine($"[SeedScript] Admin '{admin.Email}' created.");
        }
    }

    private static async Task ResetDatabaseAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        const string sql = @"truncate table
            order_items,
            payments,
            ratings,
            feed_posts,
            orders,
            products,
            stands,
            events,
            clients,
            admins,
            tickets,
            refresh_tokens
            restart identity cascade";

        await using var cmd = new NpgsqlCommand(sql, connection, transaction);
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine("[SeedScript] Existing data cleared (tables truncated).");
    }

    private static async Task<Guid> UpsertEventAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, EventSeed seed)
    {
        const string selectSql = @"select ""Id"" from events where ""Email"" = @email limit 1";
        await using var select = new NpgsqlCommand(selectSql, connection, transaction);
        select.Parameters.AddWithValue("email", seed.Email);
        var existingObj = await select.ExecuteScalarAsync();

        if (existingObj is Guid existingId)
        {
            const string updateSql = @"update events set
                ""Name"" = @name,
                ""VenueName"" = @venue_name,
                ""Password"" = @password,
                ""StartAt"" = @start_at,
                ""EndAt"" = @end_at,
                center_lat = @center_lat,
                center_lng = @center_lng,
                radius_meters = @radius_meters
                where ""Id"" = @id";

            await using var update = new NpgsqlCommand(updateSql, connection, transaction);
            AddEventParameters(update, seed, existingId);
            await update.ExecuteNonQueryAsync();
            Console.WriteLine($"[SeedScript] Event '{seed.Name}' updated.");
            return existingId;
        }

        var newId = Guid.NewGuid();
        const string insertSql = @"insert into events
            (""Id"", ""Name"", ""VenueName"", ""Email"", ""Password"", ""StartAt"", ""EndAt"", center_lat, center_lng, radius_meters)
            values (@id, @name, @venue_name, @email, @password, @start_at, @end_at, @center_lat, @center_lng, @radius_meters)";

        await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
        AddEventParameters(insert, seed, newId);
        await insert.ExecuteNonQueryAsync();
        Console.WriteLine($"[SeedScript] Event '{seed.Name}' created.");
        return newId;
    }

    private static async Task<Guid> UpsertStandAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid eventId, StandSeed seed)
    {
        const string selectSql = @"select ""Id"" from stands where ""EventId"" = @event_id and ""Email"" = @email limit 1";
        await using var select = new NpgsqlCommand(selectSql, connection, transaction);
        select.Parameters.AddWithValue("event_id", eventId);
        select.Parameters.AddWithValue("email", seed.Email);
        var existingObj = await select.ExecuteScalarAsync();

        if (existingObj is Guid existingId)
        {
            const string updateSql = @"update stands set
                ""Name"" = @name,
                ""Password"" = @password,
                ""Status"" = @status,
                ""Type"" = @type,
                ""AverageDeliveryTime"" = @average_delivery_time,
                location_lat = @location_lat,
                location_lng = @location_lng
                where ""Id"" = @id";

            await using var update = new NpgsqlCommand(updateSql, connection, transaction);
            AddStandParameters(update, eventId, seed, existingId);
            await update.ExecuteNonQueryAsync();
            Console.WriteLine($"[SeedScript] Stand '{seed.Name}' updated.");
            return existingId;
        }

        var newId = Guid.NewGuid();
        const string insertSql = @"insert into stands
            (""Id"", ""Name"", ""Email"", ""Password"", ""Status"", ""Type"", ""AverageDeliveryTime"", location_lat, location_lng, ""EventId"")
            values (@id, @name, @email, @password, @status, @type, @average_delivery_time, @location_lat, @location_lng, @event_id)";

        await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
        AddStandParameters(insert, eventId, seed, newId);
        await insert.ExecuteNonQueryAsync();
        Console.WriteLine($"[SeedScript] Stand '{seed.Name}' created.");
        return newId;
    }

    private static async Task UpsertProductsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid standId, IReadOnlyCollection<ProductSeed> products)
    {
        foreach (var product in products)
        {
            const string selectSql = @"select ""Id"" from products where ""StandId"" = @stand_id and ""Name"" = @name limit 1";
            await using var select = new NpgsqlCommand(selectSql, connection, transaction);
            select.Parameters.AddWithValue("stand_id", standId);
            select.Parameters.AddWithValue("name", product.Name);
            var existingObj = await select.ExecuteScalarAsync();

            if (existingObj is Guid existingId)
            {
                const string updateSql = @"update products set
                    ""Description"" = @description,
                    ""Price"" = @price,
                    ""IsActive"" = true,
                    ""ProductType"" = @product_type
                    where ""Id"" = @id";

                await using var update = new NpgsqlCommand(updateSql, connection, transaction);
                AddProductParameters(update, standId, product, existingId);
                await update.ExecuteNonQueryAsync();
                Console.WriteLine($"[SeedScript] Product '{product.Name}' updated.");
                continue;
            }

            var newId = Guid.NewGuid();
            const string insertSql = @"insert into products
                (""Id"", ""Name"", ""Description"", ""Price"", ""IsActive"", ""ProductType"", ""StandId"")
                values (@id, @name, @description, @price, true, @product_type, @stand_id)";

            await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
            AddProductParameters(insert, standId, product, newId);
            await insert.ExecuteNonQueryAsync();
            Console.WriteLine($"[SeedScript] Product '{product.Name}' created.");
        }
    }

    private static void AddEventParameters(NpgsqlCommand cmd, EventSeed seed, Guid id)
    {
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("name", seed.Name);
        cmd.Parameters.AddWithValue("venue_name", seed.VenueName);
        cmd.Parameters.AddWithValue("email", seed.Email);
        cmd.Parameters.AddWithValue("password", Hash(seed.PlainPassword));
        cmd.Parameters.AddWithValue("start_at", seed.StartAt);
        cmd.Parameters.AddWithValue("end_at", seed.EndAt);
        cmd.Parameters.AddWithValue("center_lat", seed.CenterLat);
        cmd.Parameters.AddWithValue("center_lng", seed.CenterLng);
        cmd.Parameters.AddWithValue("radius_meters", seed.RadiusMeters);
    }

    private static void AddStandParameters(NpgsqlCommand cmd, Guid eventId, StandSeed seed, Guid id)
    {
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("event_id", eventId);
        cmd.Parameters.AddWithValue("name", seed.Name);
        cmd.Parameters.AddWithValue("email", seed.Email);
        cmd.Parameters.AddWithValue("password", Hash(seed.PlainPassword));
        cmd.Parameters.AddWithValue("status", seed.Status.ToString());
        cmd.Parameters.AddWithValue("type", seed.Type.ToString());
        var avgValue = seed.AverageDeliveryTime.HasValue
            ? (object)seed.AverageDeliveryTime.Value
            : DBNull.Value;
        cmd.Parameters.AddWithValue("average_delivery_time", avgValue);
        cmd.Parameters.AddWithValue("location_lat", seed.Lat);
        cmd.Parameters.AddWithValue("location_lng", seed.Lng);
    }

    private static void AddProductParameters(NpgsqlCommand cmd, Guid standId, ProductSeed seed, Guid id)
    {
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("stand_id", standId);
        cmd.Parameters.AddWithValue("name", seed.Name);
        cmd.Parameters.AddWithValue("description", seed.Description);
        cmd.Parameters.AddWithValue("price", seed.Price);
        cmd.Parameters.AddWithValue("product_type", seed.ProductType.ToString());
    }

    private static void AddAdminParameters(NpgsqlCommand cmd, AdminSeed seed, Guid id)
    {
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("name", seed.Name);
        cmd.Parameters.AddWithValue("email", seed.Email);
        cmd.Parameters.AddWithValue("password", Hash(seed.PlainPassword));
        cmd.Parameters.AddWithValue("role", seed.Role);
    }

    private static void AddClientParameters(NpgsqlCommand cmd, ClientSeed seed, Guid id)
    {
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("name", seed.Name);
        cmd.Parameters.AddWithValue("email", seed.Email);
        cmd.Parameters.AddWithValue("password", Hash(seed.PlainPassword));
        cmd.Parameters.AddWithValue("age", seed.Age);
    }

    private static string Hash(string plain)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(plain));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

sealed class SeedOptions
{
    private const string DefaultConnection = "Host=localhost;Port=5432;Database=LDS;Username=postgres;Password=Your_strong_password123";

    public string ConnectionString { get; }

    private SeedOptions(string connectionString)
    {
        ConnectionString = connectionString;
    }

    public static SeedOptions Parse(IReadOnlyList<string> args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
                        ?? Environment.GetEnvironmentVariable("DB_CONNECTION")
                        ?? DefaultConnection;

        var filteredArgs = args;
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] == "--")
            {
                filteredArgs = args.Skip(i + 1).ToArray();
                break;
            }
        }

        for (var i = 0; i < filteredArgs.Count; i++)
        {
            var arg = filteredArgs[i];
            if (string.Equals(arg, "--connection", StringComparison.OrdinalIgnoreCase) && i + 1 < filteredArgs.Count)
            {
                connection = filteredArgs[i + 1];
                i++;
            }
            else if (arg.StartsWith("--connection=", StringComparison.OrdinalIgnoreCase))
            {
                connection = arg.Substring("--connection=".Length);
            }
        }

        return new SeedOptions(connection);
    }
}

sealed record SeedData(List<EventSeed> Events, List<ClientSeed> Clients, List<AdminSeed> Admins);

sealed record EventSeed
{
    public required string Name { get; init; }
    public required string VenueName { get; init; }
    public required string Email { get; init; }
    public required string PlainPassword { get; init; }
    public required DateTime StartAt { get; init; }
    public required DateTime EndAt { get; init; }
    public required double CenterLat { get; init; }
    public required double CenterLng { get; init; }
    public required double RadiusMeters { get; init; }
    public required List<StandSeed> Stands { get; init; }
}

sealed record StandSeed
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string PlainPassword { get; init; }
    public required StandStatusEnum Status { get; init; }
    public required StandTypeEnum Type { get; init; }
    public float? AverageDeliveryTime { get; init; }
    public required double Lat { get; init; }
    public required double Lng { get; init; }
    public required List<ProductSeed> Products { get; init; }
}

sealed record ProductSeed(string Name, string Description, float Price, ProductTypeEnum ProductType);

sealed record ClientSeed(string Name, string Email, string PlainPassword, int Age);

sealed record AdminSeed(string Name, string Email, string PlainPassword, string Role);

enum StandStatusEnum { OPEN, CLOSED, RUSH_HOUR, PAID }

enum StandTypeEnum { FOOD_TRUCK, DRINKING_STAND, OTHER }

enum ProductTypeEnum { FOOD, DRINK, ALCOHOL, OTHER }

static class SeedDataset
{
    public static SeedData Build()
    {
        return new SeedData(
            Events: new List<EventSeed>
            {
                new()
                {
                    Name = "ESTG",
                    VenueName = "Escola Superior de Tecnologia e Gestão",
                    Email = "EventoEstg@example.com",
                    PlainPassword = "estg",
                    StartAt = new DateTime(2025, 12, 1, 9, 0, 0, DateTimeKind.Utc),
                    EndAt = new DateTime(2026, 12, 20, 23, 0, 0, DateTimeKind.Utc),
                    CenterLat = 41.36685585152296,
                    CenterLng = -8.194967269107526,
                    RadiusMeters = 5000,
                    Stands = new List<StandSeed>
                    {
                        new()
                        {
                            Name = "Café ESTG",
                            Email = "estgcafe@example.com",
                            PlainPassword = "estg",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.FOOD_TRUCK,
                            Lat = 41.36672459117281,
                            Lng = -8.194145300000023,
                            Products = new List<ProductSeed>
                            {
                                new("Tosta Mista", "Tosta quente com queijo e fiambre", 4.5f, ProductTypeEnum.FOOD),
                                new("Café", "Expresso curto acabado de tirar", 1.2f, ProductTypeEnum.DRINK),
                                new("Sumo de Laranja", "Sumo natural 25cl", 2.5f, ProductTypeEnum.DRINK)
                            }
                        },
                        new()
                        {
                            Name = "Bar ESTG",
                            Email = "estgbar@example.com",
                            PlainPassword = "estg",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.DRINKING_STAND,
                            Lat = 41.36652459117281,
                            Lng = -8.194545300000022,
                            Products = new List<ProductSeed>
                            {
                                new("Limonada Artesanal", "Limonada fresca com hortelã", 3.0f, ProductTypeEnum.DRINK),
                                new("Chocolate Quente", "Bebida quente cremosa", 2.7f, ProductTypeEnum.DRINK),
                                new("Cerveja Lata", "Cerveja nacional 33cl", 2.0f, ProductTypeEnum.ALCOHOL),
                                new("Vinho Tinto Copo", "Copo de vinho tinto regional", 2.5f, ProductTypeEnum.ALCOHOL)
                            }
                        }
                    }
                },
                new()
                {
                    Name = "casaManu",
                    VenueName = "Casa da Manu",
                    Email = "casamanu@example.com",
                    PlainPassword = "manu",
                    StartAt = new DateTime(2025, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                    EndAt = new DateTime(2025, 12, 31, 23, 0, 0, DateTimeKind.Utc),
                    CenterLat = 41.151567038676106,
                    CenterLng = -8.393055073872715,
                    RadiusMeters = 5000,
                    Stands = new List<StandSeed>
                    {
                        new()
                        {
                            Name = "Manu Drinks",
                            Email = "standmanu@example.com",
                            PlainPassword = "manu",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.DRINKING_STAND,
                            Lat = 41.151567038676106,
                            Lng = -8.393055073872715,
                            Products = new List<ProductSeed>
                            {
                                new("Cha Gelado", "Chá artesanal com hortelã", 2.0f, ProductTypeEnum.DRINK),
                                new("Pastel de Nata", "Pastel caseiro acabado de sair", 1.5f, ProductTypeEnum.FOOD)
                            }
                        }
                    }
                },
                new()
                {
                    Name = "casaRodrigo",
                    VenueName = "Casa do Rodrigo",
                    Email = "casarodrigo@example.com",
                    PlainPassword = "rodrigo",
                    StartAt = new DateTime(2025, 11, 20, 9, 0, 0, DateTimeKind.Utc),
                    EndAt = new DateTime(2026, 1, 15, 22, 0, 0, DateTimeKind.Utc),
                    CenterLat = 41.15991526177693,
                    CenterLng = -8.105399350452675,
                    RadiusMeters = 5000,
                    Stands = new List<StandSeed>
                    {
                        new()
                        {
                            Name = "Rodrigo Snacks",
                            Email = "standrodrigo@example.com",
                            PlainPassword = "rodrigo",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.FOOD_TRUCK,
                            Lat = 41.15991526177693,
                            Lng = -8.105399350452675,
                            Products = new List<ProductSeed>
                            {
                                new("Francesinha Mini", "Versão petisco da francesinha", 6.0f, ProductTypeEnum.FOOD),
                                new("Limonada", "Limonada fresca", 2.0f, ProductTypeEnum.DRINK)
                            }
                        }
                    }
                },
                new()
                {
                    Name = "casaGuilherme",
                    VenueName = "Casa do Guilherme",
                    Email = "casaguilherme@example.com",
                    PlainPassword = "gui",
                    StartAt = new DateTime(2025, 12, 1, 8, 0, 0, DateTimeKind.Utc),
                    EndAt = new DateTime(2026, 2, 1, 23, 0, 0, DateTimeKind.Utc),
                    CenterLat = 41.368623,
                    CenterLng = -8.198105,
                    RadiusMeters = 5000,
                    Stands = new List<StandSeed>
                    {
                        new()
                        {
                            Name = "Guilherme Gourmet",
                            Email = "standgui@example.com",
                            PlainPassword = "gui",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.DRINKING_STAND,
                            Lat = 41.368623,
                            Lng = -8.198105,
                            Products = new List<ProductSeed>
                            {
                                new("Agua", "Água mineral 50cl", 1.0f, ProductTypeEnum.DRINK),
                                new("Cerveja Artesanal", "Cerveja local 33cl", 3.5f, ProductTypeEnum.ALCOHOL),
                                new("Vinho Branco Copo", "Copo de vinho branco regional", 3.0f, ProductTypeEnum.ALCOHOL)
                            }
                        }
                    }
                },
                new()
                {
                    Name = "casaRui",
                    VenueName = "Casa do Rui",
                    Email = "casarui@example.com",
                    PlainPassword = "rui",
                    StartAt = new DateTime(2025, 10, 1, 9, 0, 0, DateTimeKind.Utc),
                    EndAt = new DateTime(2026, 3, 1, 21, 0, 0, DateTimeKind.Utc),
                    CenterLat = 41.37723807216441,
                    CenterLng = -8.389179552946974,
                    RadiusMeters = 5000,
                    Stands = new List<StandSeed>
                    {
                        new()
                        {
                            Name = "Rui Tapas",
                            Email = "standrui@example.com",
                            PlainPassword = "rui",
                            Status = StandStatusEnum.OPEN,
                            Type = StandTypeEnum.OTHER,
                            Lat = 41.37723807216441,
                            Lng = -8.389179552946974,
                            Products = new List<ProductSeed>
                            {
                                new("Tábua de Queijos", "Seleção de queijos regionais", 7.5f, ProductTypeEnum.FOOD),
                                new("Porto Tónico", "Cocktail leve", 4.0f, ProductTypeEnum.ALCOHOL)
                            }
                        }
                    }
                }
            },
            Clients: new List<ClientSeed>
            {
                new("Duarte", "duarte@example.com", "123456", 23),
                new("Duartinho", "duartinho@example.com", "123456", 17),
                new("Conta Testes", "teste@example.com", "teste", 21)
            },
            Admins: new List<AdminSeed>
            {
                new("Rodrigo Admin", "rodrigo@example.com", "rodrigo", "APP"),
                new("Guilherme Admin", "gui@example.com", "gui", "APP"),
                new("Rui Admin", "rui@example.com", "rui", "APP"),
                new("Manu Admin", "manu@example.com", "manu", "APP")
            });
    }
}
