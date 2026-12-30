using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The whole state of one game at one moment: the map, the rules, the date, the random generator,
    /// the waiting events, the market, the countries and the provinces. The Unity layer can read it, but only Core
    /// can change it (the setters are internal).
    /// </summary>
    public sealed class World
    {
        private readonly Dictionary<int, Country> _countriesById = new Dictionary<int, Country>();
        private readonly Dictionary<int, ProvinceState> _provincesById = new Dictionary<int, ProvinceState>();

        /// <summary>The fixed facts about the provinces.</summary>
        public ProvinceRegistry Map { get; }

        /// <summary>The balance numbers of the economy.</summary>
        public EconomyConfig Economy { get; }

        /// <summary>The rules for the governors, e.g. how much a dishonest one hides.</summary>
        public GovernorConfig Governors { get; }

        public SimClock Clock { get; }

        public DeterministicRandom Random { get; }

        /// <summary>Events waiting for their day. Empty at the start of a new game.</summary>
        public EventQueue Events { get; } = new EventQueue();

        /// <summary>The prices, and what was sold last month.</summary>
        public Market Market { get; }

        /// <summary>By how much the prices in each province differ from those of the market.</summary>
        public LocalPrices LocalPrices { get; }

        /// <summary>How long the reports from each province travel.</summary>
        public CourierRoutes CourierRoutes { get; }

        /// <summary>What the player knows. The UI reads this and not the real values.</summary>
        public KnowledgeBase Knowledge { get; }

        /// <summary>Always ordered by id, so every run visits them in the same order.</summary>
        public IReadOnlyList<Country> Countries { get; }

        /// <summary>One state per province of the map, always ordered by province id.</summary>
        public IReadOnlyList<ProvinceState> Provinces { get; }

        /// <summary>Throws ArgumentException if the countries and provinces do not fit the map.</summary>
        public World(ProvinceRegistry map, EconomyConfig economy, GovernorConfig governors, SimClock clock,
            DeterministicRandom random, IEnumerable<Country> countries, IEnumerable<ProvinceState> provinces)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            Governors = governors ?? throw new ArgumentNullException(nameof(governors));
            Market = new Market(economy);
            LocalPrices = new LocalPrices(map, economy);
            CourierRoutes = new CourierRoutes(map, governors);
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Random = random ?? throw new ArgumentNullException(nameof(random));
            if (countries == null)
                throw new ArgumentNullException(nameof(countries));
            if (provinces == null)
                throw new ArgumentNullException(nameof(provinces));

            var countryList = countries.OrderBy(c => c.Id).ToArray();
            foreach (var country in countryList)
            {
                if (_countriesById.ContainsKey(country.Id))
                    throw new ArgumentException($"Duplicate country id {country.Id}.", nameof(countries));
                _countriesById.Add(country.Id, country);
            }

            if (!_countriesById.TryGetValue(WorldFactory.OttomanEmpireId, out var player))
                throw new ArgumentException("The country of the player is missing.", nameof(countries));
            Knowledge = new KnowledgeBase(this, player);

            var provinceList = provinces.OrderBy(p => p.ProvinceId).ToArray();
            foreach (var state in provinceList)
            {
                if (_provincesById.ContainsKey(state.ProvinceId))
                    throw new ArgumentException($"Province {state.ProvinceId} has two states.", nameof(provinces));
                if (!map.TryGetById(state.ProvinceId, out _))
                    throw new ArgumentException($"Province {state.ProvinceId} is not on the map.", nameof(provinces));
                if (!_countriesById.ContainsKey(state.OwnerId))
                    throw new ArgumentException(
                        $"Province {state.ProvinceId} belongs to unknown country {state.OwnerId}.", nameof(provinces));
                if (state.Governor.NameIndex >= governors.Names.Count)
                    throw new ArgumentException(
                        $"The governor of province {state.ProvinceId} has an unknown name.", nameof(provinces));
                _provincesById.Add(state.ProvinceId, state);
            }

            foreach (var province in map.All)
            {
                if (!_provincesById.ContainsKey(province.Id))
                    throw new ArgumentException($"Province {province} has no state.", nameof(provinces));
            }

            Countries = Array.AsReadOnly(countryList);
            Provinces = Array.AsReadOnly(provinceList);
        }

        public bool TryGetCountry(int id, out Country country) => _countriesById.TryGetValue(id, out country);

        public bool TryGetProvince(int id, out ProvinceState province) => _provincesById.TryGetValue(id, out province);
    }
}
