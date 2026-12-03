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

        [TestMethod]
        public void ExtraSpacesInsideAnswerAreIgnored()
        {
            Assert.IsTrue(DeckService.IsCorrect("New York", "new   york"));
        }

        [TestMethod]
        public void PunctuationOnlyAnswerIsNotCorrect()
        {
            Assert.IsFalse(DeckService.IsCorrect("Paris", "!!!"));
        }

        [TestMethod]
        public void PartAnswerIsNotCorrect()
        {
            Assert.IsFalse(DeckService.IsCorrect("Mitochondria", "Mito"));
        }

        [TestMethod]
        public void ScoreIsRounded()
        {
            var card = new Flashcard { Question = "Q", Answer = "A" };
            var deck = new FlashcardDeck { Cards = { card } };
            var progress = new DeckProgress { Cards = { new CardProgress { CardId = card.Id, Seen = 3, Correct = 2, LastCorrect = true } } };
            Assert.AreEqual(67, DeckStats.From(deck, progress).Percent);
        }

        [TestMethod]
        public void CardAt80PercentIsLearned()
        {
            var card = new Flashcard { Question = "Q", Answer = "A" };
            var deck = new FlashcardDeck { Cards = { card } };
            var progress = new DeckProgress { Cards = { new CardProgress { CardId = card.Id, Seen = 5, Correct = 4, LastCorrect = true } } };
            Assert.AreEqual(0, DeckStats.From(deck, progress).NeedsStudy.Count);
        }

        [TestMethod]
        public void CardBelow80PercentNeedsStudy()
        {
            var card = new Flashcard { Question = "Q", Answer = "A" };
            var deck = new FlashcardDeck { Cards = { card } };
            var progress = new DeckProgress { Cards = { new CardProgress { CardId = card.Id, Seen = 4, Correct = 3, LastCorrect = true } } };
            Assert.AreEqual(1, DeckStats.From(deck, progress).NeedsStudy.Count);
        }

        [TestMethod]
        public void WorstCardIsFirstToStudy()
        {
            var bad = new Flashcard { Question = "Bad", Answer = "A" };
            var worse = new Flashcard { Question = "Worse", Answer = "B" };
            var deck = new FlashcardDeck { Cards = { bad, worse } };
            var progress = new DeckProgress
            {
                Cards =
                {
                    new CardProgress { CardId = bad.Id, Seen = 2, Correct = 1, LastCorrect = false },
                    new CardProgress { CardId = worse.Id, Seen = 2, Correct = 0, LastCorrect = false },
                }
            };
            Assert.AreEqual(worse.Id, DeckStats.From(deck, progress).NeedsStudy[0].Card.Id);
        }

        [TestMethod]
        public void LastQuizIsTheMostRecent()
        {
            var deck = new FlashcardDeck();
            var progress = new DeckProgress
            {
                Attempts =
                {
                    new QuizAttempt { Total = 5, Correct = 1 },
                    new QuizAttempt { Total = 5, Correct = 4 },
                }
            };
            Assert.AreEqual(4, DeckStats.From(deck, progress).LastQuiz!.Correct);
        }

        [TestMethod]
        public void NoQuizzesMeansNoLastQuiz()
        {
            Assert.IsNull(DeckStats.From(new FlashcardDeck(), null).LastQuiz);
        }

        [TestMethod]
        public void CardPercentIsRightOverSeen()
        {
            var item = new StudyItem(new Flashcard(), Seen: 4, Correct: 1);
            Assert.AreEqual(25, item.Percent);
        }

        [TestMethod]
        public void UnseenCardPercentIsZero()
        {
            Assert.AreEqual(0, new StudyItem(new Flashcard(), Seen: 0, Correct: 0).Percent);
        }

        [TestMethod]
        public void NewCardsGetDifferentIds()
        {
            Assert.AreNotEqual(new Flashcard().Id, new Flashcard().Id);
        }
    }
}
