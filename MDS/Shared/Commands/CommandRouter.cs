using System;
using System.Collections.Generic;
using MDS.Shared.Access;
using MDS.Shared.Game;
using MDS.Shared.Logging;

namespace MDS.Shared.Commands
{
    public enum HandleResult
    {
        NotMine,
        Refused,
        Ran,
    }

    // A command that isn't this mod's passes silently, which is what lets several mods share the console.
    // Every entry point goes through Handle, so the access check here covers rc and the panel alike.
    // Unlike XUI's copy, it asks XUI's groups: a group granted mds.<command> may run it without an rc login.
    public sealed class CommandRouter
    {
        public const string AdminsOnly = "Only admins, or a group given this command in XUI, can run this.";
        private const string AccessPrefix = "mds.";

        private readonly Dictionary<string, IConsoleCommand> _commands = new(StringComparer.OrdinalIgnoreCase);
        private readonly Replies _replies;
        private readonly AccessGate _access;
        private readonly ModLog _log;

        public CommandRouter(Replies replies, AccessGate access, ModLog log)
        {
            _replies = replies;
            _access = access;
            _log = log;
        }

        public IEnumerable<string> Names => _commands.Keys;

        public void Register(IConsoleCommand command)
        {
            if (_commands.ContainsKey(command.Name))
            {
                _log.Warning($"Command '{command.Name}' is already registered.");
                return;
            }

            _commands[command.Name] = command;
        }

        // The result lets the panel's door tell a refusal from a command that ran; rc ignores it.
        public HandleResult Handle(int playerId, string input)
        {
            if (!TryFind(input, out IConsoleCommand command, out string[] parameters)) return HandleResult.NotMine;

            if (!command.Validate(parameters, out string errorMessage)) return Refuse(playerId, command, errorMessage);
            if (!_access.MayRun(playerId, AccessPrefix + command.Name)) return Refuse(playerId, command, AdminsOnly);

            command.Execute(playerId, parameters);
            return HandleResult.Ran;
        }

        // An empty message means the command turned out not to be this mod's, as with another mod's rc get key.
        private HandleResult Refuse(int playerId, IConsoleCommand command, string message)
        {
            if (string.IsNullOrEmpty(message)) return HandleResult.NotMine;

            _log.Warning($"'{command.Name}' from player {playerId} refused: {message}");
            _replies.Send(playerId, message);
            return HandleResult.Refused;
        }

        private bool TryFind(string input, out IConsoleCommand command, out string[] parameters)
        {
            command = null;
            parameters = Array.Empty<string>();
            string[] parts = (input ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !_commands.TryGetValue(parts[0], out command)) return false;

            parameters = parts[1..];
            return true;
        }
    }
}
