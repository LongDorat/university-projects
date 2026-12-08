using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LeetcodeManager.Models;

namespace LeetcodeManager.Services;

public interface IDatabaseService
{
    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Problem>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Problem>> SearchAsync(string query, CancellationToken cancellationToken = default);

    Task<Problem?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task InsertAsync(Problem problem, CancellationToken cancellationToken = default);

    Task UpdateAsync(Problem problem, CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DifficultyCount>> GetDifficultyCountsAsync(CancellationToken cancellationToken = default);
}
