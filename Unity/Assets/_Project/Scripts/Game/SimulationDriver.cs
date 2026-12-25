using Census.Core.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Census.Game
{
    /// <summary>
    /// Connects Unity's time to the simulation: every frame it asks the TimeController how many days
    /// have passed and runs them. Keys: Space = pause, 1/2/3 = speed.
    /// </summary>
    public sealed class SimulationDriver : MonoBehaviour
    {
        [SerializeField] private GameBootstrap bootstrap;

        /// <summary>Pause and speed. Buttons use this too, not only the keys.</summary>
        public TimeController GameTime { get; } = new TimeController();

        private GameSimulation _simulation;

        private void Start()
        {
            if (bootstrap == null)
                bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null || bootstrap.Simulation == null)
            {
                Debug.LogError("SimulationDriver: there is no simulation, time will not run.");
                enabled = false;
                return;
            }

            _simulation = bootstrap.Simulation;
        }

        private void Update()
        {
            ReadKeys(Keyboard.current);

            // unscaledDeltaTime: the game has its own pause and speeds, Unity's timeScale is not used.
            var days = GameTime.Update(Time.unscaledDeltaTime);
            for (var i = 0; i < days; i++)
                _simulation.AdvanceDay();
        }

        private void ReadKeys(Keyboard keyboard)
        {
            if (keyboard == null)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame) GameTime.TogglePause();
            if (keyboard.digit1Key.wasPressedThisFrame) GameTime.SetSpeed(GameSpeed.Slow);
            if (keyboard.digit2Key.wasPressedThisFrame) GameTime.SetSpeed(GameSpeed.Normal);
            if (keyboard.digit3Key.wasPressedThisFrame) GameTime.SetSpeed(GameSpeed.Fast);
        }
    }
}
