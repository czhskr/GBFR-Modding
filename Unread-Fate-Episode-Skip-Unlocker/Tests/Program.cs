using FateSkip;
using System.Runtime.InteropServices;

int checks = 0;
void Check(bool condition, string name) { if (!condition) throw new Exception(name); checks++; }
const uint guide = 0x4EA41E80, input = 0x635542C2, fate = 0x2EE0D215;
foreach (var id in new[] { guide, input })
{
    Check(FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, 0x14, 1), "unread gate");
    Check(FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, 0x97E68AF6, 0x15, 1), "another valid episode");
    Check(FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, 0x14, 1), "cancel/reopen is repeatable");
    Check(!FateSkipPolicy.ShouldOverride(false, 3, id, 0, 0, fate, 0x14, 1), "suspended");
    foreach (var result in new[] { 0, 1, 2, 4, -1 })
        Check(!FateSkipPolicy.ShouldOverride(true, result, id, 0, 0, fate, 0x14, 1), "preserve other results/replay");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, 0, fate, 0x14, 1), "other enum");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 1, fate, 0x14, 1), "inverse gate");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, 0x1E, 1), "already read");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, null, 1), "missing record");
    foreach (var invalid in new uint[] { 0, uint.MaxValue, 0x887AE0B0 })
        Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, invalid, 0x14, 1), "invalid episode ID");
}
foreach (var id in new uint[] { 0x241B3591, 0x3C59730F, 0x2A6E05BB, 0 })
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, 0x14, 1), "unrelated condition");
Check(FateSkipPolicy.ShouldOverride(true, 3, 0x3F680589, 1, 0, 0xA845C754, 0x16, 2), "post-battle skip input");
foreach (var (id, invert) in new (uint, byte)[] { (0x241B3591, 0), (0x6A6E5D87, 1), (0x3F680589, 0), (0x37DA5A3E, 1) })
{
    Check(FateSkipPolicy.IsTarget(id), "post-battle target");
    foreach (byte value in new byte[] { 0x16, 0x17 })
        Check(FateSkipPolicy.ShouldOverride(true, 3, id, 1, invert, fate, value, 2), "incomplete post-battle dialogue");
    foreach (byte? value in new byte?[] { 0, 0x14, 0x1C, 0x1E, 0x1F, 0xFF, null })
        Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, invert, fate, value, 2), "post-battle progress guard");
    foreach (uint phase in new uint[] { 0, 1, 3, uint.MaxValue })
        Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, invert, fate, 0x16, phase), "post-battle phase guard");
    foreach (uint state in new uint[] { 0, 2, 3 })
        Check(!FateSkipPolicy.ShouldOverride(true, 3, id, state, invert, fate, 0x16, 2), "post-battle enum guard");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, (byte)(1 - invert), fate, 0x16, 2), "post-battle polarity guard");
    Check(!FateSkipPolicy.ShouldOverride(false, 3, id, 1, invert, fate, 0x16, 2), "post-battle suspended");
    foreach (int result in new[] { -1, 0, 1, 2, 4 })
        Check(!FateSkipPolicy.ShouldOverride(true, result, id, 1, invert, fate, 0x16, 2), "post-battle preserves native result");
    foreach (uint invalid in new uint[] { 0, uint.MaxValue, 0x887AE0B0 })
        Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, invert, invalid, 0x16, 2), "post-battle invalid episode");
}
foreach (uint id in new uint[] { guide, input })
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 0, 0, fate, 0x14, 2), "pre-battle gate cannot cross phases");
foreach (uint id in new uint[] { 0, 0x3C59730F, 0x2A6E05BB, 0x3C6B4FEA, 0x750884FD })
{
    Check(!FateSkipPolicy.IsTarget(id), "unverified gate is not targeted");
    Check(!FateSkipPolicy.ShouldOverride(true, 3, id, 1, 0, fate, 0x16, 2), "unverified gate preserved");
}
byte[] prefix = [86, 87, 83, 72, 131, 236, 48];
Check(BuildGuard.Matches(BuildGuard.ExpectedSha256, prefix), "supported build");
Check(!BuildGuard.Matches(new string('0', 64), prefix), "wrong build");
Check(!BuildGuard.Matches(BuildGuard.ExpectedSha256, [0xE9, 87, 83, 72, 131, 236, 48]), "existing hook");
Check(!BuildGuard.Matches(BuildGuard.ExpectedSha256, []), "missing prefix");
Check(BuildGuard.CanReadEvaluator(BuildGuard.ExpectedSha256, 0x8000000), "supported image size");
Check(!BuildGuard.CanReadEvaluator(new string('0', 64), 0x8000000), "reject hash before memory read");
Check(!BuildGuard.CanReadEvaluator(BuildGuard.ExpectedSha256, 1024), "reject out-of-module address");
using (var memory = new Fixture())
{
    Check(NativeState.TryGetFateState(memory.Manager, out var id, out var flags, out _) && id == fate && flags == 0x14, "native lookup");
    Check(Marshal.ReadByte(memory.Record, 4) == 0x14, "reader never writes flags");
    Marshal.WriteInt32(memory.Manager, 0x1B08, 7);
    Marshal.WriteIntPtr(memory.Buckets, 5 * 16, memory.Node);
    Marshal.WriteIntPtr(memory.Buckets, 5 * 16 + 8, memory.Node);
    Check(NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "masked bucket index");
    Marshal.WriteInt32(memory.Manager, 0x1B08, 0);
    Marshal.WriteByte(memory.Record, 4, 0x1E);
    Check(NativeState.TryGetFateState(memory.Manager, out _, out var readFlags, out _) && readFlags == 0x1E, "reader preserves completed flags for policy");
    Marshal.WriteByte(memory.Record, 4, 0x14);
    Marshal.WriteInt32(memory.Manager, 0x1B38, 3);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "non-story state");
    Marshal.WriteInt32(memory.Manager, 0x1B38, 1);
    Marshal.WriteIntPtr(memory.Node, 24, 0);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "null record");
    Marshal.WriteIntPtr(memory.Node, 24, memory.Record);
    Marshal.WriteInt32(memory.Record, 0, unchecked((int)0xDEADBEEF));
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "record identity mismatch");
    Marshal.WriteInt32(memory.Record, 0, unchecked((int)fate));
    // The tail is a collision; follow +8 to the matching head node.
    Marshal.WriteInt32(memory.Collision, 16, unchecked((int)0xDEADBEEF));
    Marshal.WriteIntPtr(memory.Collision, 8, memory.Node);
    Marshal.WriteIntPtr(memory.Buckets, 8, memory.Collision);
    Check(NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "collision chain");
    Marshal.WriteInt32(memory.Node, 16, unchecked((int)0xDEADBEEF));
    Marshal.WriteIntPtr(memory.Node, 8, memory.Collision);
    Marshal.WriteIntPtr(memory.Buckets, 0, memory.Sentinel);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "cycle is bounded");
    Marshal.WriteIntPtr(memory.Buckets, 8, memory.Sentinel);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "empty bucket");
}
using (var memory = new Fixture())
{
    Marshal.WriteInt32(memory.Manager, 0x1B38, 2);
    Marshal.WriteByte(memory.Record, 4, 0x16);
    Check(NativeState.TryGetFateState(memory.Manager, out var id, out var flags, out var phase) &&
        id == fate && flags == 0x16 && phase == 2, "post-battle native state");
    Check(FateSkipPolicy.ShouldOverride(true, 3, 0x3F680589, 1, 0, id, flags, phase), "native post-battle input gate");
    Check(Marshal.ReadByte(memory.Record, 4) == 0x16, "post-battle reader never writes flags");
    Marshal.WriteByte(memory.Record, 4, 0x1E);
    Check(NativeState.TryGetFateState(memory.Manager, out id, out flags, out phase) &&
        !FateSkipPolicy.ShouldOverride(true, 3, 0x3F680589, 1, 0, id, flags, phase), "completion ends override");
    Marshal.WriteInt32(memory.Manager, 0x1B08, int.MaxValue);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "invalid bucket mask rejected");
    Marshal.WriteInt32(memory.Manager, 0x1B08, 0);
    Marshal.WriteIntPtr(memory.Manager, 0x1AF0, 0);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "null buckets rejected");
    Marshal.WriteIntPtr(memory.Manager, 0x1AF0, memory.Buckets);
    Marshal.WriteIntPtr(memory.Manager, 0x1AE0, 0);
    Check(!NativeState.TryGetFateState(memory.Manager, out _, out _, out _), "null sentinel rejected");
}
Check(!NativeState.TryGetFateState(0, out _, out _, out _), "null manager");
Console.WriteLine($"PASS: {checks} checks");

