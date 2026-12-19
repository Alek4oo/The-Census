using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Model
{
    /// <summary>
    /// All provinces of the map, looked up by id or by their colour on the ID map.
    /// Built once at start (see Data.ProvinceLoader) and never changed afterwards.
    /// </summary>
    public sealed class ProvinceRegistry
    {
        private readonly Dictionary<int, Province> _byId;
        private readonly Dictionary<int, Province> _byColor;

        public IReadOnlyList<Province> All { get; }

        public int Count => All.Count;

        public ProvinceRegistry(IEnumerable<Province> provinces)
        {
            if (provinces == null)
                throw new ArgumentNullException(nameof(provinces));

            var list = provinces.OrderBy(p => p.Id).ToArray();
            _byId = new Dictionary<int, Province>();
            _byColor = new Dictionary<int, Province>();
            foreach (var p in list)
            {
                if (_byId.ContainsKey(p.Id))
                    throw new ArgumentException($"Duplicate province id {p.Id}.", nameof(provinces));
                if (_byColor.ContainsKey(p.ColorKey))
                    throw new ArgumentException($"Duplicate province colour {p.ColorKey:X6}.", nameof(provinces));
                _byId.Add(p.Id, p);
                _byColor.Add(p.ColorKey, p);
            }
            All = Array.AsReadOnly(list);
        }

        /// <summary>Returns the province with this id. Throws if there is none.</summary>
        public Province GetById(int id)
        {
            if (_byId.TryGetValue(id, out var p))
                return p;
            throw new KeyNotFoundException($"No province with id {id}.");
        }

        public bool TryGetById(int id, out Province province) => _byId.TryGetValue(id, out province);

        /// <summary>Finds the province painted with this 0xRRGGBB colour on the ID map.</summary>
        public bool TryGetByColor(int colorKey, out Province province) => _byColor.TryGetValue(colorKey, out province);
    }
}
