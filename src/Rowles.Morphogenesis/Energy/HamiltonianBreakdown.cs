namespace Rowles.Morphogenesis.Energy;

/// <summary>An energy, or a change in energy, split into its terms.</summary>
/// <param name="Contact">The contact term.</param>
/// <param name="Area">The area term.</param>
/// <param name="Perimeter">The perimeter term.</param>
public readonly record struct HamiltonianBreakdown(double Contact, double Area, double Perimeter)
{
    /// <summary>The sum of the terms.</summary>
    public double Total => Contact + Area + Perimeter;
}
