using Engine;

using Unnamed;
using Unnamed.Enums;
using Unnamed.Utils;

using App<GameState, GameAction> app = new(new AppSettings<GameAction>
{
    Title = "Unnamed",
    WindowSize = (500, 500),
    UiReferenceResolution = (500, 500),
    Keys = Controls.KeyBindings,
    MouseButtons = Controls.MouseBindings
});

Game game = new(app);
game.LoadLevel(1, PlayerScoreConstants.InitialValue);
app.Run();