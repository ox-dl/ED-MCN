using System;

namespace ED_MCN.Services.Ui;

public interface IUiDispatcher
{
    void Invoke(Action action);
}
