using UnityEngine;

namespace RhythmWitchClone.Gameplay
{
    /// <summary>Build-included defaults for old scenes and persistent managers without a roster.</summary>
    [CreateAssetMenu(menuName = "Rhythmancy/Note Enemy Roster")]
    public sealed class NoteEnemyRoster : ScriptableObject
    {
        [Tooltip("Viertelnote, Achtelnote, Notenpaar, Notenschlüssel, in this order.")]
        public GameObject[] prefabs = new GameObject[4];
    }
}
