using System.Collections.Generic;
using NUnit.Framework;
using StuckShift.UI;

public sealed class LeaderboardTests
{
    [Test]
    public void Submit_SortsByScoreThenFloorThenNewest()
    {
        var model = new LeaderboardModel(10);

        model.Submit(new LeaderboardEntry { username = "a", score = 100, floor = 10, multiplier = 1, utcTicks = 1 });
        model.Submit(new LeaderboardEntry { username = "b", score = 100, floor = 20, multiplier = 1, utcTicks = 2 });
        model.Submit(new LeaderboardEntry { username = "c", score = 100, floor = 20, multiplier = 1, utcTicks = 3 });
        model.Submit(new LeaderboardEntry { username = "d", score = 250, floor = 5, multiplier = 2, utcTicks = 4 });

        Assert.That(model.Entries[0].score, Is.EqualTo(250));
        Assert.That(model.Entries[1].utcTicks, Is.EqualTo(3));
        Assert.That(model.Entries[2].utcTicks, Is.EqualTo(2));
        Assert.That(model.Entries[3].utcTicks, Is.EqualTo(1));
    }

    [Test]
    public void Submit_TrimsToTopTen()
    {
        var model = new LeaderboardModel(3);

        int firstRank = model.Submit(new LeaderboardEntry { username = "a", score = 300, floor = 30, utcTicks = 1 });
        int secondRank = model.Submit(new LeaderboardEntry { username = "b", score = 200, floor = 20, utcTicks = 2 });
        int thirdRank = model.Submit(new LeaderboardEntry { username = "c", score = 100, floor = 10, utcTicks = 3 });
        int droppedRank = model.Submit(new LeaderboardEntry { username = "d", score = 50, floor = 5, utcTicks = 4 });

        Assert.That(firstRank, Is.EqualTo(1));
        Assert.That(secondRank, Is.EqualTo(2));
        Assert.That(thirdRank, Is.EqualTo(3));
        Assert.That(droppedRank, Is.EqualTo(0));
        Assert.That(model.Entries.Count, Is.EqualTo(3));
        Assert.That(model.Entries[2].score, Is.EqualTo(100));
    }

    [Test]
    public void Store_SerializesAndDeserializesEntries()
    {
        var entries = new List<LeaderboardEntry>
        {
            new LeaderboardEntry { username = "Alice", score = 500, floor = 50, multiplier = 4, utcTicks = 9 },
            new LeaderboardEntry { username = "Bob", score = 250, floor = 25, multiplier = 2, utcTicks = 7 }
        };

        string json = LeaderboardStore.SerializeEntries(entries);
        List<LeaderboardEntry> roundTrip = LeaderboardStore.DeserializeEntries(json);

        Assert.That(roundTrip.Count, Is.EqualTo(2));
        Assert.That(roundTrip[0].username, Is.EqualTo("Alice"));
        Assert.That(roundTrip[0].score, Is.EqualTo(500));
        Assert.That(roundTrip[0].multiplier, Is.EqualTo(4));
        Assert.That(roundTrip[1].floor, Is.EqualTo(25));
    }

    [Test]
    public void Submit_KeepsOnlyBestRunPerUsername()
    {
        var model = new LeaderboardModel(10);

        int firstRank = model.Submit(new LeaderboardEntry { username = "Alice", score = 100, floor = 10, multiplier = 1, utcTicks = 1 });
        int worseRank = model.Submit(new LeaderboardEntry { username = "alice", score = 90, floor = 50, multiplier = 1, utcTicks = 2 });
        int betterRank = model.Submit(new LeaderboardEntry { username = "Alice", score = 120, floor = 8, multiplier = 1, utcTicks = 3 });

        Assert.That(firstRank, Is.EqualTo(1));
        Assert.That(worseRank, Is.EqualTo(0));
        Assert.That(betterRank, Is.EqualTo(1));
        Assert.That(model.Entries.Count, Is.EqualTo(1));
        Assert.That(model.Entries[0].score, Is.EqualTo(120));
        Assert.That(model.Entries[0].username, Is.EqualTo("Alice"));
    }
}
