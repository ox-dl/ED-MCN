namespace ED_MCN.Models;

/// <summary>Station or construction site the ship is docked at, market opened or not.</summary>
/// <param name="Site">Null when it is not a construction site.</param>
public sealed record DockedStation(string? StationName, string? StarSystem, ColonyProject? Site);
