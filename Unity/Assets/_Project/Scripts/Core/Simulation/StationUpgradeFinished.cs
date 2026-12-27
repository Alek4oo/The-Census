namespace Census.Core.Simulation
{
    /// <summary>The day on which the builders are ready: the station gets its new level.</summary>
    internal sealed class StationUpgradeFinished : IScheduledEvent
    {
        private readonly int _provinceId;

        public StationUpgradeFinished(int provinceId)
        {
            _provinceId = provinceId;
        }

        public void Apply(World world)
        {
            if (!world.TryGetProvince(_provinceId, out var province))
                return;

            province.Station.Level++;
            province.Station.UpgradeDoneDay = null;
        }
    }
}
