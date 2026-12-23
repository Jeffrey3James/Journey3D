using System.Collections;
using GameCore;
using UnityEngine;

namespace GameUnity.Shooter
{
    /// <summary>
    /// For trying the module out: puts a bow, boomerang, pistol, blade and ammo in the bag, equips the bow and stands some
    /// target dummies (with head hitboxes) in front of the player. Remove it from real levels.
    /// </summary>
    public sealed class ShooterSandbox : MonoBehaviour
    {
        public int arrows = 40;
        public int pistolAmmo = 60;
        public int dummies = 3;
        public float dummyHealth = 80f;

        IEnumerator Start()
        {
            yield return null;   // let the engine and the player finish starting
            var engine = EngineBootstrap.Engine;
            var combat = PlayerCombat3D.Instance;
            if (engine == null || combat == null)
            {
                Debug.LogError("ShooterSandbox needs an EngineBootstrap and a 3D player in the scene.", this);
                yield break;
            }

            Give(engine, "boomerang");
            Give(engine, "pistol");
            Give(engine, "old_sword");
            Give(engine, "hunting_bow");
            engine.Inventory.Bag.Add("arrow", arrows);
            engine.Inventory.Bag.Add("pistol_ammo", pistolAmmo);
            foreach (var bow in engine.Gear.InBag("hunting_bow"))
            {
                engine.Gear.EquipFromBag(combat.Weapon, bow);
                break;
            }

            var p = combat.transform;
            var yaw = Quaternion.Euler(0f, p.eulerAngles.y, 0f);
            for (int i = 0; i < dummies; i++)
                Dummy(p.position + yaw * new Vector3((i - (dummies - 1) * 0.5f) * 3f, 0.05f, 9f + i * 3f));
        }

        static void Give(GameEngine engine, string itemId)
        {
            var bag = engine.Inventory.Bag;
            var held = PlayerCombat3D.Instance.Weapon.Weapon;
            if (bag.CountOf(itemId) > 0 || (held != null && engine.Gear.ItemIdFor(held.Data.Id) == itemId)) return;
            bag.Add(itemId, 1);
        }

        void Dummy(Vector3 at)
        {
            var go = new GameObject("TargetDummy");
            go.SetActive(false);                 // so the fields are set before EnemyController3D.Awake reads them
            go.transform.position = at;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
            Hitbox.AddHead(go);

            var enemy = go.AddComponent<EnemyController3D>();
            enemy.key = "target_dummy";
            enemy.maxHealth = dummyHealth;
            enemy.lootItemId = "";
            go.SetActive(true);
        }
    }
}
