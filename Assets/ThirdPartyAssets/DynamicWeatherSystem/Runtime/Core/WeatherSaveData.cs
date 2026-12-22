using System;
using UnityEngine;

namespace DynamicWeatherSystem
{
    /// <summary>
    /// The weather as saved data, for save games. Plain serializable fields: store it with your own save
    /// system, or as JSON with <see cref="ToJson"/> / <see cref="FromJson{T}"/>.
    ///
    /// <code>
    /// string json = weatherManager.GetSaveData().ToJson();          // save
    /// weatherManager.LoadSaveData(WeatherSaveData.FromJson&lt;WeatherSaveData&gt;(json));   // load
    /// </code>
    /// Pro adds time of day, wetness and snow cover (WeatherProSave).
    /// </summary>
    [Serializable]
    public class WeatherSaveData
    {
        /// <summary>Format version, for future changes.</summary>
        public int version = 1;

        /// <summary>Asset name of the weather state (the target of the last change).</summary>
        public string state;

        public string ToJson(bool pretty = false) => JsonUtility.ToJson(this, pretty);

        public static T FromJson<T>(string json) where T : WeatherSaveData => JsonUtility.FromJson<T>(json);
    }
}
