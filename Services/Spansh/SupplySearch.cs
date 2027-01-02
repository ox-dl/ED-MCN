using System;
using System.Collections.Generic;
using ED_MCN.Models;

namespace ED_MCN.Services.Spansh;

public enum SupplySearchStatus
{
    /// <summary>The search went through, even if it found nothing.</summary>
    Completed,

    /// <summary>Spansh is unreachable, too slow or out of order.</summary>
    NoAnswer,

    /// <summary>Spansh rejects the request, as it does for some star systems.</summary>
    Refused,
}

/// <summary>Sources are nearest first, and empty unless the search is completed.</summary>
public sealed record SupplySearch(SupplySearchStatus Status, IReadOnlyList<SupplySource> Sources)
{
    public static SupplySearch NoAnswer { get; } = new(SupplySearchStatus.NoAnswer, Array.Empty<SupplySource>());

    public static SupplySearch Refused { get; } = new(SupplySearchStatus.Refused, Array.Empty<SupplySource>());

    public static SupplySearch Completed(IReadOnlyList<SupplySource> sources) =>
        new(SupplySearchStatus.Completed, sources);
}
