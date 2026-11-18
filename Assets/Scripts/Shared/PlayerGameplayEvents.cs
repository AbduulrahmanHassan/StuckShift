using System;
using UnityEngine;

namespace StuckShift.Shared
{
    /// <summary>
    /// Events Dev 2 fires for Dev 6 / audio. Dev 1 may later fold these into a global bus.
    /// </summary>
    public static class PlayerGameplayEvents
    {
        /// <summary>floorsSkipped, worldPosition, barkWord</summary>
        public static event Action<int, Vector3, string> ComboBark;

        public static event Action Jumped;
        public static event Action Landed;
        public static event Action SodaLateTakeoff;
        public static event Action CrumbSquatStarted;

        public static void RaiseComboBark(int floorsSkipped, Vector3 at, string word)
            => ComboBark?.Invoke(floorsSkipped, at, word);

        public static void RaiseJumped() => Jumped?.Invoke();
        public static void RaiseLanded() => Landed?.Invoke();
        public static void RaiseSodaLateTakeoff() => SodaLateTakeoff?.Invoke();
        public static void RaiseCrumbSquatStarted() => CrumbSquatStarted?.Invoke();

        public static string BarkWordForSkip(int floorsSkipped)
        {
            if (floorsSkipped >= 6) return "Spring";
            if (floorsSkipped == 5) return "Rattle";
            if (floorsSkipped == 4) return "Loose";
            if (floorsSkipped == 3) return "Pop";
            return "Hop";
        }
    }
}
