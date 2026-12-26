using GameUnity;
using UnityEngine;

namespace GameMenus
{
    /// <summary>A place to stop and change the party. Player one walks up and presses F or Y.</summary>
    public sealed class Campsite : MonoBehaviour
    {
        public float radius = 3f;
        PlayerController3D player;
        bool near;

        void Update()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController3D>();
            var e = EngineBootstrap.Engine;
            near = player != null && e != null && !CampScreen.IsOpen && !PlayerInputSource3D.MenuOpen
                && !e.UiBlocking && !e.Conversation.Active && !e.CutsceneActive && !e.InteractionBusy
                && (player.transform.position - transform.position).sqrMagnitude <= radius * radius;
            if (near && (Input.GetKeyDown(KeyCode.F) || GamepadInput.Interact)) CampScreen.Open();
        }

        void OnGUI()
        {
            if (near) GUI.Box(new Rect(Screen.width * 0.5f - 110f, Screen.height * 0.72f, 220f, 28f), "F / Y: Make camp");
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
