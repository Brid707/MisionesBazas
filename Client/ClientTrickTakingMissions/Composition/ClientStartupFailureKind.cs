namespace View.Composition
{
    /// <summary>Classifies local startup failures without exposing infrastructure details in the interface.</summary>
    internal enum ClientStartupFailureKind
    {
        Configuration,
        Storage,
        Security,
        Connection,
        Resources
    }
}
