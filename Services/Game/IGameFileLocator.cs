namespace ED_MCN.Services.Game;

public interface IGameFileLocator
{
    string JournalDirectory { get; }

    string MarketFilePath { get; }

    bool DirectoryExists { get; }
}
