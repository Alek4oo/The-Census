using System;
using System.Globalization;
using Census.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Game.UI
{
    /// <summary>
    /// The bar with the date, the pause button and the three speeds (TopBar.uxml). It only shows the time
    /// and passes clicks to the TimeController; SimulationDriver is the one that runs the days.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TopBarController : MonoBehaviour
    {
        private const string ActiveClass = "top-bar__button--active";

        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private SimulationDriver driver;

        private GameSimulation _simulation;
        private TimeController _time;
        private Label _date;
        private Button _pause;
        private Button _speed1;
        private Button _speed2;
        private Button _speed3;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _date = root.Q<Label>("date");
            _pause = root.Q<Button>("pause");
            _speed1 = root.Q<Button>("speed-1");
            _speed2 = root.Q<Button>("speed-2");
            _speed3 = root.Q<Button>("speed-3");

            if (_date == null || _pause == null || _speed1 == null || _speed2 == null || _speed3 == null)
            {
                Debug.LogError("TopBarController: TopBar.uxml is missing an element.");
                enabled = false;
                return;
            }

            if (bootstrap == null)
                bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (driver == null)
                driver = FindAnyObjectByType<SimulationDriver>();
            if (bootstrap == null || bootstrap.Simulation == null || driver == null)
            {
                Debug.LogError("TopBarController: there is no simulation to show.");
                enabled = false;
                return;
            }

            _simulation = bootstrap.Simulation;
            _time = driver.GameTime;

            _simulation.DayAdvanced += ShowDate;
            _time.Changed += ShowSpeed;
            _pause.clicked += _time.TogglePause;
            _speed1.clicked += SetSlow;
            _speed2.clicked += SetNormal;
            _speed3.clicked += SetFast;

            ShowDate(_simulation.World.Clock.Date);
            ShowSpeed();
        }

        private void OnDisable()
        {
            if (_simulation == null)
                return; // OnEnable stopped before subscribing

            _simulation.DayAdvanced -= ShowDate;
            _time.Changed -= ShowSpeed;
            _pause.clicked -= _time.TogglePause;
            _speed1.clicked -= SetSlow;
            _speed2.clicked -= SetNormal;
            _speed3.clicked -= SetFast;
            _simulation = null;
        }

        private void SetSlow() => _time.SetSpeed(GameSpeed.Slow);
        private void SetNormal() => _time.SetSpeed(GameSpeed.Normal);
        private void SetFast() => _time.SetSpeed(GameSpeed.Fast);

        private void ShowDate(DateTime date)
        {
            // InvariantCulture: English month names on every computer.
            _date.text = date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
        }

        private void ShowSpeed()
        {
            _pause.text = _time.IsPaused ? "Play" : "Pause";
            _pause.EnableInClassList(ActiveClass, _time.IsPaused);
            _speed1.EnableInClassList(ActiveClass, _time.Speed == GameSpeed.Slow);
            _speed2.EnableInClassList(ActiveClass, _time.Speed == GameSpeed.Normal);
            _speed3.EnableInClassList(ActiveClass, _time.Speed == GameSpeed.Fast);
        }
    }
}
