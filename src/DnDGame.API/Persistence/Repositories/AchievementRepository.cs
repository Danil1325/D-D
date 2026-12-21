using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Achievements;
using DnDGame.Domain.Enums;

namespace DnDGame.API.Persistence.Repositories;

public class AchievementRepository : IAchievementRepository
{
    private readonly GameUnitOfWork _store;

    public AchievementRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Achievement>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<Achievement>>(_store.Achievements.ToList());
    }

    public Task<IReadOnlyList<Achievement>> GetByTypeAsync(AchievementType type)
    {
        var rows = _store.Achievements.Where(a => a.Type == type).ToList();
        return Task.FromResult<IReadOnlyList<Achievement>>(rows);
    }
}