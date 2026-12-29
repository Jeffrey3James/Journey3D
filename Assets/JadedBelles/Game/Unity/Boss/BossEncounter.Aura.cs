using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Banyorp is a fire aura user: standing close to him burns, a little each second. A dodge roll avoids a tick.
    /// It gutters while the cinder ring burns, so the safe spot next to him really is safe.
    /// </summary>
    public sealed partial class BossEncounter
    {
        [Header("Banyorp's fire aura")]
        public float auraRadius = 2.4f;
        public float auraRadiusPhaseTwo = 3f;
        public float auraDamage = 3f;
        public float auraDamagePhaseTwo = 5f;
        public float auraTick = 1f;

        Transform aura;
        Light auraLight;
        float auraClock, auraOff;

        void TickAura()
        {
            if (Def == null || Def.Key != "banyorp") return;
            if (!Frozen) auraOff -= Time.deltaTime;
            bool burning = engaged && !transforming && !enemy.Dead && !enemy.Combatant.IsStilled && auraOff <= 0f;
            if (aura == null) { if (!burning) return; BuildAura(); }
            aura.gameObject.SetActive(burning);
            if (!burning) { auraClock = 0f; return; }

            float radius = Phase == 0 ? auraRadius : auraRadiusPhaseTwo;
            aura.position = transform.position;
            for (int i = 0; i < aura.childCount - 1; i++)   // the last child is the light
            {
                var dir = Quaternion.Euler(0f, i * 30f + Time.time * 60f, 0f) * Vector3.forward;
                var flame = aura.GetChild(i);
                flame.localPosition = dir * radius + Vector3.up * 0.3f;
                flame.localScale = new Vector3(0.3f, 0.3f + Mathf.PingPong(Time.time * 2f + i * 0.2f, 0.4f), 0.3f);
            }
            auraLight.range = radius * 2.5f;

            if (Frozen) return;
            auraClock += Time.deltaTime;
            if (auraClock < auraTick) return;
            auraClock = 0f;
            foreach (var p in Players())
            {
                var d = p.transform.position - transform.position;
                d.y = 0f;
                if (p.IsDead || d.magnitude > radius) continue;
                var body = p.GetComponent<PlayerController3D>();
                if (body != null && body.Core.Invulnerable) continue;
                p.Combatant.Health.Damage(Phase == 0 ? auraDamage : auraDamagePhaseTwo);
            }
        }

        void BuildAura()
        {
            aura = Group("Aura");
            for (int i = 0; i < 12; i++) Shape(PrimitiveType.Capsule, aura, aura.position, Vector3.one * 0.3f, Fire, false);
            auraLight = new GameObject("Glow").AddComponent<Light>();
            auraLight.transform.SetParent(aura, false);
            auraLight.transform.localPosition = Vector3.up * 1.5f;
            auraLight.color = Fire;
            auraLight.intensity = 3f;
        }
    }
}
