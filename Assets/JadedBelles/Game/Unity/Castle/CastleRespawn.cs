using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Brings a fallen enemy back. Template is an inactive child that is copied for each life. A new one appears
    /// once every player is far enough away (they left the room) or one of them has died.
    /// </summary>
    public sealed class CastleRespawn : MonoBehaviour
    {
        public EnemyController3D template;
        public float leaveDistance = 20f;

        EnemyController3D live;
        bool playerDied;

        void Start() { Spawn(); }

        void Update()
        {
            bool near = false;
            foreach (var p in FindObjectsByType<PlayerCombat3D>(FindObjectsSortMode.None))
            {
                if (p.IsDead) playerDied = true;
                else if ((p.transform.position - transform.position).magnitude < leaveDistance) near = true;
            }
            if (live != null) { if (!live.Dead) playerDied = false; return; }
            if (playerDied || !near) Spawn();
        }

        void Spawn()
        {
            playerDied = false;
            live = Instantiate(template, transform.position, transform.rotation, transform);
            live.gameObject.SetActive(true);
        }
    }
}
