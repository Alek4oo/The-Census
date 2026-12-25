using System;

namespace Census.Core.Simulation
{
    /// <summary>How fast the game runs. The value is the number of game days per real second.</summary>
    public enum GameSpeed
    {
        Slow = 2,
        Normal = 5,
        Fast = 15
    }

    /// <summary>
    /// Turns real seconds into whole game days: pause, three speeds and the unfinished part of a day.
    /// Only decides how many days should pass; the caller runs GameSimulation.AdvanceDay.
    /// Not part of World, because the speed must not change what happens in the game.
    /// </summary>
    public sealed class TimeController
    {
        /// <summary>
        /// The most days one frame may run. If the computer freezes for a while, the game continues
        /// from where it was instead of jumping months ahead.
        /// </summary>
        public const int MaxDaysPerUpdate = 5;

        private double _unfinishedDays; // always less than 1 between updates

        /// <summary>A new game starts paused, so the player can look around first.</summary>
        public bool IsPaused { get; private set; } = true;

        public GameSpeed Speed { get; private set; } = GameSpeed.Slow;

        /// <summary>Raised after the pause or the speed changes, so buttons and keys always show the same.</summary>
        public event Action Changed;

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            Changed?.Invoke();
        }

        /// <summary>Changes the speed. A paused game stays paused.</summary>
        public void SetSpeed(GameSpeed speed)
        {
            if (!Enum.IsDefined(typeof(GameSpeed), speed))
                throw new ArgumentOutOfRangeException(nameof(speed), $"Unknown speed {speed}.");
            Speed = speed;
            Changed?.Invoke();
        }

        /// <summary>Call once per frame with the time since the last frame. Returns how many days to run now.</summary>
        public int Update(double realSeconds)
        {
            if (realSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(realSeconds), "Time cannot go backwards.");
            if (IsPaused)
                return 0;

            // One frame is only a small part of a day, so add the parts up until there is a whole day.
            _unfinishedDays += realSeconds * (int)Speed;
            if (_unfinishedDays >= MaxDaysPerUpdate)
            {
                _unfinishedDays = 0;
                return MaxDaysPerUpdate;
            }

            var days = (int)_unfinishedDays;
            _unfinishedDays -= days;
            return days;
        }
    }
}
