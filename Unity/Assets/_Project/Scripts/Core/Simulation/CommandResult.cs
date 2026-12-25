namespace Census.Core.Simulation
{
    /// <summary>The answer to a command: accepted, or refused with a reason for the player.</summary>
    public sealed class CommandResult
    {
        public static readonly CommandResult Ok = new CommandResult(true, null);

        public bool Success { get; }

        /// <summary>Why the command was refused, or null if it was accepted.</summary>
        public string Error { get; }

        private CommandResult(bool success, string error)
        {
            Success = success;
            Error = error;
        }

        public static CommandResult Fail(string error) => new CommandResult(false, error);
    }
}
