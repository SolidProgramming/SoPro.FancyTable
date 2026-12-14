public sealed record FancyColumnLayout(string Key, double? Width = null)
{
    // Not positional, so that the constructor and Deconstruct of 1.7 stay binary compatible.
    public bool Hidden { get; init; }
}
