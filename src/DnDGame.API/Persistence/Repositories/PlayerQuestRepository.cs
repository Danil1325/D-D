using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class PlayerQuestRepository : IPlayerQuestRepository
{
    private readonly GameUnitOfWork _store;

    public PlayerQuestRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<PlayerQuest>> GetByGameSessionAsync(int gameSessionId)
    {
        return Task.FromResult<IReadOnlyList<PlayerQuest>>(
            _store.PlayerQuests.Where(pq => pq.GameSessionId == gameSessionId).ToList());
    }

    public Task<PlayerQuest?> GetByQuestAndSessionAsync(int questId, int gameSessionId)
    {
        return Task.FromResult(_store.PlayerQuests.FirstOrDefault(
            pq => pq.QuestId == questId && pq.GameSessionId == gameSessionId));
    }

    public Task<PlayerQuest> AddAsync(PlayerQuest playerQuest)
    {
        playerQuest.Id = _store.GetNextPlayerQuestId();
        _store.PlayerQuests.Add(playerQuest);
        return Task.FromResult(playerQuest);
    }

    public Task UpdateAsync(PlayerQuest playerQuest)
    {
        return Task.CompletedTask;
    }
}