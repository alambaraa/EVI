using UnityEngine;
using static OxygenZero.Display;
namespace OxygenZero
{
    public sealed partial class Game
    {
        static readonly string[] symbols={"+","=","X","O","#","||"};
        static readonly Color[] cables={Hex("61e2cd"),Hex("ff9965"),Hex("b8a0ff"),Hex("ffdb67"),Hex("6ac9ff"),Hex("ff7ca3")};
        void DrawRepair()
        {
            var r=repair.Panel;var d=r.Part;
            Panel(832,458,"BANCO   /   "+d.location.ToUpperInvariant(),d.title,false);
            ui.Text("O2   "+tank.Clock,525,21,211,45,21,AirColor,2,Right);
            ui.Text(d.instruction,27,78,783,35,16,Soft);
            ui.Frame(25,118,782,246,Deep,Line);
            ui.Origin+=new Vector2(25,118);
            switch(r)
            {
                case CablePanel c: Wiring(c);break;
                case TankPanel t: Plumbing(t);break;
                case NavPanel n: Flight(n);break;
                case MemoryPanel m: Memory(m);break;
                case EnginePanel e: Tune(e);break;
            }
            ui.Origin-=new Vector2(25,118);
            ui.Text(r.Message,28,372,515,37,17,r.Fault>=0?Rust:Aqua,1);
            ui.Text(r.Success?d.id==5?"El buggy ya puede circular.":"La pieza queda reparada en su banco.":
                r is NavPanel?"Usa A / D, las flechas o arrastra la nave.":r is MemoryPanel?"Usa los botones o las teclas 1 a 4.":"También puedes confirmar con Espacio.",28,405,526,30,15,Soft);
            if(r.Success)
            {
                bool room=data.Cargo<0;
                if(ui.Button(d.id==5?"Subir al buggy":room?"Cargar pieza":"Dejar en banco",571,380,236,54,true))
                {if(room||d.id==5)CollectRepair();else Show(View.Play);return;}
            }
            else if(ui.Button(r.Running?"En curso":d.confirm,571,380,236,54,true,!r.Running))testQueued=true;
            if(ui.Button("×",768,18,42,42,false,true,24))Back();
        }
        void Wiring(CablePanel c)
        {
            int rows=c.ends.Length;
            float Y(int i)=>123+(i-(rows-1)*.5f)*(rows==6?40:69);
            for(int i=0;i<rows;i++)
            {
                int k=c.ends[i];if(!c.linked[k])continue;
                float a=Y(k),b=Y(i);
                ui.Stroke(154,a,235,a,cables[k],6);ui.Stroke(235,a,540,b,Ink,10);
                ui.Stroke(235,a,540,b,cables[k],5);ui.Stroke(540,b,628,b,cables[k],6);
                float t=Mathf.Repeat(signal*1.35f+.1f*i,1);
                ui.Circle(Mathf.Lerp(235,540,t),Mathf.Lerp(a,b,t),8,Paper);
            }
            var p=ui.Pointer-ui.Origin;
            if(c.selected>=0&&ui.Held(new Rect(0,0,782,246)))ui.Stroke(154,Y(c.selected),p.x,p.y,cables[c.selected],5);
            for(int i=0;i<rows;i++)
            {
                for(int side=0;side<2;side++)
                {
                    bool left=side==0;int k=left?i:c.ends[i];float x=left?37:613,y=Y(i);
                    bool select=left&&c.selected==i;
                    bool hit=ui.Button("",x,y-18,132,36,false,c.Active&&!c.linked[k],16,select);
                    ui.Circle(left?153:629,y,21,cables[k]);ui.Circle(left?153:629,y,10,c.linked[k]?Paper:Deep);
                    ui.Text(symbols[k],x+27,y-17,78,34,21,cables[k],2,Mid);
                    if(hit&&left){c.Select(i);sound.Play("tap");}
                    else if(!left&&(hit||ui.Released&&new Rect(x,y-20,132,40).Contains(p)))c.Connect(i);
                }
            }
            if(c.flash>0)for(int i=0;i<9;i++)
            {
                float a=i*2.4f+signal*7;
                ui.Stroke(629+Mathf.Cos(a)*13,Y(c.last)+Mathf.Sin(a)*13,629+Mathf.Cos(a)*28,Y(c.last)+Mathf.Sin(a)*28,Alpha(Paper,c.flash*2.5f),2);
            }
        }
        void Plumbing(TankPanel t)
        {
            ui.Text("ENTRADA",48,9,147,51,17,Aqua,2,Right);ui.Stroke(213,34,275,34,Aqua,12);
            ui.Text("SALIDA",589,184,158,51,17,t.Flow?Aqua:Soft,2);
            ui.Stroke(507,211,569,211,t.Flow?Aqua:Line,12);
            for(int i=0;i<16;i++)
            {
                float x=304+(i%4)*58,y=35+(i/4)*58;
                if(ui.Button("",x-28,y-28,56,56,false,t.Active)){t.Turn(i);sound.Play("tap");}
                Color water=t.wet[i]?Aqua:Soft;
                for(int k=0;k<4;k++)if((t.pipes[i]&(1<<k))!=0)
                {
                    float dx=k==1?29:k==3?-29:0,dy=k==0?-29:k==2?29:0;
                    ui.Stroke(x,y,x+dx,y+dy,water,15);
                    ui.Stroke(x,y,x+dx,y+dy,t.wet[i]?Hex("239eac"):Line,7);
                    if(t.wet[i]){float f=Mathf.Repeat(signal*1.8f,1);ui.Circle(x+dx*f,y+dy*f,5,Paper);}
                }
                ui.Circle(x,y,18,water);ui.Circle(x,y,9,t.wet[i]?Hex("239eac"):Line);
            }
        }
        void Flight(NavPanel n)
        {
            if(n.Running&&ui.Held(new Rect(0,0,782,246)))n.Axis=Mathf.Clamp(((ui.Pointer.x-ui.Origin.x-31)/720-n.ship)*26,-1,1);
            for(int i=0;i<42;i++)ui.Circle(12+(i*113)%757,10+Mathf.Repeat(i*79+n.elapsed*53,222),i%3+1,Soft);
            foreach(var a in n.field)
            {
                float y=a.y*220+10;if(y<6||y>238)continue;
                ui.Box(31+a.x*720-a.r,y-a.r,2*a.r,2*a.r,Color.white,a.turn,garage[7]);
            }
            ui.Box(13+n.ship*720,164,36,57,n.safe>0?Alpha(Aqua,.5f):Color.white,0,garage[6]);
            ui.Box(6,5,183,34,Ink);ui.Text((20-n.elapsed).ToString("00.0")+" s",18,4,91,36,18,Aqua,2);
            for(int i=0;i<3;i++)ui.Box(113+i*22,16,14,14,i<3-n.impacts?Rust:Line,45);
            ui.Box(0,241,782*Mathf.Clamp01(n.elapsed/20),5,Aqua);
        }
        void Memory(MemoryPanel m)
        {
            for(int i=0;i<4;i++)
            {
                int x=231+i%2*163,y=12+i/2*114;
                bool flash=m.pulse==i,can=m.Running&&!m.showing;
                bool hit=ui.Button("",x,y,155,106,false,can);
                ui.Frame(x+4,y+4,147,98,flash?Paper:Color.Lerp(Ink,cables[i],.26f),cables[i],flash?8:3);
                ui.Text((i+1).ToString(),x,y,155,106,38,flash?Ink:cables[i],2,Mid);
                if(hit)m.Press(i);
            }
            ui.Text("RONDA",32,72,168,34,15,Soft,2,Mid);ui.Text(Mathf.Min(3,m.round+1)+" / 3",32,104,168,56,32,Paper,2,Mid);
            ui.Text(m.Success?"LISTO":m.showing?"OBSERVA":m.Running?"REPITE":"EN ESPERA",580,74,178,42,17,Aqua,2,Mid);
            for(int i=0;i<Mathf.Min(5,3+m.round);i++)ui.Circle(614+25*i,137,14,i<m.index?Rust:Line);
        }
        void Tune(EnginePanel e)
        {
            ui.Frame(49,60,684,68,Face,Line,2);
            ui.Box(61+660*(e.target-.1f),65,132,58,Hex("55ca87"));
            for(int i=0;i<=40;i++)ui.Box(60+16.5f*i,65,2,i%5==0?22:10,Ink);
            float x=61+660*e.needle;
            ui.Box(x-3,46,6,97,Paper);ui.Box(x-7,39,14,14,Rust,45);
            for(int i=0;i<5;i++)
            {
                ui.Frame(183+i*85,169,76,45,i<e.hits?Aqua:Face,Line);
                ui.Text("0"+(i+1),183+i*85,169,76,45,18,i<e.hits?Ink:Soft,2,Mid);
            }
        }
    }
}
