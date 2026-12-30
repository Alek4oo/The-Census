using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// How long a report travels from each province to the capital. Couriers ride through the neighbouring
    /// provinces by the shortest way. The map does not change, so the ways are found only once.
    /// </summary>
    public sealed class CourierRoutes
    {
        private readonly Dictionary<int, int> _borders;
        private readonly int _daysPerBorder;

        public CourierRoutes(ProvinceRegistry map, GovernorConfig governors)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            if (governors == null)
                throw new ArgumentNullException(nameof(governors));

            _borders = MapDistances.BordersToNearest(map, map.All.Where(p => p.IsCapital).Select(p => p.Id));
            _daysPerBorder = governors.CourierDaysPerBorder;
        }

        /// <summary>0 for the capital itself.</summary>
        public int DaysFrom(int provinceId)
        {
            // No way by land: by ship, which is as fast as from a neighbour. No such province in the real map.
            var borders = _borders.TryGetValue(provinceId, out var found) ? found : 1;
            return borders * _daysPerBorder;
        }
    }
}
