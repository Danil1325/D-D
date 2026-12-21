using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Accounts;

namespace DnDGame.API.Persistence.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly GameUnitOfWork _store;

    public AccountRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<Account?> GetByIdAsync(int id)
    {
        var account = _store.Accounts.FirstOrDefault(a => a.Id == id);
        return Task.FromResult(account);
    }

    public Task<Account?> GetByEmailAsync(string email)
    {
        var account = _store.Accounts.FirstOrDefault(
            a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(account);
    }

    public Task<Account?> GetByUsernameAsync(string username)
    {
        var account = _store.Accounts.FirstOrDefault(
            a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(account);
    }

    public Task<Account> AddAsync(Account account)
    {
        account.Id = _store.GetNextAccountId();
        _store.Accounts.Add(account);
        return Task.FromResult(account);
    }
}
