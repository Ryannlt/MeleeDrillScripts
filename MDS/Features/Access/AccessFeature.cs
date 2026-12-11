using System;
using System.Collections;
using System.Collections.Generic;
using MDS.Shared.Access;
using MDS.Shared.Game;
using MDS.Shared.Logging;
using MDS.Shared.Panel.Protocol;
using MDS.Shared.Storage;
using Holdfast.Modding;

namespace MDS.Features.Access
{
    // MDS keeps no groups of its own: it reads the cfgs XUI writes, after load and whenever XUI's Panel.AccessVersion changes.
    // Without XUI there is no cfg, so only superadmins can use MDS, as before.
    // The version is polled through the host's store, since a server isn't known to hear another mod's store writes.
    public sealed class AccessFeature : IDisposable
    {
        private const float PollSeconds = 2f;

        private readonly AccessRules _rules;
        private readonly ISettingsStore _store;
        private readonly IModNetworking _networking;
        private readonly ModLog _log;
        private readonly Rendezvous _rendezvous = new();
        private string _version = string.Empty;

        public AccessFeature(ModContext context)
        {
            _rules = context.Access.Rules;
            _networking = context.Networking;
            _log = context.Log.For("Access");
            _store = new FallbackStore(() => context.Runtime.ServerFiles is IServerFiles files ? new CfgStore(files, _log) : null, context.Runtime.CreatePrefsStore(), _log);
            context.Routines.Start(Follow(), "XUI groups");
        }

        // The routine stops with the context, and nothing else is held.
        public void Dispose()
        {
        }

        private IEnumerator Follow()
        {
            yield return null;
            Read();
            while (true)
            {
                yield return Routines.Wait(PollSeconds);
                if (VersionChanged()) Read();
            }
        }

        private bool VersionChanged()
        {
            if (_networking == null || !_rendezvous.TryFindHost(out uint host)) return false;
            if (!_networking.SessionDataStore.TryGetValue(host, PanelWire.AccessVersionKey, out byte[] value)) return false;

            string version = PanelWire.Text(value);
            if (version == _version) return false;

            _version = version;
            return true;
        }

        private void Read() => AccessFiles.ReadAll(_store, OnRead);

        private void OnRead(Dictionary<string, string> texts)
        {
            if (texts.Count == 0)
            {
                _log.Debug("XUI has written no groups, so only superadmins can use MDS.");
                return;
            }

            var problems = new List<string>();
            _rules.Book = AccessText.Read(AccessFiles.Joined(texts), problems);
            foreach (string problem in problems) _log.Warning(problem);
            _log.Info($"XUI's groups read: {_rules.Book.Groups.Count} groups, {_rules.Book.MemberCount} members.");
        }
    }
}
