using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ED_MCN.Models;
using ED_MCN.Services.Journal.Dto;

namespace ED_MCN.Services.Journal;

/// <summary>
/// The MaxJumpRange of the journal is no use here: it is for an empty hold and a nearly empty tank, and
/// it sometimes leaves out a Guardian booster that is powered.
/// Drive data: https://github.com/EDCD/coriolis-data
/// </summary>
internal static class JumpRangeCalculator
{
    private const string DriveSlot = "FrameShiftDrive";
    private const string MassModifier = "FSDOptimalMass";
    private const string FuelModifier = "MaxFuelPerJump";

    private static readonly Regex DrivePattern = new(
        @"^int_hyperdrive_(?<sco>overcharge_)?size(?<size>\d)_class(?<class>\d)(?<mk2>.*_mkii)?",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex BoosterPattern = new(
        @"^int_guardianfsdbooster_size(?<size>\d)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Fuel multiplier for classes 1 to 5.</summary>
    private static readonly double[] StandardMultipliers = [0.011, 0.010, 0.008, 0.010, 0.012];
    private static readonly double[] OverchargeMultipliers = [0.008, 0.012, 0.012, 0.012, 0.013];

    /// <summary>Optimal mass and fuel per jump, per drive size, for classes 1 to 5.</summary>
    private static readonly Dictionary<int, (double Mass, double Fuel)[]> StandardDrives = new()
    {
        [2] = [(48, 0.6), (54, 0.6), (60, 0.6), (75, 0.8), (90, 0.9)],
        [3] = [(80, 1.2), (90, 1.2), (100, 1.2), (125, 1.5), (150, 1.8)],
        [4] = [(280, 2), (315, 2), (350, 2), (437.5, 2.5), (525, 3)],
        [5] = [(560, 3.3), (630, 3.3), (700, 3.3), (875, 4.1), (1050, 5)],
        [6] = [(960, 5.3), (1080, 5.3), (1200, 5.3), (1500, 6.6), (1800, 8)],
        [7] = [(1440, 8.5), (1620, 8.5), (1800, 8.5), (2250, 10.6), (2700, 12.8)],
    };

    /// <summary>Same for the SCO drives.</summary>
    private static readonly Dictionary<int, (double Mass, double Fuel)[]> OverchargeDrives = new()
    {
        [2] = [(60, 0.6), (90, 0.9), (90, 0.9), (90, 0.9), (100, 1)],
        [3] = [(100, 1.2), (150, 1.8), (150, 1.8), (150, 1.8), (167, 1.9)],
        [4] = [(350, 2), (525, 3), (525, 3), (525, 3), (585, 3.2)],
        [5] = [(700, 3.3), (1050, 5), (1050, 5), (1050, 5), (1175, 5.2)],
        [6] = [(1200, 5.3), (1800, 8), (1800, 8), (1800, 8), (2000, 8.3)],
        [7] = [(1800, 8.5), (2700, 12.8), (2700, 12.8), (2700, 12.8), (3000, 13.1)],
        [8] = [(2800, 13.6), (4200, 20.4), (4200, 20.4), (4200, 20.4), (4670, 20.7)],
    };

    private static readonly Drive OverchargeMk2 = new(4670, 6.8, 0.011, 2.5025);

    /// <summary>Light years added by a Guardian FSD booster of size 1 to 5, whatever the mass.</summary>
    private static readonly double[] BoosterLy = [4, 6, 7.75, 9.25, 10.5];

    /// <summary>Null when the ship has no known drive.</summary>
    public static JumpRange? Calculate(LoadoutDto loadout)
    {
        var module = loadout.Modules.FirstOrDefault(module => module.Slot == DriveSlot);
        if (module is null || loadout.UnladenMass <= 0 || FindDrive(module.Item) is not { } drive) return null;

        var mass = GetModifier(module, MassModifier) ?? drive.OptimalMass;
        var fuel = GetModifier(module, FuelModifier) ?? drive.FuelPerJump;
        var thrust = mass * Math.Pow(fuel / drive.Multiplier, 1 / drive.Power);
        var booster = loadout.Modules.Where(other => other.On).Sum(GetBoosterLy);

        var emptyMass = loadout.UnladenMass + (loadout.FuelCapacity?.Main ?? 0);
        var fullMass = emptyMass + (loadout.CargoCapacity ?? 0);
        return new JumpRange(thrust / emptyMass + booster, thrust / fullMass + booster);
    }

    private static Drive? FindDrive(string item)
    {
        var match = DrivePattern.Match(item);
        if (!match.Success) return null;
        if (match.Groups["mk2"].Success) return OverchargeMk2;

        var isOvercharge = match.Groups["sco"].Success;
        var size = int.Parse(match.Groups["size"].Value);
        var index = int.Parse(match.Groups["class"].Value) - 1;
        if (!(isOvercharge ? OverchargeDrives : StandardDrives).TryGetValue(size, out var drives)) return null;
        if (index < 0 || index >= drives.Length) return null;

        var multipliers = isOvercharge ? OverchargeMultipliers : StandardMultipliers;
        return new Drive(drives[index].Mass, drives[index].Fuel, multipliers[index], 2 + 0.15 * (size - 2));
    }

    /// <summary>Value after engineering, or null when that property was left alone.</summary>
    private static double? GetModifier(ModuleDto module, string label) =>
        module.Engineering?.Modifiers.FirstOrDefault(modifier => modifier.Label == label)?.Value;

    private static double GetBoosterLy(ModuleDto module)
    {
        var match = BoosterPattern.Match(module.Item);
        if (!match.Success) return 0;

        var index = int.Parse(match.Groups["size"].Value) - 1;
        return index >= 0 && index < BoosterLy.Length ? BoosterLy[index] : 0;
    }

    private sealed record Drive(double OptimalMass, double FuelPerJump, double Multiplier, double Power);
}
