using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using LeetcodeManager.Models;

using MongoDB.Bson;
using MongoDB.Driver;

namespace LeetcodeManager.Services;

public sealed class MongoDatabase : IDatabaseService
{
    private const string DatabaseName = "leetcode_manager";

    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<Problem> _problems;

    public MongoDatabase(Connection connection)
    {
        var settings = MongoClientSettings.FromConnectionString(BuildConnectionString(connection));
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        settings.ConnectTimeout = TimeSpan.FromSeconds(5);

        var client = new MongoClient(settings);
        _database = client.GetDatabase(DatabaseName);
        _problems = _database.GetCollection<Problem>("problems");
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _database.RunCommandAsync<BsonDocument>(
                new BsonDocument("ping", 1),
                cancellationToken: cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Database health check failed: {ex}");
            return false;
        }
    }

    public async Task<IReadOnlyList<Problem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _problems
            .Find(FilterDefinition<Problem>.Empty)
            .SortBy(p => p.Number)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Problem>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return await GetAllAsync(cancellationToken);
        }

        var pattern = new BsonRegularExpression(Regex.Escape(query), "i");
        var filters = new List<FilterDefinition<Problem>>
        {
            Builders<Problem>.Filter.Regex(p => p.Title, pattern),
            Builders<Problem>.Filter.Regex(p => p.Slug, pattern),
            Builders<Problem>.Filter.Regex(p => p.Description, pattern),
            Builders<Problem>.Filter.AnyEq(p => p.Tags, query),
        };

        if (int.TryParse(query, out var number))
        {
            filters.Add(Builders<Problem>.Filter.Eq(p => p.Number, number));
        }

        return await _problems
            .Find(Builders<Problem>.Filter.Or(filters))
            .SortBy(p => p.Number)
            .ToListAsync(cancellationToken);
    }

    public async Task<Problem?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _problems
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task InsertAsync(Problem problem, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        problem.CreatedAt = now;
        problem.UpdatedAt = now;

        await _problems.InsertOneAsync(problem, cancellationToken: cancellationToken);
    }

    public async Task UpdateAsync(Problem problem, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(problem.Id))
        {
            throw new ArgumentException("A problem id is required to update.", nameof(problem));
        }

        problem.UpdatedAt = DateTime.UtcNow;

        await _problems.ReplaceOneAsync(
            p => p.Id == problem.Id,
            problem,
            cancellationToken: cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await _problems.DeleteOneAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<DifficultyCount>> GetDifficultyCountsAsync(
        CancellationToken cancellationToken = default)
    {
        PipelineDefinition<Problem, BsonDocument> pipeline = new BsonDocument[]
        {
            new("$group", new BsonDocument
            {
                { "_id", "$difficulty" },
                { "count", new BsonDocument("$sum", 1) },
            }),
            new("$sort", new BsonDocument("count", -1)),
        };

        var documents = await _problems
            .Aggregate(pipeline)
            .ToListAsync(cancellationToken);

        return documents
            .Select(document => new DifficultyCount
            {
                Difficulty = document["_id"].IsBsonNull ? "Unknown" : document["_id"].AsString,
                Count = document["count"].AsInt32,
            })
            .ToList();
    }

    private static string BuildConnectionString(Connection connection)
    {
        var url = (connection.Url ?? string.Empty).Trim();

        if (url.Length == 0)
        {
            url = "localhost";
        }

        var hasMongoScheme =
            url.StartsWith("mongodb://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("mongodb+srv://", StringComparison.OrdinalIgnoreCase);

        if (!hasMongoScheme)
        {
            var portNumber = connection.Port;

            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                !string.IsNullOrEmpty(uri.Host) &&
                !uri.Scheme.StartsWith("mongodb", StringComparison.OrdinalIgnoreCase))
            {
                url = uri.Host;

                if (portNumber <= 0 && !uri.IsDefaultPort)
                {
                    portNumber = uri.Port;
                }
            }

            var port = portNumber > 0 ? $":{portNumber}" : string.Empty;
            url = $"mongodb://{url}{port}";
        }

        if (string.IsNullOrWhiteSpace(connection.UserName))
        {
            return url;
        }

        var builder = new MongoUrlBuilder(url)
        {
            Username = connection.UserName,
            Password = connection.Password ?? string.Empty,
        };

        return builder.ToMongoUrl().ToString();
    }
}