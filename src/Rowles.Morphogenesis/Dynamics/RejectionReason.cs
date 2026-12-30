namespace Rowles.Morphogenesis.Dynamics;

/// <summary>Why a copy attempt was rejected.</summary>
public enum RejectionReason
{
    /// <summary>The attempt was not rejected.</summary>
    None,

    /// <summary>The source site was outside a lattice with walls.</summary>
    FixedWall,

    /// <summary>The copy would have removed the last site of a cell.</summary>
    FinalSite,

    /// <summary>The copy would have split a cell.</summary>
    Disconnected,

    /// <summary>The copy raised the energy and the random draw did not accept it.</summary>
    Metropolis
}
