using UnityEngine;

namespace GameUnity
{
    /// <summary>Greybox enemies made while playing: officers, minions, cloud monsters and fog cubes.</summary>
    public static class SkojoldborgSpawn
    {
        public static EnemyController3D Enemy(Transform parent, string key, Vector3 at, float health, Color color, int xp = 0)
        {
            return Make(parent, key, at, health, color, xp, PrimitiveType.Capsule, true);
        }

        public static EnemyController3D FogCube(Transform parent, Vector3 at)
        {
            return Make(parent, GameModel.SkojoldborgModel.EnemyKeys.FogCube, at, 30f, new Color(0.7f, 0.85f, 1f), 0, PrimitiveType.Cube, false);
        }

        static EnemyController3D Make(Transform parent, string key, Vector3 at, float health, Color color, int xp, PrimitiveType shape, bool thinks)
        {
            var go = new GameObject(key);
            go.SetActive(false);   // so Awake sees the fields below
            go.transform.SetParent(parent, true);
            go.transform.position = at + Vector3.up * 0.05f;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);

            var body = GameObject.CreatePrimitive(shape);
            var collider = body.GetComponent<Collider>(); collider.enabled = false; Object.Destroy(collider);
            body.name = "Body";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            Paint(body.GetComponent<Renderer>(), color);

            var enemy = go.AddComponent<EnemyController3D>();
            enemy.key = key;
            enemy.maxHealth = health;
            enemy.xp = xp;
            enemy.lootItemId = "";
            if (thinks)
            {
                var brain = go.AddComponent<BrainHost>();
                brain.type = JadedBelles.AI.BrainType.Enemy;
                brain.aggroRange = 14f; brain.loseAggroRange = 30f; brain.leashRange = 0f;
                enemy.brain = brain;
            }
            else enemy.knockbackSpeed = 0f;
            go.SetActive(true);
            return enemy;
        }

        public static void Paint(Renderer r, Color color)
        {
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }
    }
}
