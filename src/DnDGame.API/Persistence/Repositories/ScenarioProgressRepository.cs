using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class ScenarioProgressRepository : IScenarioProgressRepository
{
    private readonly GameUnitOfWork _store;

    public ScenarioProgressRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<ScenarioProgress?> GetByGameSessionAsync(int gameSessionId)
    {
        return Task.FromResult(_store.ScenarioProgresses.FirstOrDefault(
            sp => sp.GameSessionId == gameSessionId));
    }

    public Task<ScenarioProgress> AddAsync(ScenarioProgress progress)
    {
        progress.Id = _store.GetNextScenarioProgressId();
        _store.ScenarioProgresses.Add(progress);
        return Task.FromResult(progress);
    }

    public Task UpdateAsync(ScenarioProgress progress)
    {
        return Task.CompletedTask;
    }
}