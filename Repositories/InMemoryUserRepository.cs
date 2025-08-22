using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories;

public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<Guid, User> _byId = new();
    private readonly ConcurrentDictionary<string, Guid> _usernameIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Guid> _emailIndex = new(StringComparer.OrdinalIgnoreCase);

    public Task<IEnumerable<User>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult(_byId.Values.AsEnumerable());

    // Server-side paging & filtering
    public Task<(IEnumerable<User> Items, int TotalCount)> GetPageAsync(
        int page, int pageSize, bool? isActive = null, string? search = null, CancellationToken ct = default)
    {
        IEnumerable<User> query = _byId.Values;

        if (isActive is not null)
            query = query.Where(u => u.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u =>
                (u.Username?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (u.Email?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (u.FullName?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var total = query.Count();
        var items = query
            .OrderBy(u => u.Username, StringComparer.OrdinalIgnoreCase)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        return Task.FromResult(((IEnumerable<User>)items, total));
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_byId.TryGetValue(id, out var user) ? user : null);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        if (_usernameIndex.TryGetValue(username, out var id) && _byId.TryGetValue(id, out var user))
            return Task.FromResult<User?>(user);
        return Task.FromResult<User?>(null);
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        if (_emailIndex.TryGetValue(email, out var id) && _byId.TryGetValue(id, out var user))
            return Task.FromResult<User?>(user);
        return Task.FromResult<User?>(null);
    }

    public Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default)
        => Task.FromResult(_usernameIndex.ContainsKey(username));

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default)
        => Task.FromResult(_emailIndex.ContainsKey(email));

    public Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        // enforce uniqueness
        if (_usernameIndex.ContainsKey(user.Username) || _emailIndex.ContainsKey(user.Email))
            throw new InvalidOperationException("Username or email already exists.");

        user.Id = user.Id == Guid.Empty ? Guid.NewGuid() : user.Id;
        user.CreatedAtUtc = DateTime.UtcNow;

        _byId[user.Id] = user;
        _usernameIndex[user.Username] = user.Id;
        _emailIndex[user.Email] = user.Id;

        return Task.FromResult(user);
    }

    public Task<bool> UpdateAsync(User user, CancellationToken ct = default)
    {
        if (!_byId.ContainsKey(user.Id)) return Task.FromResult(false);

        // keep indexes in sync (handle username/email changes)
        var existing = _byId[user.Id];

        if (!string.Equals(existing.Username, user.Username, StringComparison.OrdinalIgnoreCase))
        {
            if (_usernameIndex.ContainsKey(user.Username))
                throw new InvalidOperationException("Username already exists.");
            _usernameIndex.TryRemove(existing.Username, out _);
            _usernameIndex[user.Username] = user.Id;
        }

        if (!string.Equals(existing.Email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (_emailIndex.ContainsKey(user.Email))
                throw new InvalidOperationException("Email already exists.");
            _emailIndex.TryRemove(existing.Email, out _);
            _emailIndex[user.Email] = user.Id;
        }

        _byId[user.Id] = user;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        if (!_byId.TryRemove(id, out var removed))
            return Task.FromResult(false);

        _usernameIndex.TryRemove(removed.Username, out _);
        _emailIndex.TryRemove(removed.Email, out _);
        return Task.FromResult(true);
    }
}
