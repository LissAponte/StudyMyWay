namespace StudyMyWay.Components.Shared
{
    // What a "Delete all …" warning popup lists, e.g. 3 rooms, 5 files, 2 trackers.
    // Notes is the number of notes the user can choose to keep or delete (0 = no choice shown).
    public record DeleteSummary(IReadOnlyList<DeleteCount> Items, int Notes = 0)
    {
        public bool IsEmpty => Items.All(i => i.Count == 0) && Notes == 0;
    }

    public record DeleteCount(int Count, string One, string Many)
    {
        public string Label => Count == 1 ? One : Many;
    }
}
