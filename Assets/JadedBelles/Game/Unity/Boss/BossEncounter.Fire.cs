using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The room and the fire. Phase 1: wall mouths shoot lanes across the floor. Phase 2: floor vents erupt.
    /// Every attack is shown before it burns and always leaves somewhere safe. Primitives stand in for the VFX.
    /// </summary>
    public sealed partial class BossEncounter
    {
        const int Lanes = 5;
        const float LaneSpacing = 3f, LaneWidth = 1.8f, VentRadius = 1.6f;

        static readonly Color Stone = new Color(0.12f, 0.1f, 0.09f);
        static readonly Color Ember = new Color(0.55f, 0.18f, 0.03f);
        static readonly Color Warn = new Color(1f, 0.75f, 0.1f);
        static readonly Color Fire = new Color(1f, 0.3f, 0f);

        Transform mouths, vents, hazards;
        Color warnColor = Warn, flameColor = Fire;   // Mary's are ice
        readonly float[] laneZ = new float[Lanes], left = new float[Lanes], right = new float[Lanes];
        readonly Renderer[,] mouthGlow = new Renderer[Lanes, 2];
        readonly List<Vector3> ventSpots = new List<Vector3>();

        // ------------------------------------------------------------------ the room

        void BuildBanyorpRoom()
        {
            mouths = Group("WallMouths");
            vents = Group("FloorVents");

            for (int i = 0; i < Lanes; i++)
            {
                laneZ[i] = home.z + (i - Lanes / 2) * LaneSpacing;
                var from = new Vector3(home.x, home.y + 1f, laneZ[i]);
                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? -1f : 1f;
                    float distance = WallDistance(from, new Vector3(sign, 0f, 0f));
                    if (distance < 0f)   // no real wall there: build a piece for the mouth to sit in
                    {
                        distance = fallbackHalfWidth;
                        Shape(PrimitiveType.Cube, mouths, new Vector3(home.x + sign * (distance + 0.5f), home.y + 1.5f, laneZ[i]),
                              new Vector3(1f, 3f, LaneSpacing), Stone, true);
                    }
                    float x = home.x + sign * distance;
                    if (side == 0) left[i] = x; else right[i] = x;

                    Shape(PrimitiveType.Cube, mouths, new Vector3(x - sign * 0.15f, home.y + 0.9f, laneZ[i]), new Vector3(0.3f, 1.4f, 1.6f), Stone, false);
                    mouthGlow[i, side] = Shape(PrimitiveType.Sphere, mouths, new Vector3(x - sign * 0.3f, home.y + 0.9f, laneZ[i]), new Vector3(0.3f, 0.8f, 1f), Ember, false);
                }
            }

            for (int gx = -1; gx <= 1; gx++)
                for (int gz = -1; gz <= 1; gz++)
                {
                    var spot = OnGround(home + new Vector3(gx * 4.5f, 0f, gz * 4.5f));
                    ventSpots.Add(spot);
                    Disc(vents, spot, VentRadius, Ember, 0.03f);
                    Disc(vents, spot, VentRadius * 0.7f, Stone, 0.05f);
                }
        }

        void ShowPhaseOneRoom() { if (mouths == null) return; mouths.gameObject.SetActive(true); vents.gameObject.SetActive(false); }
        void ShowPhaseTwoRoom() { if (mouths == null) return; vents.gameObject.SetActive(true); foreach (var g in mouthGlow) Paint(g, Stone); }

        float WallDistance(Vector3 from, Vector3 direction)
        {
            float best = -1f;
            foreach (var hit in Physics.RaycastAll(from, direction, maxWallDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<DamageableBehaviour>() != null) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (hit.distance > 4f && (best < 0f || hit.distance < best)) best = hit.distance;
            }
            return best;
        }

        // ------------------------------------------------------------------ legendary actions

        void LegendaryAction(int count)
        {
            if (Phase == 0)
            {
                if (count % 2 == 0) WallFire(2); else EmberBrand();
            }
            else
            {
                if (count % 2 == 0) Eruption(4); else CinderRing();
            }
        }

        void WallFire(int lanes)
        {
            Toast("The walls of the keep ignite!");
            var pick = new List<int>();
            for (int i = 0; i < Lanes; i++) pick.Add(i);
            while (pick.Count > lanes) pick.RemoveAt(Random.Range(0, pick.Count));   // 3 of 5 lanes stay safe

            foreach (int i in pick)
            {
                float z = laneZ[i], a = left[i], b = right[i];
                var mid = OnGround(new Vector3((a + b) * 0.5f, home.y, z));
                var strip = Shape(PrimitiveType.Cube, hazards, mid + Vector3.up * 0.04f, new Vector3(b - a, 0.03f, LaneWidth), Warn, false);
                Paint(mouthGlow[i, 0], Warn);
                Paint(mouthGlow[i, 1], Warn);

                var flames = new List<Vector3>();
                for (float x = a + 0.6f; x < b; x += 1.2f) flames.Add(new Vector3(x, mid.y, z));
                StartCoroutine(Burn(new[] { strip }, flames, wallDamage,
                    p => p.x >= a && p.x <= b && Mathf.Abs(p.z - z) <= LaneWidth * 0.5f,
                    () => { Paint(mouthGlow[i, 0], Ember); Paint(mouthGlow[i, 1], Ember); }));
            }
        }

        void EmberBrand()
        {
            Toast("Banyorp marks you with embers!");
            foreach (var p in Players())
                if (!p.IsDead) Circle(OnGround(p.transform.position), 2f, brandDamage);
        }

        void Eruption(int count)
        {
            Toast("The floor splits open!");
            var pick = new List<Vector3>(ventSpots);
            while (pick.Count > count) pick.RemoveAt(Random.Range(0, pick.Count));
            foreach (var spot in pick) Circle(spot, VentRadius, eruptionDamage);
            foreach (var p in Players())   // one follows each player, so standing still never works
                if (!p.IsDead) Circle(OnGround(p.transform.position), VentRadius, eruptionDamage);
        }

        /// <summary>Burns a ring around him. Safe right next to him or well away.</summary>
        void CinderRing()
        {
            Toast("A ring of cinders gathers. Get in close or get clear!");
            auraOff = warnSeconds + 0.8f;
            const float inner = 2.8f, outer = 6f;
            var centre = OnGround(transform.position);
            var marks = new List<Renderer>();
            var flames = new List<Vector3>();
            for (int i = 0; i < 24; i++)
            {
                var dir = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                var at = centre + dir * ((inner + outer) * 0.5f);
                var mark = Shape(PrimitiveType.Cube, hazards, at + Vector3.up * 0.04f, new Vector3(1.1f, 0.03f, outer - inner), Warn, false);
                mark.transform.rotation = Quaternion.LookRotation(dir);
                marks.Add(mark);
                flames.Add(at);
            }
            StartCoroutine(Burn(marks.ToArray(), flames, ringDamage, p =>
            {
                float d = new Vector2(p.x - centre.x, p.z - centre.z).magnitude;
                return d >= inner && d <= outer;
            }, null));
        }

        void Circle(Vector3 centre, float radius, float damage)
        {
            var mark = Disc(hazards, centre, radius, warnColor, 0.07f);
            StartCoroutine(Burn(new[] { mark }, new List<Vector3> { centre }, damage,
                p => new Vector2(p.x - centre.x, p.z - centre.z).magnitude <= radius, null));
        }

        /// <summary>Blink the warning, then flames. Each player is burnt at most once per flame set.</summary>
        IEnumerator Burn(Renderer[] marks, List<Vector3> at, float damage, System.Predicate<Vector3> inside, System.Action done)
        {
            for (float t = 0f; t < warnSeconds; t += Frozen ? 0f : Time.deltaTime)
            {
                foreach (var m in marks) Paint(m, Mathf.PingPong(t * 6f, 1f) > 0.5f ? warnColor : flameColor);
                yield return null;
            }

            var flames = new List<Renderer>();
            foreach (var spot in at)
                flames.Add(Shape(PrimitiveType.Capsule, hazards, spot + Vector3.up, new Vector3(0.9f, 1.2f, 0.9f), flameColor, false));

            var burnt = new HashSet<PlayerCombat3D>();
            for (float t = 0f; t < 0.8f; t += Frozen ? 0f : Time.deltaTime)
            {
                foreach (var f in flames)
                    f.transform.localScale = new Vector3(0.9f, 1f + Mathf.PingPong(t * 8f, 0.6f), 0.9f);
                if (!Frozen)
                    foreach (var p in Players())
                    {
                        if (p.IsDead || burnt.Contains(p) || !inside(p.transform.position)) continue;
                        var body = p.GetComponent<PlayerController3D>();
                        if (body == null || !body.TakeHit(Def.Key)) continue;   // a dodge roll gets through the fire
                        burnt.Add(p);
                        p.Combatant.Health.Damage(damage);
                    }
                yield return null;
            }

            foreach (var f in flames) Destroy(f.gameObject);
            foreach (var m in marks) Destroy(m.gameObject);
            if (done != null) done();
        }

        // ------------------------------------------------------------------ building blocks

        void ClearHazards()
        {
            if (hazards != null) Destroy(hazards.gameObject);
            hazards = Group("Hazards");
            if (mouths != null && Phase == 0) foreach (var g in mouthGlow) Paint(g, Ember);
        }

        Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(arena, false);
            return t;
        }

        Vector3 OnGround(Vector3 p)
        {
            float best = float.MaxValue;
            var result = new Vector3(p.x, home.y, p.z);
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, home.y + 2f, p.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<CharacterController>() != null || hit.distance >= best) continue;
                best = hit.distance;
                result = hit.point;
            }
            return result;
        }

        static Renderer Disc(Transform parent, Vector3 centre, float radius, Color color, float lift)
        {
            return Shape(PrimitiveType.Cylinder, parent, centre + Vector3.up * lift, new Vector3(radius * 2f, 0.01f, radius * 2f), color, false);
        }

        static Renderer Shape(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color, bool solid)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!solid) { var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c); }
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            Paint(r, color);
            return r;
        }

        static void Paint(Renderer r, Color color)
        {
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }
    }
}
