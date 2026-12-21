using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The lunge bite for the primitive-built dire wolf: crouch and rear the head, snap forward, settle.
    /// Moves only the parts under the model, so CombatPuppet (which moves the model) still does hurt and death.
    /// </summary>
    [RequireComponent(typeof(EnemyController3D))]
    public sealed class WolfAttackAnimator : MonoBehaviour
    {
        public Transform model;
        public float lungeDistance = 0.45f;
        public float crouchDepth = 0.12f;
        public float rearAngle = 25f;
        public float biteAngle = 30f;

        static readonly HashSet<string> HeadParts = new HashSet<string> { "Neck", "Head", "Snout", "Nose", "EyeR", "EyeL", "EarR", "EarL", "Mane" };
        static readonly Vector3 NeckPivot = new Vector3(0f, 0.88f, 0.6f);

        struct Part { public Transform t; public Vector3 pos; public Quaternion rot; public bool head, paw; }
        readonly List<Part> parts = new List<Part>();
        EnemyController3D enemy;
        float t, windUp = 0.4f, recovery = 0.4f;
        AttackState last;

        void Awake()
        {
            enemy = GetComponent<EnemyController3D>();
            if (model == null) model = transform.GetChild(0);
            foreach (Transform c in model)
                parts.Add(new Part { t = c, pos = c.localPosition, rot = c.localRotation,
                                     head = HeadParts.Contains(c.name), paw = c.name.Contains("Paw") });
        }

        // Weapon is created in EnemyController3D.Awake, so subscribe in Start.
        void Start() { enemy.Weapon.AttackStarted += OnAttackStarted; }

        void OnDestroy() { if (enemy != null && enemy.Weapon != null) enemy.Weapon.AttackStarted -= OnAttackStarted; }

        void OnAttackStarted(AttackStep step, int comboIndex)
        {
            float speed = enemy.Weapon.AttackSpeed;
            windUp = step.WindUp / speed;
            recovery = step.Recovery / speed;
            t = 0f;
            last = AttackState.WindUp;
        }

        void OnDisable() { Pose(0f, 0f, 0f); }

        void LateUpdate()
        {
            var state = enemy.Dead ? AttackState.Idle : enemy.Weapon.State;
            if (state != last) { t = 0f; last = state; }
            var engine = EngineBootstrap.Engine;
            if (engine == null || !(engine.UiBlocking || engine.Conversation.Active)) t += Time.deltaTime;

            if (state == AttackState.WindUp)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, windUp));
                Pose(-0.25f * p, p, -rearAngle * p);
            }
            else if (state == AttackState.Recovery)
            {
                // the hit has just landed: snap forward fast, then settle
                float p = t / Mathf.Max(0.01f, recovery);
                if (p < 0.2f) Pose(Mathf.Lerp(-0.25f, 1f, p / 0.2f), 1f - p / 0.2f, Mathf.Lerp(-rearAngle, biteAngle, p / 0.2f));
                else
                {
                    float back = 1f - Mathf.SmoothStep(0f, 1f, (p - 0.2f) / 0.8f);
                    Pose(back, 0f, biteAngle * back);
                }
            }
            else Pose(0f, 0f, 0f);
        }

        // lunge: -0.25..1 of lungeDistance. crouch: 0..1. headPitch: degrees, positive is down.
        void Pose(float lunge, float crouch, float headPitch)
        {
            var q = Quaternion.Euler(headPitch, 0f, 0f);
            foreach (var part in parts)
            {
                var pos = part.pos;
                var rot = part.rot;
                if (part.head) { pos = NeckPivot + q * (pos - NeckPivot); rot = q * rot; }
                if (!part.paw)
                {
                    pos.z += lunge * lungeDistance;
                    pos.y -= crouch * crouchDepth;
                }
                part.t.localPosition = pos;
                part.t.localRotation = rot;
            }
        }
    }
}
