using System;
using MDS.Shared.Game;
using MDS.Shared.Logging;
using MDS.Shared.Storage;

namespace MDS.Shared.Runtime
{
    // Everything that needs the engine, made as one set, so a game clock never ends up beside a test log sink.
    public interface IRuntime
    {
        ILogSink CreateLogSink();

        IClock CreateClock();

        IGround CreateGround(ModLog log);

        IOverlayDrawer CreateOverlayDrawer(ModLog log);

        Random CreateRandom();

        ISettingsStore CreatePrefsStore();

        // Null on a client, and on a server until the mod's [ServerOnly] part has loaded.
        IServerFiles ServerFiles { get; }
    }
}
