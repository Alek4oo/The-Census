namespace Census.Core.Simulation
{
    /// <summary>
    /// One action that changes the world, e.g. setting a tax. The player and the AI use the same
    /// commands. Give it to CommandProcessor.Submit; do not call Execute directly.
    /// </summary>
    public interface ICommand
    {
        /// <summary>Checks if the action is allowed right now. Must not change anything.</summary>
        CommandResult Validate(World world);

        /// <summary>Does the action. Called only after Validate has succeeded.</summary>
        void Execute(World world);
    }
}
