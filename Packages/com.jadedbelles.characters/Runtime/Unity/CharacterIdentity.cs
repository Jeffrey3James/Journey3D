using UnityEngine;

namespace JadedBelles.Characters
{
    /// <summary>Kept on a saved prefab so the creator can open it again.</summary>
    public sealed class CharacterIdentity : MonoBehaviour
    {
        public CharacterRecipe recipe = new CharacterRecipe();
    }
}
