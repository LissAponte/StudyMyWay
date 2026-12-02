using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // A StudyMyWay account, stored in the "Users" collection in MongoDB.
    // ASP.NET Core Identity fills in the normalized names, password hash and stamps.
    [BsonIgnoreExtraElements]
    public class AppUser
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        public string UserName { get; set; } = "";

        // Upper-case copies Identity uses to find users without caring about case.
        public string? NormalizedUserName { get; set; }

        public string Email { get; set; } = "";

        public string? NormalizedEmail { get; set; }

        public bool EmailConfirmed { get; set; }

        // Never the password itself: Identity stores a salted hash (PBKDF2).
        public string? PasswordHash { get; set; }

        // Changes when the password changes, which signs the user out everywhere else.
        public string SecurityStamp { get; set; } = Guid.NewGuid().ToString();

        // Stops two saves of the same user from overwriting each other.
        public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
