using UnityEngine;
namespace OxygenZero
{
    public sealed partial class Game : MonoBehaviour
    {
        public bool world;
        public Camera cam;
        public PieceDefinition[] parts;
        public Texture2D cover, orbit;
        public Sprite disc, glow;
        public Sprite[] fauna, garage;
        public RepairStation[] sites;
        public PlayerMotor motor;
        public Transform rocket;
        public Miga miga;
        public GameObject[] modules;
    }
}
