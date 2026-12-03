using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class FlashcardTests
    {
        [TestMethod]
        public void AnswerCheckIgnoresCapitalsPunctuationAndSpaces()
        {
            Assert.IsTrue(DeckService.IsCorrect("Mitochondria", "  mitochondria. "));
        }

        [TestMethod]
        public void WrongAnswerIsNotCorrect()
        {
            Assert.IsFalse(DeckService.IsCorrect("Paris", "London"));
        }

        [TestMethod]
        public void BlankAnswerIsNotCorrect()
        {
            Assert.IsFalse(DeckService.IsCorrect("Paris", "   "));
        }

        [TestMethod]
        public void NewDeckGetsDefaultColor()
        {
            var deck = new FlashcardDeck { Title = "Biology" };
            Assert.AreEqual(StudyRoomColors.Default, deck.Color);
        }

        [TestMethod]
        public void DeckWithNoQuizzesHasNoScore()
        {
            var deck = new FlashcardDeck { Cards = { new Flashcard { Question = "Q", Answer = "A" } } };
            var stats = DeckStats.From(deck, null);
            Assert.AreEqual(0, stats.Answered);
            Assert.AreEqual(1, stats.Unseen);
            Assert.AreEqual(0, stats.NeedsStudy.Count);
        }

        [TestMethod]
        public void ScoreIsPercentOfGoodAnswers()
        {
            var known = new Flashcard { Question = "2 + 2", Answer = "4" };
            var missed = new Flashcard { Question = "Capital of Peru", Answer = "Lima" };
            var deck = new FlashcardDeck { Cards = { known, missed } };
            var progress = new DeckProgress
            {
                Cards =
                {
                    new CardProgress { CardId = known.Id, Seen = 2, Correct = 2, LastCorrect = true },
                    new CardProgress { CardId = missed.Id, Seen = 2, Correct = 0, LastCorrect = false },
                }
            };

            var stats = DeckStats.From(deck, progress);

            Assert.AreEqual(50, stats.Percent);
            Assert.AreEqual(1, stats.NeedsStudy.Count);
            Assert.AreEqual(missed.Id, stats.NeedsStudy[0].Card.Id);
        }

        [TestMethod]
        public void LastAnswerWrongMeansNeedsStudy()
        {
            var card = new Flashcard { Question = "Q", Answer = "A" };
            var deck = new FlashcardDeck { Cards = { card } };
            var progress = new DeckProgress
            {
                Cards = { new CardProgress { CardId = card.Id, Seen = 10, Correct = 9, LastCorrect = false } }
            };

            Assert.AreEqual(1, DeckStats.From(deck, progress).NeedsStudy.Count);
        }

        [TestMethod]
        public void DeletedCardsDontCount()
        {
            var deck = new FlashcardDeck();
            var progress = new DeckProgress
            {
                Cards = { new CardProgress { CardId = "gone", Seen = 3, Correct = 0 } }
            };

            Assert.AreEqual(0, DeckStats.From(deck, progress).Answered);
        }
    }
}
