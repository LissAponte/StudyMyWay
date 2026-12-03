using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // A flashcard deck, e.g. "Biology terms". Stored in the "FlashcardDecks" collection;
    // its cards live inside the deck document.
    [BsonIgnoreExtraElements]
    public class FlashcardDeck
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        public string Title { get; set; } = "";

        public string? Description { get; set; }

        // One of StudyRoomColors, so decks and rooms share a palette.
        public string Color { get; set; } = StudyRoomColors.Default;

        // At most Limits.CardsPerDeck.
        public List<Flashcard> Cards { get; set; } = new();

        // The study rooms this deck has been added to (StudyRoom ids). A deck can be in several rooms.
        public List<string> RoomIds { get; set; } = new();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    [BsonIgnoreExtraElements]
    public class Flashcard
    {
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
        public string Question { get; set; } = "";
        public string Answer { get; set; } = "";
    }

    // How one user has done on one deck's quizzes. Stored in the "FlashcardProgress" collection.
    [BsonIgnoreExtraElements]
    public class DeckProgress
    {
        // Only the most recent quizzes are kept.
        public const int MaxAttempts = 20;

        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        public string? OwnerId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string DeckId { get; set; } = "";

        public List<CardProgress> Cards { get; set; } = new();

        public List<QuizAttempt> Attempts { get; set; } = new();
    }

    [BsonIgnoreExtraElements]
    public class CardProgress
    {
        public string CardId { get; set; } = "";
        public int Seen { get; set; }
        public int Correct { get; set; }
        public bool LastCorrect { get; set; }
        public DateTime LastSeen { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class QuizAttempt
    {
        public DateTime At { get; set; }
        public int Total { get; set; }
        public int Correct { get; set; }
    }

    // One answer from a finished quiz, as saved by DeckService.RecordQuizAsync.
    public sealed record QuizAnswer(string CardId, bool Correct);

    // One answer during a quiz, for the results screen.
    public sealed record QuizResult(Flashcard Card, string Given, bool Correct);

    // A card that needs more study, with how the user has done on it.
    public sealed record StudyItem(Flashcard Card, int Seen, int Correct)
    {
        public int Percent => Seen == 0 ? 0 : (int)Math.Round(100.0 * Correct / Seen);
    }

    // A deck's score, worked out from the user's progress. Not stored.
    public sealed record DeckStats(int Answered, int Correct, int Unseen,
                                   IReadOnlyList<StudyItem> NeedsStudy, QuizAttempt? LastQuiz)
    {
        // A card needs study when the last answer was wrong or it's right less often than this.
        public const int NeedsStudyBelow = 80;

        // Percentage of good answers across all quizzes on this deck.
        public int Percent => Answered == 0 ? 0 : (int)Math.Round(100.0 * Correct / Answered);

        public static DeckStats From(FlashcardDeck deck, DeckProgress? progress)
        {
            var byCard = progress?.Cards
                .GroupBy(c => c.CardId)
                .ToDictionary(g => g.Key, g => g.First())
                ?? new Dictionary<string, CardProgress>();

            int answered = 0, correct = 0, unseen = 0;
            var needs = new List<StudyItem>();

            // Only cards still in the deck count, so deleted cards don't change the score.
            foreach (var card in deck.Cards)
            {
                if (!byCard.TryGetValue(card.Id, out var cp) || cp.Seen == 0)
                {
                    unseen++;
                    continue;
                }

                answered += cp.Seen;
                correct += cp.Correct;

                var item = new StudyItem(card, cp.Seen, cp.Correct);
                if (!cp.LastCorrect || item.Percent < NeedsStudyBelow)
                    needs.Add(item);
            }

            needs = needs.OrderBy(i => i.Percent).ThenByDescending(i => i.Seen).ToList();
            return new DeckStats(answered, correct, unseen, needs, progress?.Attempts.LastOrDefault());
        }
    }
}
