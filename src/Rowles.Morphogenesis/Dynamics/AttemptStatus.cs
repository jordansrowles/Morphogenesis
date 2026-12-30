namespace Rowles.Morphogenesis.Dynamics;

/// <summary>The outcome of a copy attempt.</summary>
public enum AttemptStatus
{
    /// <summary>Both sites already belonged to the same cell, or both to the medium.</summary>
    NoOp,

    /// <summary>The copy was not allowed or not accepted. The lattice did not change.</summary>
    Rejected,

    /// <summary>The target site changed.</summary>
    Accepted
}
