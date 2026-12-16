namespace TwoEars.Core;

public sealed record AudioOutputDevice(string Id, string Name, bool IsDefault)
{
    public override string ToString() => Name;
}