sealed class Fixture : IDisposable
{
    readonly List<nint> allocations = [];
    public nint Manager, Node, Collision, Sentinel, Buckets, Record;
    nint Allocate(int size) { var p = Marshal.AllocHGlobal(size); Marshal.Copy(new byte[size], 0, p, size); allocations.Add(p); return p; }
    public Fixture()
    {
        Manager = Allocate(0x1C50); Node = Allocate(40); Collision = Allocate(40);
        Sentinel = Allocate(40); Buckets = Allocate(128); Record = Allocate(8);
        Marshal.WriteInt32(Manager, 0x1B30, unchecked((int)0x2EE0D215));
        Marshal.WriteInt32(Manager, 0x1B38, 1);
        Marshal.WriteIntPtr(Manager, 0x1AE0, Sentinel); Marshal.WriteIntPtr(Manager, 0x1AF0, Buckets);
        Marshal.WriteIntPtr(Buckets, Node); Marshal.WriteIntPtr(Buckets, 8, Node);
        Marshal.WriteInt32(Node, 16, unchecked((int)0x2EE0D215)); Marshal.WriteIntPtr(Node, 24, Record);
        Marshal.WriteInt32(Record, 0, unchecked((int)0x2EE0D215));
        Marshal.WriteByte(Record, 4, 0x14);
    }
    public void Dispose() { foreach (var p in allocations) Marshal.FreeHGlobal(p); }
}
