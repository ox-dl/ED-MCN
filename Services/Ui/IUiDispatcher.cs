using System;

namespace ED_MCN.Services.Ui;

/// <summary>Marshals work onto the UI thread, keeping view models testable.</summary>
public interface IUiDispatcher
{
    void Invoke(Action action);
}
