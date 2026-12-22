using System;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;
namespace OxygenZero
{
    public interface IRepairPanel
    {
        void Begin(PieceDefinition part);
        void Test();
        void Step(float dt);
        void Cancel();
        event Action<int> Solved;
    }
    public abstract class Repair : IRepairPanel
    {
        public PieceDefinition Part {get;private set;}
        public string Message {get;protected set;}="";
        public int Fault {get;protected set;}=-1;
        public bool Success {get;private set;}
        public bool Running {get;protected set;}
        public event Action<int> Solved,Tone;
        bool closed;
        public bool Active=>!closed&&!Success;
        public static Repair Create(int id)=>id switch {
            0=>new CablePanel(6),1=>new TankPanel(),2=>new NavPanel(),3=>new MemoryPanel(),
            4=>new EnginePanel(),5=>new CablePanel(3),_=>throw new ArgumentOutOfRangeException(nameof(id))};
        public void Begin(PieceDefinition part){Part=part;}
        public void Cancel(){closed=true;Solved=null;Tone=null;Running=false;}
        protected void Beep(int i)=>Tone?.Invoke(i);
        protected void Win()
        {
            if(!Active)return;
            Fault=-1;Success=true;Running=false;Message=Part.success;Solved?.Invoke(Part.id);
        }
        public abstract void Test();
        public virtual void Step(float dt){}
    }
    public sealed class CablePanel:Repair
    {
        public int selected=-1,matched;
        public readonly int[] ends;
        public readonly bool[] linked;
        public float flash;
        public int last=-1;
        public CablePanel(int count)
        {
            ends=new int[count];linked=new bool[count];
            for(int i=0;i<count;i++)ends[i]=i;
            for(int i=count-1;i>0;i--)
            {
                int j=Random.Range(0,i);
                (ends[i],ends[j])=(ends[j],ends[i]);
            }
            Message="Elige un cable a la izquierda.";
        }
        public void Select(int i){if(Active&&!linked[i]){selected=i;Fault=-1;Message="Busca su pareja a la derecha.";}}
        public void Connect(int i)
        {
            if(!Active||selected<0||linked[ends[i]])return;
            last=i;flash=.4f;
            if(ends[i]!=selected){Fault=i;Message="Polaridad incorrecta. Prueba otro contacto.";Beep(-1);return;}
            linked[selected]=true;matched++;Beep(selected%4);selected=Fault=-1;
            Message=matched==ends.Length?"Circuito listo. Confirma la conexión.":matched+" de "+ends.Length+" cables conectados";
        }
        public override void Step(float dt)=>flash=Mathf.Max(0,flash-dt);
        public override void Test()
        {
            if(!Active)return;
            if(matched==ends.Length)Win();else {Fault=ends.Length;Message="Quedan contactos sin conectar.";}
        }
    }
    public sealed class TankPanel:Repair
    {
        // Bits en sentido horario desde el norte. El caudal sólo pasa por juntas enfrentadas.
        public static readonly int[] Route={10,12,3,10, 5,3,12,5, 6,6,9,3, 9,3,10,10};
        public readonly int[] pipes=(int[])Route.Clone();
        public readonly bool[] wet=new bool[16];
        public bool Flow=>wet[15]&&(pipes[15]&2)!=0;
        public TankPanel()
        {
            for(int i=0;i<16;i++)
                for(int n=Random.Range(0,4);n>0;n--)Turn(i);
            pipes[0]=5;Flood();Message="Entrada al oeste. Salida al este.";
        }
        public void Turn(int i)
        {
            if(!Active)return;
            pipes[i]=(pipes[i]<<1&15)|(pipes[i]>>3);Fault=-1;Flood();
            Message=Flow?"Hay flujo. Presuriza el depósito.":"Gira los codos y los tramos rectos.";
        }
        void Flood()
        {
            Array.Clear(wet,0,16);if((pipes[0]&8)==0)return;
            var queue=new Queue<int>();queue.Enqueue(0);wet[0]=true;
            int[] delta={-4,1,4,-1};
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                for(int k=0;k<4;k++)
                {
                    if((pipes[i]&(1<<k))==0||k==1&&i%4==3||k==3&&i%4==0)continue;
                    int j=i+delta[k];
                    if(j<0||j>=16||wet[j]||(pipes[j]&(1<<((k+2)%4)))==0)continue;
                    wet[j]=true;queue.Enqueue(j);
                }
            }
        }
        public override void Test()
        {
            if(!Active)return;
            if(Flow)Win();else {Fault=0;Message="La corriente aún no llega a la salida.";}
        }
    }
    public sealed class NavPanel:Repair
    {
        public sealed class Stone{public float x,y,r,speed,turn;}
        public readonly List<Stone> field=new();
        public float Axis,ship=.5f,elapsed,safe;
        public int impacts;
        float next;
        public NavPanel(){Message="Pulsa Iniciar vuelo cuando estés listo.";}
        public override void Test()
        {
            if(!Active||Running)return;
            field.Clear();elapsed=safe=next=0;impacts=0;ship=.5f;Fault=-1;Running=true;Message="Mantén el rumbo.";
        }
        public override void Step(float dt)
        {
            if(!Active||!Running)return;
            ship=Mathf.Clamp(ship+Axis*dt*.74f,.033f,.967f);
            elapsed+=dt;safe-=dt;next-=dt;
            if(next<=0)
            {
                next=.46f-elapsed*.011f;
                field.Add(new Stone{x=Random.Range(.035f,.965f),y=-.08f,r=Random.Range(12f,22f),
                    speed=Random.Range(.45f,.68f)+elapsed*.015f,turn=Random.Range(0,360)});
            }
            for(int i=field.Count-1;i>=0;i--)
            {
                var a=field[i];a.y+=dt*a.speed;a.turn+=dt*76;
                if(a.y>1.08f){field.RemoveAt(i);continue;}
                Vector2 difference=new((ship-a.x)*720,(.84f-a.y)*220);
                if(safe<=0&&difference.magnitude<a.r+11)
                {
                    field.RemoveAt(i);impacts++;safe=1.35f;Beep(-1);
                    if(impacts==3){Running=false;Fault=0;Message="Casco dañado. Reinicia el vuelo.";return;}
                }
            }
            if(elapsed>=20)Win();
        }
    }
    public sealed class MemoryPanel:Repair
    {
        public readonly int[] sequence=new int[5];
        public int round,index,pulse=-1;
        public bool showing;
        float timer;
        public MemoryPanel(){Message="Pulsa Escuchar para recibir la señal.";for(int i=0;i<5;i++)sequence[i]=Random.Range(0,4);}
        public override void Test()
        {
            if(!Active||Running)return;
            Running=showing=true;Fault=pulse=-1;index=0;timer=.35f;Message="Escucha y observa.";
        }
        public override void Step(float dt)
        {
            if(!Active||!Running)return;
            timer-=dt;if(timer>0)return;
            if(pulse>=0){pulse=-1;timer=.18f;return;}
            if(!showing)return;
            if(index==3+round){showing=false;index=0;Message="Ahora tú. Repite la señal.";return;}
            pulse=sequence[index++];timer=.44f;Beep(pulse);
        }
        public void Press(int i)
        {
            if(!Active||!Running||showing)return;
            if(sequence[index]!=i)
            {
                Fault=i;Running=false;pulse=-1;Message="Señal incorrecta. Repite esta ronda.";Beep(-1);return;
            }
            pulse=i;timer=.19f;index++;Beep(i);
            if(index!=3+round)return;
            Running=false;round++;pulse=-1;
            if(round==3)Win();else Test();
        }
    }
    public sealed class EnginePanel:Repair
    {
        public float needle,target=.56f;
        public int hits;
        float phase;
        public EnginePanel(){Message="Pulsa al entrar en la zona verde.";}
        public override void Step(float dt)
        {
            if(!Active)return;
            phase+=dt*(.68f+.16f*hits);needle=Mathf.PingPong(phase,1);
        }
        public override void Test()
        {
            if(!Active)return;
            if(Mathf.Abs(needle-target)>.1f){Fault=0;Message="Fuera de fase. Conservas los aciertos.";return;}
            Beep(hits%4);hits++;Fault=-1;
            if(hits==5){Win();return;}
            target=target>.5f?Random.Range(.15f,.37f):Random.Range(.63f,.85f);
            Message=hits+" de 5 impulsos estables";
        }
    }
}
