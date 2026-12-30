namespace ED_MCN.Services.Game;

/// <summary>Locates the files Elite Dangerous writes locally.</summary>
public interface IGameFileLocator
{
    /// <summary>Folder holding Journal.*.log, Market.json, Cargo.json, ...</summary>
    string JournalDirectory { get; }

    string MarketFilePath { get; }

    bool DirectoryExists { get; }
}
