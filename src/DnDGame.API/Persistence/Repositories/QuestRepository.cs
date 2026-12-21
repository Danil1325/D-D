using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class QuestRepository : IQuestRepository
{
    private readonly GameUnitOfWork _store;

    public QuestRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Quest>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<Quest>>(_store.Quests.ToList());
    }

    public Task<Quest?> GetByIdAsync(int id)
    {
        return Task.FromResult(_store.Quests.FirstOrDefault(q => q.Id == id));
    }
}