using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ED_MCN.Services.Game;

/// <summary>Saved Games has no Environment.SpecialFolder, hence SHGetKnownFolderPath.</summary>
public sealed class SavedGamesFileLocator : IGameFileLocator
{
    private static readonly Guid SavedGamesFolderId = new("4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4");

    public SavedGamesFileLocator()
    {
        JournalDirectory = Path.Combine(GetSavedGamesPath(), "Frontier Developments", "Elite Dangerous");
    }

    public string JournalDirectory { get; }

    public string MarketFilePath => Path.Combine(JournalDirectory, "Market.json");

    public bool DirectoryExists => Directory.Exists(JournalDirectory);

    private static string GetSavedGamesPath()
    {
        if (SHGetKnownFolderPath(SavedGamesFolderId, 0, IntPtr.Zero, out var path) == 0)
        {
            try
            {
                return Marshal.PtrToStringUni(path) ?? FallbackSavedGamesPath();
            }
            finally
            {
                Marshal.FreeCoTaskMem(path);
            }
        }

        return FallbackSavedGamesPath();
    }

    private static string FallbackSavedGamesPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);
}
