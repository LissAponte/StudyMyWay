namespace StudyMyWay.Components.Model
{
    // App-wide limits, kept in one place so the forms, the services and the unit tests all agree.
    public static class Limits
    {
        // Every one-line text box: room names, titles, to-dos, goals, descriptions.
        public const int TextBox = 30;

        // The body of a note.
        public const int NoteContent = 500;

        public const int TrackersPerRoom = 20;

        public const int NotesPerRoom = 50;

        // Due dates must fall within this many years before or after the current year.
        public const int DueDateYears = 10;

        // Flashcards: cards in one deck, length of a question or answer, and decks per account.
        public const int CardsPerDeck = 20;

        public const int CardText = 200;

        public const int DecksPerUser = 50;

        // Shortens text to a limit, e.g. a file title made from a long file name.
        public static string Clip(string text, int max = TextBox)
        {
            text = text.Trim();
            return text.Length <= max ? text : text[..max].TrimEnd();
        }
    }

    // Thrown by a service when a save would break one of the limits.
    // Its Message is written for the user and shown on the page.
    public sealed class LimitException : Exception
    {
        public LimitException(string message) : base(message) { }
    }
}
