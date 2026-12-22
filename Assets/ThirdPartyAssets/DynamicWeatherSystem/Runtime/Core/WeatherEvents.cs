using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DynamicWeatherSystem
{
    /// <summary>
    /// React to the weather without code: UnityEvents you fill in the Inspector.
    ///
    ///  • Per weather state: "when the weather becomes Storm" / "when Storm ends".
    ///  • Rain, snow and strong wind starting and stopping (with a threshold, so a light drizzle can be ignored).
    ///  • Every lightning strike.
    ///
    /// Put it anywhere (it finds the WeatherManager). Use it to close windows, play a voice line, switch music,
    /// enable a puddle VFX, spawn NPC umbrellas... Starting / stopping uses a small hysteresis so values hovering
    /// around the threshold don't fire the events repeatedly.
    /// </summary>
    [AddComponentMenu("Dynamic Weather System/Weather Events")]
    public class WeatherEvents : MonoBehaviour
    {
        [Serializable]
        public class StateEvent
        {
            [Tooltip("The weather state to watch.")]
            public WeatherStateData state;
            [Tooltip("Invoked when a change towards this state starts.")]
            public UnityEvent onBecomes = new UnityEvent();
            [Tooltip("Invoked when a change away from this state starts.")]
            public UnityEvent onEnds = new UnityEvent();
        }

        [Tooltip("WeatherManager to listen to. Auto-found if left empty.")]
        [SerializeField] private WeatherManager weatherManager;

        [Header("Weather States")]
        [SerializeField] private List<StateEvent> states = new List<StateEvent>();

        [Header("Rain")]
        [Tooltip("Rain intensity above which it counts as raining.")]
        [SerializeField, Range(0.01f, 1f)] private float rainThreshold = 0.15f;
        [SerializeField] private UnityEvent onRainStarted = new UnityEvent();
        [SerializeField] private UnityEvent onRainStopped = new UnityEvent();

        [Header("Snow")]
        [Tooltip("Snow intensity above which it counts as snowing.")]
        [SerializeField, Range(0.01f, 1f)] private float snowThreshold = 0.15f;
        [SerializeField] private UnityEvent onSnowStarted = new UnityEvent();
        [SerializeField] private UnityEvent onSnowStopped = new UnityEvent();

        [Header("Wind")]
        [Tooltip("Wind strength above which it counts as strong wind.")]
        [SerializeField, Range(0.05f, 1f)] private float strongWindThreshold = 0.6f;
        [SerializeField] private UnityEvent onStrongWindStarted = new UnityEvent();
        [SerializeField] private UnityEvent onStrongWindStopped = new UnityEvent();

        [Header("Lightning")]
        [SerializeField] private UnityEvent onLightning = new UnityEvent();

        private const float Hysteresis = 0.05f;

        private RainModule _rain;
        private SnowModule _snow;
        private WindModule _wind;
        private LightningModule _lightning;
        private bool _raining, _snowing, _windy, _initialized;

        /// <summary>True while it is raining above the threshold.</summary>
        public bool IsRaining => _raining;
        /// <summary>True while it is snowing above the threshold.</summary>
        public bool IsSnowing => _snowing;
        /// <summary>True while the wind is above the strong-wind threshold.</summary>
        public bool IsWindy => _windy;

        public UnityEvent OnRainStarted => onRainStarted;
        public UnityEvent OnRainStopped => onRainStopped;
        public UnityEvent OnSnowStarted => onSnowStarted;
        public UnityEvent OnSnowStopped => onSnowStopped;
        public UnityEvent OnStrongWindStarted => onStrongWindStarted;
        public UnityEvent OnStrongWindStopped => onStrongWindStopped;
        public UnityEvent OnLightning => onLightning;
        public List<StateEvent> States => states;

        private void Awake()
        {
            if (weatherManager == null) weatherManager = GetComponentInParent<WeatherManager>();
            if (weatherManager == null) weatherManager = FindAnyObjectByType<WeatherManager>();
        }

        private void OnEnable()
        {
            if (weatherManager == null) return;
            weatherManager.WeatherChangeStarted += OnWeatherChangeStarted;
            _initialized = false;
        }

        private void Start() => HookModules();

        private void OnDisable()
        {
            if (weatherManager != null) weatherManager.WeatherChangeStarted -= OnWeatherChangeStarted;
            if (_lightning != null) _lightning.Struck -= OnStruck;
        }

        private void HookModules()
        {
            if (weatherManager == null) return;
            _rain = weatherManager.GetModule<RainModule>();
            _snow = weatherManager.GetModule<SnowModule>();
            _wind = weatherManager.GetModule<WindModule>();
            var lightning = weatherManager.GetModule<LightningModule>();
            if (lightning != _lightning)
            {
                if (_lightning != null) _lightning.Struck -= OnStruck;
                _lightning = lightning;
                if (_lightning != null) _lightning.Struck += OnStruck;
            }
        }

        private void Update()
        {
            if (weatherManager == null) return;
            if (_rain == null && _snow == null && _wind == null) HookModules();

            float rain = _rain != null ? _rain.CurrentIntensity : 0f;
            float snow = _snow != null ? _snow.CurrentIntensity : 0f;
            float wind = _wind != null ? _wind.Strength : 0f;

            if (!_initialized)
            {
                // The state at start is not a change: no events on the first frame.
                _raining = rain > rainThreshold;
                _snowing = snow > snowThreshold;
                _windy = wind > strongWindThreshold;
                _initialized = true;
                return;
            }

            Track(ref _raining, rain, rainThreshold, onRainStarted, onRainStopped);
            Track(ref _snowing, snow, snowThreshold, onSnowStarted, onSnowStopped);
            Track(ref _windy, wind, strongWindThreshold, onStrongWindStarted, onStrongWindStopped);
        }

        private static void Track(ref bool on, float value, float threshold, UnityEvent started, UnityEvent stopped)
        {
            if (!on && value > threshold + Hysteresis * 0.5f) { on = true; started?.Invoke(); }
            else if (on && value < threshold - Hysteresis * 0.5f) { on = false; stopped?.Invoke(); }
        }

        private void OnWeatherChangeStarted(WeatherStateData previous, WeatherStateData next)
        {
            if (previous == next) return;
            foreach (var e in states)
            {
                if (e == null || e.state == null) continue;
                if (e.state == previous) e.onEnds?.Invoke();
                if (e.state == next) e.onBecomes?.Invoke();
            }
        }

        private void OnStruck() => onLightning?.Invoke();
    }
}
