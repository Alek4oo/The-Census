using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every 1 January each governor thinks again how much he wants to hide and moves towards it with a small
    /// step. The real population also changes only then. If the lie moved every month or jumped at once, the
    /// strange numbers would show who lies.
    /// </summary>
    public sealed class DeceptionSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Yearly;

        public void Tick(World world)
        {
            var rules = world.Governors;
            foreach (var province in world.Provinces)
            {
                var governor = province.Governor;
                var wantedPeople = LieFormula.HiddenPerMille(governor.Honesty, governor.Loyalty, rules);
                var wantedOutput = LieFormula.HiddenOutputPerMille(wantedPeople, rules, world.Random);

                governor.HiddenPopulationPerMille = MoveTowards(governor.HiddenPopulationPerMille, wantedPeople,
                    rules.PopulationStepPerMille);
                governor.HiddenOutputPerMille = MoveTowards(governor.HiddenOutputPerMille, wantedOutput,
                    rules.OutputStepPerMille);
            }
        }

        private static int MoveTowards(int current, int wanted, int maxStep)
        {
            return wanted > current
                ? Math.Min(wanted, current + maxStep)
                : Math.Max(wanted, current - maxStep);
        }
    }
}
