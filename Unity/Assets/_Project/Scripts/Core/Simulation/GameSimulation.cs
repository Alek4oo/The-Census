using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Runs the game day by day. It has no idea how fast real time goes: Unity, the console runner
    /// or a test calls AdvanceDay whenever the next day should come.
    /// </summary>
    public sealed class GameSimulation
    {
        private readonly ISimulationSystem[] _systems;

        public World World { get; }

        /// <summary>The way for the player and the AI to change the world, between two days.</summary>
        public CommandProcessor Commands { get; }

        /// <summary>Raised at the end of every day with the new date, when the world is ready to be read.</summary>
        public event Action<DateTime> DayAdvanced;

        /// <summary>Systems with the same rate run in the order in which they are given.</summary>
        public GameSimulation(World world, IEnumerable<ISimulationSystem> systems)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            if (systems == null)
                throw new ArgumentNullException(nameof(systems));

            _systems = systems.ToArray();
            Commands = new CommandProcessor(world);
        }

        /// <summary>A new game with all the systems of the real game. Used by Unity and the console runner.</summary>
        public static GameSimulation CreateNew(ProvinceRegistry map, EconomyConfig economy, GovernorConfig governors,
            ulong seed)
        {
            return new GameSimulation(WorldFactory.CreateNew(map, economy, governors, seed), new ISimulationSystem[]
            {
                new ProductionSystem(),
                new MarketSystem(), // sells what was just produced
                new DeclarationSystem(), // the governors say what they want to be known
                new BudgetSystem(), // collects taxes for what they said, at the new prices
                new ReportSystem(), // must be the last monthly system
                new PopulationGrowthSystem(),
                new HarvestSystem(),
                new DeceptionSystem() // must be the last yearly system
            });
        }

        /// <summary>
        /// Moves the world one day forward. The order is always the same:
        /// 1. the date changes; 2. events due today; 3. daily systems; 4. monthly systems, on the 1st;
        /// 5. yearly systems, on 1 January; 6. DayAdvanced tells the UI.
        /// </summary>
        public void AdvanceDay()
        {
            World.Clock.AdvanceDay();

            while (World.Events.TryTakeDue(World.Clock.DayNumber, out var scheduledEvent))
                scheduledEvent.Apply(World);

            RunSystems(TickRate.Daily);
            if (World.Clock.IsMonthStart)
                RunSystems(TickRate.Monthly);
            if (World.Clock.IsYearStart)
                RunSystems(TickRate.Yearly);

            DayAdvanced?.Invoke(World.Clock.Date);
        }

        private void RunSystems(TickRate rate)
        {
            foreach (var system in _systems)
            {
                if (system.Rate == rate)
                    system.Tick(World);
            }
        }
    }
}
