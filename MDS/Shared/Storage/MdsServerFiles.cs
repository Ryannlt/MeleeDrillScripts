using Holdfast.Modding;

namespace MDS.Shared.Storage
{
    // The mod's server part: a second IHoldfastMod that the server loads beside MDSHoldfastMod, only to hand over file access.
    [ServerOnly]
    public sealed class MdsServerFiles : IHoldfastMod
    {
        public void OnModLoaded(ModHandles handles, ModLoadReason reason) => ServerFilesSeam.Current = new ServerFiles();

        public void OnModUnloaded(ModUnloadReason reason) => ServerFilesSeam.Current = null;
    }
}
