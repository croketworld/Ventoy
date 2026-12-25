namespace Ventoy2026.SupportIso;

/// <summary>How the sending ended.</summary>
internal enum SendOutcome
{
    /// <summary>The service saved the report.</summary>
    Accepted,

    /// <summary>The service answered, but did not want the report.</summary>
    Rejected,

    /// <summary>There was no answer.</summary>
    Unreachable
}
