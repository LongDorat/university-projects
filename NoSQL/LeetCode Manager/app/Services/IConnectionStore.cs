using System.Collections.Generic;

using LeetcodeManager.Models;

namespace LeetcodeManager.Services;

public interface IConnectionStore
{
    string FilePath { get; }

    IReadOnlyList<Connection> Load();

    void Save(IReadOnlyList<Connection> connections);
}