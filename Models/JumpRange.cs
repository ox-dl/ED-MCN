using System;

namespace ED_MCN.Models;

/// <summary>Jump range of the ship with a full tank, in light years.</summary>
public sealed record JumpRange(double UnladenLy, double LadenLy)
{
    /// <summary>Straight line: the route plotted by the game can take a jump more.</summary>
    public static int CountJumps(double distanceLy, double rangeLy) => (int)Math.Ceiling(distanceLy / rangeLy);
}
