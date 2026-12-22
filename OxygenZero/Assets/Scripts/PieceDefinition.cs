using UnityEngine;
namespace OxygenZero
{
    [CreateAssetMenu(menuName = "Oxygen Zero/Pieza")]
    public sealed class PieceDefinition : ScriptableObject
    {
        public int id;
        public string title, location, instruction, confirm, success;
        public Sprite icon;
        public GameObject panel;
    }
}
