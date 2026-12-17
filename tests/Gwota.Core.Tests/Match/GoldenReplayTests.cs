namespace Gwota.Core.Tests.Match;

/// <summary>
/// Locks the engine and AI behaviour: each seeded match must replay to exactly the same commands, events and states.
/// A change here means a gameplay change; refactors and optimisations must keep these values.
/// </summary>
public class GoldenReplayTests
{
    private static readonly ulong[] Expected =
    [
        0x2B21FB5A79AD76CC, 0x3BA7B9F94200E171, 0x82AB5ADDC83B9427, 0xFF07C3D1E7B3BD7F, 0x42EDC2E4333330A0,
        0x6D17056FA3257436, 0x1AC12C288ACEC87E, 0x4C82241C6125794B, 0x6087C2256E3E1FB1, 0x34F3641A4C1220FA,
        0xAFAE63EA2ED3D22A, 0x2A09FB78F07C664E, 0x6690820F74231B79, 0xBB667F7E3C3A8338, 0x1CBBA577B8E4B72D,
        0x192A2F95419EA58D, 0xFCB46580E51CE329, 0x0FFF1462FDF6C700, 0x2566D9521572A1D0, 0x24BF107ABB7D9FB1,
        0x26706617B7D5DD7A, 0x56E04548B03BF8CF, 0xFEFB10F6989BC112, 0xCE8261715F1E1313, 0x8BECAAD2785DE8DE,
        0x9534023205E7769E, 0x07E6B1A90C2E85FB, 0x79B15D09DAFCAC1A, 0x48EBAEF13593BDB0, 0x80C2CD06FEC30DCC,
    ];

    [Fact]
    public void Seeded_matches_replay_identically()
    {
        var actual = Enumerable.Range(1, 30).Select(seed => Replay.Fingerprint((ulong)seed)).ToArray();

        actual.ShouldBe(Expected, $"Fingerprints: [{string.Join(", ", actual.Select(v => $"0x{v:X16}"))}]");
    }

    [Fact]
    public void Replays_are_deterministic() => Replay.Fingerprint(7).ShouldBe(Replay.Fingerprint(7));

    [Fact]
    public void Simulating_on_a_clone_never_changes_the_original()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            Replay.Fingerprint(seed, (engine, command) =>
            {
                var before = StateChecksum.Compute(engine.State);
                engine.Clone().Apply(command).IsSuccess.ShouldBeTrue();
                StateChecksum.Compute(engine.State).ShouldBe(before);
            });
        }
    }

    [Fact]
    public void A_clone_replays_the_same_future_as_the_original()
    {
        var (engine, _, _) = Replay.Setup(3);
        var clone = engine.Clone();
        var random = new RandomController(99);
        var mirror = new RandomController(99);

        while (!engine.IsFinished)
        {
            var seat = engine.State.SeatToAct!.Value;
            engine.Apply(random.Decide(engine, seat)).IsSuccess.ShouldBeTrue();
            clone.Apply(mirror.Decide(clone, seat)).IsSuccess.ShouldBeTrue();
            StateChecksum.Compute(clone.State).ShouldBe(StateChecksum.Compute(engine.State));
        }
    }
}
