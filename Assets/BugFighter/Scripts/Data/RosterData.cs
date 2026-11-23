using UnityEngine;

namespace BugFighter
{
    /// <summary>The list of playable bugs. Loaded from Resources/Roster at boot.</summary>
    [CreateAssetMenu(fileName = "Roster", menuName = "Bug Fighter/Roster", order = 2)]
    public sealed class RosterData : ScriptableObject
    {
        public const string ResourcePath = "Roster";
        public BugData[] bugs = new BugData[0];
    }
}
