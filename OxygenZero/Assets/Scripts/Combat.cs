using System.Collections.Generic;
using UnityEngine;
using static OxygenZero.Display;
using Random=UnityEngine.Random;

namespace OxygenZero
{
    public sealed partial class Game
    {
        sealed class Beast
        {
            public int type, life, max;
            public float ready, wind, rush, sleep, flash;
            public Vector2 home, at, aim;
            public SpriteRenderer art;
        }
        sealed class Shot
        {
            public Vector2 at, velocity;
            public float life;
            public int damage, pierce;
            public bool enemy;
            public readonly HashSet<Beast> hit=new();
        }
        sealed class Drop
        {
            public int type;
            public Vector2 at;
            public float respawn;
            public bool permanent;
            public SpriteRenderer art;
        }
        sealed class Effect
        {
            public Vector2 at, motion;
            public Color color;
            public string text;
            public float left;
        }
        readonly List<Beast> beasts=new();
        readonly List<Shot> shots=new();
        readonly List<Drop> drops=new();
        readonly List<Effect> sparks=new();
        readonly int[] buffs=new int[6], offers=new int[3];
        Landscape land;
        float hp, immunity, fire, droneFire, boost, cooldown, energy, hurt;
        bool atBase=true;
        int level, xp, lost;
        string cause;
        int Need=>3+level*2;
        int MaxHp=>data.Has(0)?140:100;
        float FullBattery=>data.Has(8)?180:110;
        bool Riding=>motor.Mounted;
        bool Home=>Planet.Near(Pos,8,6);
        bool AtCar=>!Riding&&(Pos-car).sqrMagnitude<4.4f;
        bool CanFix=>data.cell&&data.CanPay(4,0,2);
        static readonly Vector2 Parking=new(76.75f,134.1f), CellPoint=new(106,132);
        Vector2 car=Parking, dashDir;
        SpriteRenderer buggy, gun, bottles, drone, cellPack, thruster;
        Transform actors;
        SpriteRenderer Actor(string name,Sprite sprite,Vector2 p,float size,int order)
        {
            var a=new GameObject(name).AddComponent<SpriteRenderer>();
            a.transform.SetParent(actors,false);a.sortingOrder=order;a.transform.position=Planet.W(p);
            Skin(a,sprite,size);return a;
        }
        static void Skin(SpriteRenderer a,Sprite sprite,float size)
        {
            a.sprite=sprite;
            var bounds=sprite.bounds.size;
            a.transform.localScale=Vector3.one*(size/Mathf.Max(bounds.x,bounds.y));
        }
        void AddBeast(int type,Vector2 p)
        {
            if(!land.Clear(p)||Planet.Safe(p))return;
            int life=type==0?25:type==1?38:type==2?68:380;
            beasts.Add(new Beast{at=p,home=p,type=type,life=life,max=life,ready=.6f,
                art=Actor(new[]{"Rastrero","Escupidor","Ariete","Reina"}[type],fauna[type],p,type==3?3.9f:type==2?2.2f:1.55f,17)});
        }
        void DropAt(int i,Vector2 p,bool permanent=false)
        {
            if(!land.Clear(p))return;
            drops.Add(new Drop{type=i,at=p,permanent=permanent,art=Actor(i==3?"Celda":Workshop.Materials[i],
                i==3?garage[8]:fauna[6+i],p,i==3?1.4f:.88f,14)});
        }
        void InitWilds()
        {
            actors=new GameObject("Expedición").transform;
            buggy=Actor("Buggy",garage[0],car,2.7f,19);
            gun=Actor("Torreta",garage[3],car,1.3f,23);
            bottles=Actor("Aire",garage[4],car,.78f,21);
            cellPack=Actor("Acumulador",garage[8],car,.65f,21);
            thruster=Actor("Propulsión",glow,car,1.8f,18);
            drone=Actor("Dron",garage[5],car,1.15f,25);
            ResetTrip();UpdateCar();
            for(int i=0;i<6;i++)DropAt(i%3==2?2:0,new Vector2(81+i*4,132),true);
            if(!data.cell)DropAt(3,CellPoint,true);
            AddBeast(0,new(90,131));AddBeast(0,new(104,133));
            int n=0;
            for(int i=0;i<Planet.Tracks.GetLength(0);i++)
            {
                Vector2 a=new(Planet.Tracks[i,0],Planet.Tracks[i,1]),b=new(Planet.Tracks[i,2],Planet.Tracks[i,3]);
                Vector2 d=(b-a).normalized, side=new(-d.y,d.x);
                for(float s=10;s<(b-a).magnitude;s+=12)
                {
                    Vector2 p=a+d*s;
                    if(i==2&&p.x<110 || i==14 || Planet.Safe(p))continue;
                    n++;
                    DropAt(n%3,p+side*(n%2==0?.8f:-.8f),true);
                    if(n%3==0)continue;
                    int type=p.x<125?0:p.x<194?1:p.y<120?1:2;
                    AddBeast(type,p+side*(n%2==0?2:-2));
                }
            }
            if(!data.queen)AddBeast(3,new(300,192));
        }
        void ResetTrip()
        {
            hp=MaxHp;energy=FullBattery;tank.SetCapacity(data.Has(2));
            level=xp=0;System.Array.Clear(buffs,0,buffs.Length);
            drone.enabled=false;boost=cooldown=immunity=hurt=fire=droneFire=0;
        }
        void Rescue(string reason)
        {
            cause=reason;lost=data.pack[0]+data.pack[1]+data.pack[2]-data.Deposit(true);
            data.ReturnToBase();motor.Mounted=false;car=Parking;ResetTrip();atBase=true;
            shots.Clear();sparks.Clear();Show(View.Rescue);
            motor.Warp(new(72,133));miga.ResetPath();UpdateCar();SnapCamera();Save();sound.Play("bad",true);
        }
        void Ride()
        {
            if(!Riding&&!AtCar){Toast("Acércate al buggy.");return;}
            if(!data.buggy)
            {
                if(CanFix)OpenRepair(5);else Show(View.Garage);
                return;
            }
            if(!Riding&&energy<=0){Toast("Batería agotada. Recupera el buggy desde la base.");return;}
            if(Riding)car=Pos;
            else if(!land.Visible(Pos,car)){Toast("Acércate por el lado libre del buggy.");return;}
            motor.Mounted=!Riding;boost=0;tank.Disconnect();motor.Drive(0);
            immunity=Mathf.Max(immunity,.45f);UpdateCar();sound.Play("tap");
            if(Riding&&!data.Has(6))Toast("Sin torreta. Baja del buggy para disparar.");
        }
        void UpdateCar()
        {
            if(Riding)car=Pos;
            Skin(buggy,!data.buggy?garage[0]:data.Has(5)&&data.Has(6)?garage[2]:garage[1],2.65f);
            var t=buggy.transform;
            t.position=Planet.W(car);
            if(Riding)t.rotation=Quaternion.Euler(0,0,Mathf.Atan2(motor.Facing.x,motor.Facing.y)*Mathf.Rad2Deg);
            buggy.color=data.Has(5)?Hex("abcde3"):data.Has(3)?Hex("ffd6a8"):Color.white;
            void Attach(SpriteRenderer a,int k,float x,float y)
            {
                a.enabled=data.Has(k);a.transform.position=t.position+t.rotation*new Vector3(x,y,0);
                if(k!=6)a.transform.rotation=t.rotation;
            }
            Attach(bottles,7,-.48f,.64f);Attach(cellPack,8,.49f,.65f);Attach(gun,6,0,0);
            Attach(thruster,data.Has(4)?4:3,0,1.32f);
            thruster.color=Alpha(data.Has(4)?Aqua:Rust,boost>0?1:Riding&&motor.Direction!=Vector2.zero?.65f:.2f);
        }
        void Boost()
        {
            if(cooldown>0||tank.Charging)return;
            if(Riding&&!data.Has(4)){Toast("Instala el turbo en la base.");return;}
            dashDir=motor.Direction==Vector2.zero?motor.Facing:motor.Direction;
            boost=Riding?.65f:.22f;cooldown=Riding?3:1.5f;immunity=Riding?.65f:.35f;sound.Play("dash");
        }
        void Choose(int i)
        {
            buffs[offers[i]]++;level++;Show(View.Play);sound.Play("ok");
            if(xp>=Need)Deal();
        }
        void Deal()
        {
            xp-=Need;
            var opts=new List<int>();
            for(int i=0;i<6;i++)if(i<4||buffs[i]<2)opts.Add(i);
            for(int i=0;i<3;i++){int j=Random.Range(0,opts.Count);offers[i]=opts[j];opts.RemoveAt(j);}
            Show(View.Perk);
        }
        void Burst(Vector2 at,Color color,string label,int count=5)
        {
            if(label!=null)sparks.Add(new Effect{at=at+Vector2.down,motion=Vector2.down*1.6f,left=.68f,text=label,color=color});
            for(int i=0;i<count;i++)sparks.Add(new Effect{at=at,motion=Random.insideUnitCircle*3.4f,left=.4f,color=color});
        }
        void Hit(int amount)
        {
            if(immunity>0||Home||Planet.Safe(Pos))return;
            int dmg=Riding&&data.Has(5)?Mathf.CeilToInt(amount*.4f):amount;
            hp-=dmg;immunity=.7f;hurt=.22f;Burst(Pos,Rust,"−"+dmg);sound.Play("hit");
        }
        void Injure(Beast e,int damage)
        {
            e.life-=damage;e.flash=.12f;
            Burst(e.at,Aqua,damage.ToString(),2);
            if(e.life>0)return;
            e.art.enabled=false;e.sleep=38;xp+=e.type==3?6:e.type+1;
            Burst(e.at,Rust,null,16);sound.Play("blast");
            DropAt(e.type%3,e.at);
            if(e.type==3)
            {
                data.queen=true;Save();Toast("Reina abatida. Ya puedes reparar el motor.",5);
                DropAt(1,e.at+Vector2.right);DropAt(0,e.at+Vector2.left);
            }
        }
        void Fire(Vector2 at,Vector2 heading,bool enemy,int damage,float speed,float duration)
        {
            shots.Add(new Shot{at=at,enemy=enemy,velocity=heading*speed,life=duration,damage=damage,pierce=enemy?0:buffs[2]});
        }
        void Hostile(Beast e,float dt,bool safe)
        {
            if(e.life<=0)
            {
                if(e.type!=3&&(e.sleep-=dt)<=0&&(e.home-Pos).sqrMagnitude>100)
                {
                    e.at=e.home;e.art.enabled=true;e.life=e.max;e.rush=e.wind=0;e.ready=.75f;
                    e.art.transform.position=Planet.W(e.at);
                }
                return;
            }
            Vector2 diff=Pos-e.at;
            bool boss=e.type==3, angry=boss&&e.life<=e.max/2;
            if(diff.sqrMagnitude>625&&(e.home-e.at).sqrMagnitude<.1f)return;
            float distance=diff.magnitude;
            bool active=!safe&&distance<(boss?13:9)&&(Pos-e.home).sqrMagnitude<(boss?400:256)&&land.Visible(e.at,Pos);
            Vector2 dir=diff.normalized,move=Vector2.zero;
            e.ready-=dt;e.flash-=dt;
            if(!active)
            {
                e.wind=e.rush=0;
                move=Vector2.ClampMagnitude(e.home-e.at,1)*2.5f;
                if(distance>24){e.at=e.home;move=Vector2.zero;}
            }
            else
            {
                if(e.type==0)move=dir*3.05f;
                if(e.type==1)move=dir*(distance>5?1.7f:distance<3?-1.5f:0);
                if(boss)move=dir*(distance>3?(angry?2.1f:1.25f):0);
                if(e.type==2)
                {
                    if(e.wind>0){e.wind-=dt;if(e.wind<=0)e.rush=.62f;}
                    else if(e.rush>0){move=e.aim*10;e.rush-=dt;}
                    else if(e.ready<=0){e.aim=dir;e.wind=.83f;e.ready=3.1f;}
                    else move=dir*1.3f;
                }
                if(distance<(boss?1.65f:1))Hit(e.type==0?12:22);
                if((e.type==1||boss)&&e.ready<=0)
                {
                    int count=boss?(angry?10:3):1;
                    for(int i=0;i<count;i++)
                    {
                        float offset=angry?36*i:(i-(count-1)*.5f)*19;
                        Fire(e.at,Quaternion.Euler(0,0,offset)*dir,true,boss?17:11,boss?5:4.4f,2.5f);
                    }
                    e.ready=boss?(angry?1.25f:1.65f):2.25f;
                }
            }
            Vector2 next=e.at+move*dt;
            if(land.Clear(next)&&!Planet.Safe(next))e.at=next;
            e.art.transform.position=Planet.W(e.at)+new Vector3(0,.24f+.06f*Mathf.Sin(7*signal+e.home.x),0);
            e.art.flipX=dir.x>0;
            e.art.color=e.flash>0?Hex("ff7860"):e.wind>0?Color.Lerp(Rust,Color.white,Mathf.PingPong(signal*7,1)):angry?Hex("ffb29c"):Color.white;
        }
        void AutoFire(float dt)
        {
            fire-=dt;droneFire-=dt;
            drone.enabled=buffs[3]>0;
            Vector2 dp=Pos+new Vector2(1.15f,-1.25f+.2f*Mathf.Sin(signal*4));
            drone.transform.position=Planet.W(dp);
            if(Planet.Safe(Pos))return;
            Beast target=null;float best=81;
            foreach(var e in beasts)
            {
                float d=(e.at-Pos).sqrMagnitude;
                if(e.life<=0||d>=best||!land.Visible(Pos,e.at))continue;
                best=d;target=e;
            }
            if(target==null)return;
            var dir=(target.at-Pos).normalized;
            if(Riding&&gun.enabled)gun.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(-dir.x,-dir.y)*Mathf.Rad2Deg);
            if(fire<=0&&(!Riding||gun.enabled))
            {
                int count=1+buffs[0];
                for(int i=0;i<count;i++)
                {
                    Vector2 origin=Pos+new Vector2(-dir.y,dir.x)*((i-(count-1)*.5f)*.38f);
                    Fire(origin,(target.at-origin).normalized,false,data.Has(1)?18:12,16,.68f);
                }
                fire=.47f/(1+.35f*buffs[1]);sound.Play("shot");
            }
            if(drone.enabled&&droneFire<=0)
            {
                Fire(dp,(target.at-dp).normalized,false,9,15,.8f);droneFire=.75f/buffs[3];
            }
        }
        void Projectiles(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];s.life-=dt;s.at+=s.velocity*dt;
                if(!land.Clear(s.at)||s.life<=0||s.enemy&&Planet.Safe(s.at)){shots.RemoveAt(i);continue;}
                if(s.enemy)
                {
                    if((Pos-s.at).sqrMagnitude<.45f){Hit(s.damage);shots.RemoveAt(i);}
                    continue;
                }
                foreach(var e in beasts)
                {
                    if(e.life<=0||(e.at-s.at).sqrMagnitude>(e.type==3?2.15f:.52f)||!s.hit.Add(e))continue;
                    Injure(e,s.damage);
                    if(s.pierce--<=0){shots.RemoveAt(i);break;}
                }
            }
        }
        void Scavenge(float dt)
        {
            for(int i=drops.Count-1;i>=0;i--)
            {
                var d=drops[i];float sq=(d.at-Pos).sqrMagnitude;
                if(!d.art.enabled)
                {
                    if((d.respawn-=dt)<=0&&sq>100)d.art.enabled=true;
                    continue;
                }
                if(sq>225)continue;
                d.art.transform.position=Planet.W(d.at)+Vector3.up*(.18f+.13f*Mathf.Sin(signal*3+d.at.x));
                if(sq>(Riding?4:2.25f)||!land.Visible(Pos,d.at))continue;
                if(d.type==3){data.cell=true;Toast("Celda recuperada. Vuelve al buggy en la base.",5);Save();}
                else {data.pack[d.type]++;Burst(d.at,Paper,"+1 "+Workshop.Materials[d.type]);}
                sound.Play("pick");
                if(d.permanent){d.art.enabled=false;d.respawn=50;}
                else {Destroy(d.art.gameObject);drops.RemoveAt(i);}
            }
        }
        void ExpeditionStep(float dt)
        {
            if(Home&&!atBase)
            {
                int kept=data.Deposit(false);ResetTrip();Save();Toast("Base segura  ·  "+kept+" materiales guardados. Traje recargado.");
            }
            atBase=Home;
            if(boost>0&&!Riding)motor.Direction=dashDir;
            motor.Speed=Riding?(data.Has(3)?11.25f:9)*(boost>0?1.8f:1):3.6f*(1+.2f*buffs[5])*(boost>0?3.6f:1);
            boost-=dt;cooldown-=dt;immunity-=dt;hurt-=dt;
            if(Riding&&!Planet.Safe(Pos)&&motor.Direction!=Vector2.zero)
            {
                energy=Mathf.Max(0,energy-dt);
                if(energy<=0){Ride();Toast("Batería vacía. Recupera el vehículo en la base.",6);}
            }
            else if(Planet.Safe(car))energy=Mathf.Min(FullBattery,energy+dt*35);
            UpdateCar();motor.Drive(dt);
            hp=Mathf.Min(MaxHp,hp+buffs[4]*dt*2);
            for(int i=sparks.Count-1;i>=0;i--)
            {
                var s=sparks[i];s.at+=s.motion*dt;if((s.left-=dt)<=0)sparks.RemoveAt(i);
            }
            bool safe=Planet.Safe(Pos);
            foreach(var e in beasts)Hostile(e,dt,safe);
            AutoFire(dt);Projectiles(dt);
            if(hp<=0){Rescue("Traje perforado");return;}
            Scavenge(dt);
            if(xp>=Need)Deal();
        }
    }
}
