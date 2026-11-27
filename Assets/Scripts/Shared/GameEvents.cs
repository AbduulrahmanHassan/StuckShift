using System;
using UnityEngine;

namespace StuckShift.Shared
{
    /// <summary>
    /// Game-level event bus defined by Dev 6.
    /// Other devs fire these from their systems; UI subscribes.
    /// Dev 1 may fold into a central manager later.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Fired when a new run begins (after cutscene or restart).</summary>
        public static event Action RunStarted;

        /// <summary>Fired when the player reaches a new floor. int = floorIndex.</summary>
        public static event Action<int> FloorChanged;

        /// <summary>Fired when a new zone stretch begins. string = zone name.</summary>
        public static event Action<string> ZoneChanged;

        /// <summary>Fired when the gamble countdown starts.</summary>
        public static event Action GambleStarted;

        /// <summary>Fired when the player accepts the gamble. int = new multiplier.</summary>
        public static event Action<int> GambleAccepted;

        /// <summary>Fired when the gamble countdown expires without acceptance.</summary>
        public static event Action GambleIgnored;

        /// <summary>Fired when the loosen beat starts.</summary>
        public static event Action LoosenStarted;

        /// <summary>Fired when the loosen beat ends.</summary>
        public static event Action LoosenEnded;

        /// <summary>Fired when the combo multiplier changes. int = combo multiplier (1 = no combo).</summary>
        public static event Action<int> ComboChanged;

        /// <summary>Fired when the player dies. (floor, multiplier, finalScore)</summary>
        public static event Action<int, int, int> PlayerDied;

        /// <summary>Fired when the player requests a restart (Shift after death).</summary>
        public static event Action RestartRequested;

        /// <summary>Fired to request an SFX by id string.</summary>
        public static event Action<string> SfxRequested;

        public static void RaiseRunStarted() => RunStarted?.Invoke();
        public static void RaiseFloorChanged(int floor) => FloorChanged?.Invoke(floor);
        public static void RaiseZoneChanged(string zoneName) => ZoneChanged?.Invoke(zoneName);
        public static void RaiseGambleStarted() => GambleStarted?.Invoke();
        public static void RaiseGambleAccepted(int newMultiplier) => GambleAccepted?.Invoke(newMultiplier);
        public static void RaiseGambleIgnored() => GambleIgnored?.Invoke();
        public static void RaiseLoosenStarted() => LoosenStarted?.Invoke();
        public static void RaiseLoosenEnded() => LoosenEnded?.Invoke();
        public static void RaiseComboChanged(int comboMultiplier) => ComboChanged?.Invoke(comboMultiplier);
        public static void RaisePlayerDied(int floor, int multiplier, int finalScore) => PlayerDied?.Invoke(floor, multiplier, finalScore);
        public static void RaiseRestartRequested() => RestartRequested?.Invoke();
        public static void RaiseSfxRequested(string id) => SfxRequested?.Invoke(id);
    }
}
