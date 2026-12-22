using System;
using UnityEngine;
namespace OxygenZero
{
    public sealed class RepairController : MonoBehaviour
    {
        public int id;
        public Repair Panel { get; private set; }
        public void Open(PieceDefinition part, Action<int> onSolved)
        {
            Panel=Repair.Create(id);
            Panel.Begin(part);
            Panel.Solved+=onSolved;
        }
        public void Close() { Panel?.Cancel(); Destroy(gameObject); }
        void OnDestroy() { Panel?.Cancel(); }
    }
}
