using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    // Lets ASP.NET Core Identity keep its users in MongoDB (the "Users" collection)
    // instead of the usual SQL database. Identity's UserManager and SignInManager call
    // these methods; password hashing and checking stay in Identity itself.
    public sealed class MongoUserStore :
        IUserPasswordStore<AppUser>,
        IUserEmailStore<AppUser>,
        IUserSecurityStampStore<AppUser>
    {
        // MongoDB's error number for "a unique index already has this value".
        private const int DuplicateKeyError = 11000;

        private static Task? _indexes;
        private static readonly object IndexLock = new();
        private readonly IMongoCollection<AppUser> _users;

        public MongoUserStore(IMongoDatabase database)
        {
            _users = database.GetCollection<AppUser>("Users");
        }

        // Two accounts can never share a username or email, even if two people register at once.
        // The indexes are created once per app run, the first time the store is used.
        private Task EnsureIndexesAsync()
        {
            lock (IndexLock)
            {
                if (_indexes is null || _indexes.IsFaulted)
                {
                    _indexes = Task.WhenAll(
                        _users.Indexes.CreateOneAsync(new CreateIndexModel<AppUser>(
                            Builders<AppUser>.IndexKeys.Ascending(u => u.NormalizedUserName),
                            new CreateIndexOptions { Unique = true, Name = "unique_username" })),
                        _users.Indexes.CreateOneAsync(new CreateIndexModel<AppUser>(
                            Builders<AppUser>.IndexKeys.Ascending(u => u.NormalizedEmail),
                            new CreateIndexOptions { Unique = true, Name = "unique_email" })));
                }
                return _indexes;
            }
        }

        // ---------- Users ----------

        public async Task<IdentityResult> CreateAsync(AppUser user, CancellationToken cancellationToken)
        {
            await EnsureIndexesAsync();
            try
            {
                await _users.InsertOneAsync(user, cancellationToken: cancellationToken);
                return IdentityResult.Success;
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Code == DuplicateKeyError)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "DuplicateUser",
                    Description = SharedResource.Get("That username or email is already taken."),
                });
            }
        }

        public async Task<IdentityResult> UpdateAsync(AppUser user, CancellationToken cancellationToken)
        {
            // Only save if nobody else changed this user since it was loaded.
            var loadedStamp = user.ConcurrencyStamp;
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            var result = await _users.ReplaceOneAsync(
                u => u.Id == user.Id && u.ConcurrencyStamp == loadedStamp, user, cancellationToken: cancellationToken);
            return result.MatchedCount > 0
                ? IdentityResult.Success
                : IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());
        }

        public async Task<IdentityResult> DeleteAsync(AppUser user, CancellationToken cancellationToken)
        {
            await _users.DeleteOneAsync(u => u.Id == user.Id, cancellationToken);
            return IdentityResult.Success;
        }

        public async Task<AppUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
            MongoDB.Bson.ObjectId.TryParse(userId, out _)
                ? await _users.Find(u => u.Id == userId).FirstOrDefaultAsync(cancellationToken)
                : null;

        public async Task<AppUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        {
            await EnsureIndexesAsync();
            return await _users.Find(u => u.NormalizedUserName == normalizedUserName).FirstOrDefaultAsync(cancellationToken);
        }

        public Task<string> GetUserIdAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.Id);

        public Task<string?> GetUserNameAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.UserName);

        public Task SetUserNameAsync(AppUser user, string? userName, CancellationToken cancellationToken)
        {
            user.UserName = userName ?? "";
            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedUserNameAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.NormalizedUserName);

        public Task SetNormalizedUserNameAsync(AppUser user, string? normalizedName, CancellationToken cancellationToken)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        // ---------- Passwords ----------

        public Task SetPasswordHashAsync(AppUser user, string? passwordHash, CancellationToken cancellationToken)
        {
            user.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<string?> GetPasswordHashAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash);

        public Task<bool> HasPasswordAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash is not null);

        // ---------- Email ----------

        public Task SetEmailAsync(AppUser user, string? email, CancellationToken cancellationToken)
        {
            user.Email = email ?? "";
            return Task.CompletedTask;
        }

        public Task<string?> GetEmailAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.Email);

        public Task<bool> GetEmailConfirmedAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.EmailConfirmed);

        public Task SetEmailConfirmedAsync(AppUser user, bool confirmed, CancellationToken cancellationToken)
        {
            user.EmailConfirmed = confirmed;
            return Task.CompletedTask;
        }

        public async Task<AppUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        {
            await EnsureIndexesAsync();
            return await _users.Find(u => u.NormalizedEmail == normalizedEmail).FirstOrDefaultAsync(cancellationToken);
        }

        public Task<string?> GetNormalizedEmailAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult(user.NormalizedEmail);

        public Task SetNormalizedEmailAsync(AppUser user, string? normalizedEmail, CancellationToken cancellationToken)
        {
            user.NormalizedEmail = normalizedEmail;
            return Task.CompletedTask;
        }

        // ---------- Security stamp ----------

        public Task SetSecurityStampAsync(AppUser user, string stamp, CancellationToken cancellationToken)
        {
            user.SecurityStamp = stamp;
            return Task.CompletedTask;
        }

        public Task<string?> GetSecurityStampAsync(AppUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.SecurityStamp);

        // How many accounts exist (the first one takes over data made before login existed).
        public async Task<long> CountAsync() => await _users.CountDocumentsAsync(_ => true);

        public void Dispose() { }
    }
}
