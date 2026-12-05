using System.Text;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    // Each user's flashcard decks, which study rooms they're in, and quiz scores.
    public sealed class DeckService
    {
        private readonly IMongoCollection<FlashcardDeck> _decks;
        private readonly IMongoCollection<DeckProgress> _progress;
        private readonly CurrentUser _user;

        public DeckService(IMongoDatabase database, CurrentUser user)
        {
            _decks = database.GetCollection<FlashcardDeck>("FlashcardDecks");
            _progress = database.GetCollection<DeckProgress>("FlashcardProgress");
            _user = user;
        }

        // Raised after any change, so open pages (deck list, deck page, room) refresh.
        public event Action? Changed;

        // ---------- Decks ----------

        public async Task<List<FlashcardDeck>> GetAllAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var decks = await _decks.Find(d => d.OwnerId == me).ToListAsync();
            return decks.OrderBy(d => d.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<FlashcardDeck?> GetAsync(string? id)
        {
            // A typed-in URL might not be a valid id; treat it as "not found".
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _)) return null;
            var me = await _user.GetIdAsync();
            if (me is null) return null;
            return await _decks.Find(d => d.Id == id && d.OwnerId == me).FirstOrDefaultAsync();
        }

        // The signed-in user's decks that are in this study room.
        public async Task<List<FlashcardDeck>> GetForRoomAsync(string roomId)
        {
            var me = await _user.GetIdAsync();
            if (me is null || string.IsNullOrWhiteSpace(roomId)) return new();
            var filter = Builders<FlashcardDeck>.Filter.Eq(d => d.OwnerId, me)
                       & Builders<FlashcardDeck>.Filter.AnyEq(d => d.RoomIds, roomId);
            var decks = await _decks.Find(filter).ToListAsync();
            return decks.OrderBy(d => d.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Checks and saves a new deck. Throws LimitException with a message for the user.
        public async Task<FlashcardDeck> CreateAsync(string title, string? description, string color)
        {
            var me = await _user.RequireIdAsync();

            if (await _decks.CountDocumentsAsync(d => d.OwnerId == me) >= Limits.DecksPerUser)
                throw new LimitException(SharedResource.Get("You can have up to {0} decks. Delete one first.", Limits.DecksPerUser));

            var deck = new FlashcardDeck
            {
                OwnerId = me,
                Title = CleanTitle(title),
                Description = CleanDescription(description),
                Color = StudyRoomColors.Safe(color),
            };
            await _decks.InsertOneAsync(deck);
            Changed?.Invoke();
            return deck;
        }

        public async Task UpdateAsync(string id, string title, string? description, string color)
        {
            var deck = await RequireAsync(id);
            deck.Title = CleanTitle(title);
            deck.Description = CleanDescription(description);
            deck.Color = StudyRoomColors.Safe(color);
            await SaveAsync(deck);
        }

        // Deletes the deck and everyone's quiz scores for it.
        public async Task DeleteAsync(string id)
        {
            var deck = await GetAsync(id);
            if (deck is null) return;
            await _decks.DeleteOneAsync(d => d.Id == id && d.OwnerId == deck.OwnerId);
            await _progress.DeleteManyAsync(p => p.DeckId == id && p.OwnerId == deck.OwnerId);
            Changed?.Invoke();
        }

        // ---------- Cards ----------

        public async Task AddCardAsync(string deckId, string question, string answer)
        {
            var deck = await RequireAsync(deckId);

            if (deck.Cards.Count >= Limits.CardsPerDeck)
                throw new LimitException(SharedResource.Get("A deck can hold up to {0} cards. Delete one first.", Limits.CardsPerDeck));

            var q = CleanCardText(question, "question");
            var a = CleanCardText(answer, "answer");

            if (deck.Cards.Any(c => Normalize(c.Question) == Normalize(q)))
                throw new LimitException(SharedResource.Get("This deck already has that question."));

            deck.Cards.Add(new Flashcard { Question = q, Answer = a });
            await SaveAsync(deck);
        }

        public async Task UpdateCardAsync(string deckId, string cardId, string question, string answer)
        {
            var deck = await RequireAsync(deckId);
            var card = deck.Cards.FirstOrDefault(c => c.Id == cardId)
                       ?? throw new LimitException(SharedResource.Get("That card was deleted."));

            var q = CleanCardText(question, "question");
            var a = CleanCardText(answer, "answer");

            if (deck.Cards.Any(c => c.Id != cardId && Normalize(c.Question) == Normalize(q)))
                throw new LimitException(SharedResource.Get("This deck already has that question."));

            card.Question = q;
            card.Answer = a;
            await SaveAsync(deck);
        }

        public async Task DeleteCardAsync(string deckId, string cardId)
        {
            var deck = await RequireAsync(deckId);
            if (deck.Cards.RemoveAll(c => c.Id == cardId) > 0)
                await SaveAsync(deck);
        }

        // ---------- Study rooms ----------

        public async Task AddToRoomAsync(string deckId, string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId) || !ObjectId.TryParse(roomId, out _)) return;
            var deck = await RequireAsync(deckId);
            if (deck.RoomIds.Contains(roomId)) return;
            deck.RoomIds.Add(roomId);
            await SaveAsync(deck);
        }

        // Takes the deck out of the room. The deck and its scores are kept.
        public async Task RemoveFromRoomAsync(string deckId, string roomId)
        {
            var deck = await RequireAsync(deckId);
            if (deck.RoomIds.Remove(roomId))
                await SaveAsync(deck);
        }

        // When a study room is deleted its decks are kept; they just stop pointing at it.
        public async Task DetachRoomAsync(string roomId)
        {
            var me = await _user.RequireIdAsync();
            var filter = Builders<FlashcardDeck>.Filter.Eq(d => d.OwnerId, me)
                       & Builders<FlashcardDeck>.Filter.AnyEq(d => d.RoomIds, roomId);
            await _decks.UpdateManyAsync(filter, Builders<FlashcardDeck>.Update.Pull(d => d.RoomIds, roomId));
            Changed?.Invoke();
        }

        // ---------- Quiz scores ----------

        public async Task<List<DeckProgress>> GetAllProgressAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            return await _progress.Find(p => p.OwnerId == me).ToListAsync();
        }

        public async Task<DeckProgress?> GetProgressAsync(string deckId)
        {
            var me = await _user.GetIdAsync();
            if (me is null || !ObjectId.TryParse(deckId, out _)) return null;
            return await _progress.Find(p => p.OwnerId == me && p.DeckId == deckId).FirstOrDefaultAsync();
        }

        // Saves a finished quiz: each card's tally plus the quiz itself.
        public async Task RecordQuizAsync(string deckId, IReadOnlyList<QuizAnswer> answers)
        {
            if (answers.Count == 0) return;
            var deck = await RequireAsync(deckId);
            var me = deck.OwnerId!;

            var progress = await _progress.Find(p => p.OwnerId == me && p.DeckId == deckId).FirstOrDefaultAsync()
                           ?? new DeckProgress { OwnerId = me, DeckId = deckId };

            var now = DateTime.UtcNow;
            foreach (var answer in answers)
            {
                var card = progress.Cards.FirstOrDefault(c => c.CardId == answer.CardId);
                if (card is null)
                {
                    card = new CardProgress { CardId = answer.CardId };
                    progress.Cards.Add(card);
                }
                card.Seen++;
                if (answer.Correct) card.Correct++;
                card.LastCorrect = answer.Correct;
                card.LastSeen = now;
            }

            progress.Attempts.Add(new QuizAttempt { At = now, Total = answers.Count, Correct = answers.Count(a => a.Correct) });
            if (progress.Attempts.Count > DeckProgress.MaxAttempts)
                progress.Attempts.RemoveRange(0, progress.Attempts.Count - DeckProgress.MaxAttempts);

            await _progress.ReplaceOneAsync(p => p.Id == progress.Id, progress, new ReplaceOptions { IsUpsert = true });
            Changed?.Invoke();
        }

        // Forgiving answer check: ignores capitals, punctuation and extra spaces.
        public static bool IsCorrect(string expected, string given)
        {
            var g = Normalize(given);
            return g.Length > 0 && g == Normalize(expected);
        }

        // ---------- Helpers ----------

        private async Task<FlashcardDeck> RequireAsync(string id) =>
            await GetAsync(id) ?? throw new LimitException(SharedResource.Get("That deck was deleted."));

        private async Task SaveAsync(FlashcardDeck deck)
        {
            await _decks.ReplaceOneAsync(d => d.Id == deck.Id && d.OwnerId == deck.OwnerId, deck);
            Changed?.Invoke();
        }

        private static string CleanTitle(string? title)
        {
            var t = title?.Trim() ?? "";
            if (t.Length == 0) throw new LimitException(SharedResource.Get("Give the deck a title."));
            if (t.Length > Limits.TextBox) throw new LimitException(SharedResource.Get("The title can be up to {0} characters.", Limits.TextBox));
            return t;
        }

        private static string? CleanDescription(string? description)
        {
            var d = description?.Trim() ?? "";
            if (d.Length > Limits.TextBox) throw new LimitException(SharedResource.Get("The description can be up to {0} characters.", Limits.TextBox));
            return d.Length == 0 ? null : d;
        }

        private static string CleanCardText(string? text, string what)
        {
            var t = text?.Trim() ?? "";
            var isQuestion = what == "question";
            if (t.Length == 0)
                throw new LimitException(isQuestion ? SharedResource.Get("The card needs a question.") : SharedResource.Get("The card needs an answer."));
            if (t.Length > Limits.CardText)
                throw new LimitException(isQuestion
                    ? SharedResource.Get("The question can be up to {0} characters.", Limits.CardText)
                    : SharedResource.Get("The answer can be up to {0} characters.", Limits.CardText));
            return t;
        }

        private static string Normalize(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var lower = s.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
            var noPunctuation = Regex.Replace(lower, @"[^\p{L}\p{N}\s]", "");
            return Regex.Replace(noPunctuation, @"\s+", " ").Trim();
        }
    }
}
