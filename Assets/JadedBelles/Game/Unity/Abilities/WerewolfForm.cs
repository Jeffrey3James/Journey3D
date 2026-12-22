using Game.Abilities;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Many Skins' first form. While the player has the Beast status, swaps the model for the werewolf prefab at
    /// Resources/Forms/Werewolf and speeds movement up. With no prefab there, the bonuses still work.
    /// </summary>
    public sealed class WerewolfForm : MonoBehaviour
    {
        public const string PrefabPath = "Forms/Werewolf";
        const float SpeedBonus = 1.3f;

        PlayerController3D _player;
        Animator _humanAnimator;
        Renderer[] _hidden;
        GameObject _wolf;

        void Update()
        {
            var combat = PlayerCombat3D.Instance;
            var combatant = PlayerCombatLink.Combatant;
            bool beast = combat != null && combatant != null && combatant.Status.Has(StatusIds.Beast);
            if (beast == (_player != null)) return;
            if (beast) Shift(combat.GetComponent<PlayerController3D>());
            else Revert();
        }

        void OnDisable() { if (_player != null) Revert(); }

        void Shift(PlayerController3D player)
        {
            _player = player;
            player.SetSpeedScale(SpeedBonus);

            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogWarning("Many Skins: no werewolf prefab at a Resources/" + PrefabPath + " path."); return; }

            _humanAnimator = player.animator;
            _hidden = System.Array.FindAll(player.modelRoot.GetComponentsInChildren<Renderer>(), r => r.enabled);
            _wolf = Instantiate(prefab, player.modelRoot);
            _wolf.transform.localPosition = Vector3.zero;
            _wolf.transform.localRotation = Quaternion.identity;
            foreach (var c in _wolf.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var r in _hidden) r.enabled = false;

            // Reuse the player's animation controller: works when both rigs are Humanoid.
            var anim = _wolf.GetComponentInChildren<Animator>();
            if (anim != null && _humanAnimator != null)
            {
                anim.runtimeAnimatorController = _humanAnimator.runtimeAnimatorController;
                anim.applyRootMotion = false;
                player.SetAnimator(anim);
            }
        }

        void Revert()
        {
            if (_player != null)
            {
                _player.SetSpeedScale(1f);
                if (_humanAnimator != null) _player.SetAnimator(_humanAnimator);
            }
            if (_hidden != null) foreach (var r in _hidden) if (r != null) r.enabled = true;
            if (_wolf != null) Destroy(_wolf);
            _player = null; _humanAnimator = null; _hidden = null; _wolf = null;
        }
    }
}
