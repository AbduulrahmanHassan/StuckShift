using UnityEngine;

namespace StuckShift.Shared
{
    /// <summary>
    /// Put on every landable platform. Dev 3 sets FloorIndex when spawning rows.
    /// </summary>
    public sealed class PlatformFloorMarker : MonoBehaviour
    {
        [SerializeField] int floorIndex;

        public int FloorIndex
        {
            get => floorIndex;
            set => floorIndex = value;
        }
    }
}
