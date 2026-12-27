using System;
using System.Collections.Generic;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The only way to change the world from outside Core. Checks each command, runs it at once
    /// (so it also works while the game is paused) and remembers it.
    /// </summary>
    public sealed class CommandProcessor
    {
        private readonly World _world;
        private readonly List<CommandRecord> _history = new List<CommandRecord>();

        /// <summary>
        /// Every accepted command with its day, oldest first. The same seed and the same history
        /// give the same game.
        /// </summary>
        public IReadOnlyList<CommandRecord> History { get; }

        /// <summary>Raised after a command has changed the world, so the UI can refresh even while paused.</summary>
        public event Action CommandExecuted;

        public CommandProcessor(World world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            History = _history.AsReadOnly();
        }

        /// <summary>Runs the command if it is allowed. A refused command changes nothing.</summary>
        public CommandResult Submit(ICommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            var result = command.Validate(_world);
            if (!result.Success)
                return result;

            command.Execute(_world);
            _history.Add(new CommandRecord(_world.Clock.DayNumber, command));
            CommandExecuted?.Invoke();
            return result;
        }
    }

    /// <summary>A command that was executed and the day on which it happened.</summary>
    public sealed class CommandRecord
    {
        public int Day { get; }

        public ICommand Command { get; }

        public CommandRecord(int day, ICommand command)
        {
            Day = day;
            Command = command;
        }
    }
}
