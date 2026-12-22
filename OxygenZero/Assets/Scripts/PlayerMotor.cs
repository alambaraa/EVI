using System.Collections.Generic;
using UnityEngine;

namespace OxygenZero
{
    [RequireComponent(typeof(Rigidbody2D),typeof(CircleCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        public Sprite[] frames;
        public SpriteRenderer suit;
        public float Speed { get; set; } = 3.6f;
        public bool Mounted { get; set; }
        public Vector2 Direction { get; set; }
        public Vector2 Facing { get; private set; } = Vector2.up;
        public Vector2 Position => Planet.P(transform.position);
        public bool Soft => salt.Count > 0;
        readonly HashSet<Collider2D> salt = new();
        readonly KeyCode[] codes = { KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow,
            KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow };
        readonly Vector2[] directions = { Vector2.down, Vector2.up, Vector2.left, Vector2.right };
        readonly int[] stamps = new int[8];
        Rigidbody2D body;
        float stride;
        int order;
        void Awake() { body=GetComponent<Rigidbody2D>(); }
        public Vector2 ReadDirection()
        {
            int latest=0;
            Vector2 v=Vector2.zero;
            for(int i=0;i<codes.Length;i++)
            {
                if (!Input.GetKey(codes[i])) { stamps[i]=0; continue; }
                if (Input.GetKeyDown(codes[i]) || stamps[i]==0) stamps[i]=++order;
                if(stamps[i]>latest) { latest=stamps[i]; v=directions[i/2]; }
            }
            return v;
        }
        public void Warp(Vector2 p)
        {
            salt.Clear(); body.position=Planet.W(p); transform.position=Planet.W(p);
            body.linearVelocity=Vector2.zero; Direction=Vector2.zero;
        }
        public void Drive(float dt)
        {
            bool walk = Direction != Vector2.zero;
            if(walk) Facing=Direction;
            Vector2 speed = new Vector2(Direction.x,-Direction.y)*Speed*(Soft && !Mounted ? .5f : 1f);
            body.linearVelocity=speed;
            if(walk) stride+=dt*(Soft?3.5f:6f);
            int row=Facing.y>0?0:Facing.y<0?2:1;
            suit.enabled=!Mounted; suit.flipX=Facing.x<0;
            suit.sprite=frames[row*4+(walk?(int)stride%4:1)];
            suit.transform.localPosition=new Vector3(0,.66f+(walk?.035f*Mathf.Sin(stride*Mathf.PI):0),0);
        }
        void OnTriggerEnter2D(Collider2D other) { if(other.gameObject.layer==8) salt.Add(other); }
        void OnTriggerExit2D(Collider2D other) { salt.Remove(other); }
    }
}
