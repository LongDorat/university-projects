using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

using LeetcodeManager.Models;

using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace LeetcodeManager.Services;

public sealed class ConnectionStore : IConnectionStore
{
    private const string DefaultDocument = "connections: []\n";

    private readonly string _directory;
    private readonly IDeserializer _deserializer;
    private readonly ISerializer _serializer;

    public ConnectionStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LeetcodeManager"))
    {
    }

    public ConnectionStore(string directory)
    {
        _directory = directory;
        FilePath = Path.Combine(directory, "connections.yaml");
        _deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();
        _serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .Build();
    }

    public string FilePath { get; }

    public IReadOnlyList<Connection> Load()
    {
        try
        {
            Directory.CreateDirectory(_directory);

            if (!File.Exists(FilePath))
            {
                File.WriteAllText(FilePath, DefaultDocument);
                return Array.Empty<Connection>();
            }

            var document = _deserializer.Deserialize<ConnectionsDocument>(File.ReadAllText(FilePath));
            return document?.Connections ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or YamlException)
        {
            Trace.TraceError($"Failed to load connections from '{FilePath}': {ex}");
            return [];
        }
    }

    public void Save(IReadOnlyList<Connection> connections)
    {
        try
        {
            Directory.CreateDirectory(_directory);

            var document = new ConnectionsDocument { Connections = [.. connections] };
            File.WriteAllText(FilePath, _serializer.Serialize(document));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or YamlException)
        {
            Trace.TraceError($"Failed to save connections to '{FilePath}': {ex}");
        }
    }
}

internal sealed class ConnectionsDocument
{
    public List<Connection> Connections { get; set; } = [];
}