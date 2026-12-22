using UnityEngine;
namespace OxygenZero
{
    public sealed class Miga : MonoBehaviour
    {
        public SpriteRenderer eye, rover;
        public Transform beam;
        static readonly Vector2[] path={ new(74.6f,134),new(73,134),new(73,132),new(73,134),new(74.6f,134) };
        int target;
        float wait, pulse;
        public void Deliver(bool first) { target=1; wait=0; pulse=first?1.2f:0; }
        public void ResetPath() { target=0; transform.position=Planet.W(path[0]); wait=pulse=0; }
        public void Step(float dt, Vector2 player, bool warning, bool complete, bool depart)
        {
            if(depart) transform.position=Vector3.MoveTowards(transform.position,Planet.W(new Vector2(74,130)),dt*3);
            else if(target>0)
            {
                if(wait>0) wait-=dt;
                else
                {
                    Vector3 dest = Planet.W(path[target]);
                    transform.position=Vector3.MoveTowards(transform.position,dest,dt*2);
                    if(transform.position==dest) { if(target==2) wait=1.6f; target=(target+1)%path.Length; }
                }
            }
            Vector3 delta=Planet.W(complete || target>0 ? Planet.Points[8] : player)-transform.position;
            rover.flipX=delta.x>0;
            eye.transform.localPosition=new Vector3(rover.flipX?.31f:-.31f,.53f,0);
            beam.position=eye.transform.position;
            beam.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            pulse-=dt;
            eye.color=warning ? new Color(1,.52f,.12f) : new Color(.3f,1,1);
            eye.enabled=pulse<=0 || Mathf.Repeat(pulse,.6f)>.22f;
            beam.gameObject.SetActive(eye.enabled);
        }
    }
}
