using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Enemies;

namespace DnDGame.API.Persistence.Repositories;

public class EnemyRepository : IEnemyRepository
{
    private readonly GameUnitOfWork _store;

    public EnemyRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Enemy>> GetAllAsync()
    {
        IReadOnlyList<Enemy> enemies = _store.Enemies.ToList();
        return Task.FromResult(enemies);
    }

    public Task<Enemy?> GetByIdAsync(int id)
    {
        var enemy = _store.Enemies.FirstOrDefault(e => e.Id == id);
        return Task.FromResult(enemy);
    }
}
