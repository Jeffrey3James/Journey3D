using UnityEngine;

namespace Journey3D.Towns
{
    public enum TownBuildingKind { House, Inn, Shop, Smithy, Barn, Hut, Tower, Keep, Cathedral, Gatehouse, Stall, Barracks, Ruin, Mineworks }

    /// <summary>
    /// Tags one building in a town. doorPoint is the spot just outside its front door, facing out.
    /// Use it to place the NPC who lives there or to point a quest marker at the door.
    /// </summary>
    public sealed class TownBuilding : MonoBehaviour
    {
        public string buildingId = "Building";
        public TownBuildingKind kind = TownBuildingKind.House;
        public Transform doorPoint;

        void OnDrawGizmosSelected()
        {
            if (doorPoint == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(doorPoint.position, 0.3f);
            Gizmos.DrawRay(doorPoint.position, doorPoint.forward * 1.2f);
        }
    }
}
