using Maps;
using SceneSystem;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>Which two Unity axes are the map. 3D games walk on X and Z; 2D top-down games on X and Y.</summary>
    public enum MapPlane { XZ_3D, XY_2D }

    /// <summary>
    /// The built-in marker types as an Inspector dropdown. The numbers are MarkerType's ids, so they must stay equal
    /// (MapHost checks this when it starts). Your own types are set from code: tracker.SetType(MyTypes.Herb).
    /// </summary>
    public enum BuiltInMarker
    {
        Player = 1, Quest = 2, Npc = 3, Shop = 4, Gate = 5, Enemy = 6, Item = 7, Landmark = 8
    }

    /// <summary>The picture of an area: a texture whose bottom-left is the area's south-west corner and whose top-right is its north-east.</summary>
    public sealed class TextureMapArt : IMapArt
    {
        public readonly Texture2D Texture;
        public TextureMapArt(Texture2D texture) { Texture = texture; }
    }

    public static class MapUnityExtensions
    {
        public static MapVec ToMap(this Vector3 world, MapPlane plane)
        {
            return plane == MapPlane.XZ_3D ? new MapVec(world.x, world.z) : new MapVec(world.x, world.y);
        }

        /// <summary>Degrees clockwise from north, the way this transform faces (forward in 3D, up in 2D).</summary>
        public static float MapHeading(this Transform t, MapPlane plane)
        {
            Vector3 f = plane == MapPlane.XZ_3D ? t.forward : t.up;
            float a = plane == MapPlane.XZ_3D ? Mathf.Atan2(f.x, f.z) : Mathf.Atan2(f.x, f.y);
            return a * Mathf.Rad2Deg;
        }

        public static MapAreaId ToArea(this SceneId scene) { return new MapAreaId((int)scene); }

        public static MarkerType ToType(this BuiltInMarker marker) { return MarkerType.Get((int)marker); }
    }
}
