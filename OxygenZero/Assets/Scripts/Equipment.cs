using UnityEngine;
using static OxygenZero.Display;
namespace OxygenZero
{
    public sealed partial class Game
    {
        static string Totals(int[] amounts)=>amounts[0]+" / "+amounts[1]+" / "+amounts[2];
        Vector2 Pin(Vector2 v)=>ui.ScreenPoint(cam.WorldToScreenPoint(Planet.W(v)));
        void Field()
        {
            foreach(var e in beasts)
            {
                if(e.life<=0||(Pos-e.at).sqrMagnitude>260)continue;
                var p=Pin(e.at);float w=e.type==3?124:50;
                float y=Pin(e.at+Vector2.down*(e.type==3?2.45f:1.45f)).y;
                ui.Box(p.x-w/2-2,y-2,w+4,9,Deep);ui.Box(p.x-w/2,y,w*e.life/e.max,5,e.type==3?Hex("e393ff"):Rust);
                if(e.type==3)
                {
                    ui.Box(p.x-68,y-27,136,24,Ink);
                    ui.Text(e.life>e.max/2?"REINA   I":"REINA   II",p.x-68,y-27,136,24,14,Paper,2,Mid);
                }
                if(e.wind>0)
                {
                    var q=Pin(e.at+e.aim*6.2f);
                    ui.Stroke(p.x,p.y,q.x,q.y,Alpha(Rust,.45f),9);ui.Stroke(p.x,p.y,q.x,q.y,Paper,2);
                }
            }
            foreach(var s in shots)
            {
                var p=Pin(s.at);var tail=Pin(s.at-s.velocity*.042f);
                Color color=s.enemy?Hex("f74069"):Hex("59fff8");
                ui.Circle(p.x,p.y,s.enemy?22:14,Alpha(color,.42f));
                ui.Stroke(p.x,p.y,tail.x,tail.y,color,s.enemy?10:5);ui.Circle(p.x,p.y,s.enemy?7:4,Paper);
            }
            foreach(var bit in sparks)
            {
                var p=Pin(bit.at);var c=Alpha(bit.color,Mathf.Clamp01(bit.left*5));
                if(bit.text==null)ui.Circle(p.x,p.y,bit.left*16,c);
                else
                {
                    ui.Text(bit.text,p.x-79,p.y+2,160,20,16,Deep,2,Mid);
                    ui.Text(bit.text,p.x-80,p.y,160,20,16,c,2,Mid);
                }
            }
            if(hurt>0)ui.Box(0,0,W,H,Alpha(Hex("ff4334"),hurt));
            if(!Riding&&(Pos-car).sqrMagnitude<145)
            {
                Vector2 p=Pin(car+Vector2.up*1.72f);
                ui.Frame(p.x-65,p.y-12,130,25,Ink,Rust);
                ui.Text(data.buggy?"BUGGY":"BUGGY   /   SOS",p.x-65,p.y-12,130,25,13,Rust,2,Mid);
            }
        }
        void Garage()
        {
            Panel(680,392,"RECUPERACIÓN   /   VEHÍCULO","Buggy de exploración");
            ui.Box(24,99,235,174,Color.white,0,fauna[4]);
            ui.Text("Recoge los materiales del cable este y vuelve a la base para guardarlos.",291,96,358,67,17,Paper,0,Left,true);
            string[] labels={"Chatarra","Circuitos","Celda de energía"};
            int[] amounts={data.stock[0],data.stock[2],data.cell?1:0},need={4,2,1};
            for(int i=0;i<3;i++)
            {
                float y=169+i*39;
                ui.Box(293,y,31,31,Color.white,0,i==2?garage[8]:fauna[6+2*i]);
                ui.Text(labels[i],335,y,212,31,16,Soft);
                ui.Text(amounts[i]+" / "+need[i],550,y,90,31,16,amounts[i]>=need[i]?Aqua:Rust,2,Right);
            }
            ui.Text("Batería    X 106   Y 132",28,309,340,50,16,Aqua,2);
            if(ui.Button(CanFix?"Conectar cables":"Volver",384,308,268,53,true))
            {if(CanFix)OpenRepair(5);else Back();}
        }
        void Shop()
        {
            Panel(832,458,"BASE   /   MEJORAS PERMANENTES","Taller de campaña");
            for(int i=0;i<3;i++)
            {
                float x=365+i*127;
                ui.Box(x,36,35,35,Color.white,0,fauna[6+i]);
                ui.Text(Workshop.Materials[i],x+39,28,89,22,12,Soft,1);
                ui.Text(data.stock[i].ToString(),x+39,48,70,25,18,Paper,2);
            }
            for(int i=0;i<9;i++)
            {
                float x=24+(i%3)*264,y=96+(i/3)*94;
                var price=Workshop.Price[i];bool own=data.Has(i),locked=i>=3&&!data.buggy;
                bool can=!own&&!locked&&data.CanPay(price.x,price.y,price.z);
                bool hit=ui.Button("",x,y,255,86,false,can,16,can);
                ui.Text(Workshop.Items[i],x+12,y+4,229,27,17,own?Aqua:Paper,1);
                ui.Text(Workshop.Help[i],x+12,y+29,232,22,14,Soft);
                if(own||locked)ui.Text(own?"INSTALADO":"REPARA EL BUGGY",x+12,y+54,229,24,13,own?Aqua:Rust,2);
                else for(int j=0;j<3;j++)
                {
                    ui.Box(x+11+j*77,y+54,24,24,Color.white,0,fauna[6+j]);
                    ui.Text(price[j].ToString(),x+42+j*77,y+54,36,24,15,price[j]<=data.stock[j]?Aqua:Rust,2);
                }
                if(hit&&data.Purchase(i))
                {
                    hp=MaxHp;tank.SetCapacity(data.Has(2));energy=FullBattery;
                    UpdateCar();Save();sound.Play("ok");
                }
            }
            ui.Text(data.buggy?"Las compras usan el almacén de la base.":"Reserva 4 de chatarra y 2 circuitos para el buggy.",26,389,516,46,15,Soft);
            if(ui.Button(data.buggy?"Traer buggy":"Reparar buggy",564,389,242,46,true))
            {
                if(!data.buggy)Show(View.Garage);
                else {motor.Mounted=false;car=Parking;energy=FullBattery;UpdateCar();Show(View.Play);Toast("Buggy en el garaje. Batería al máximo.");}
            }
        }
        void ChoosePanel()
        {
            Panel(806,376,"NIVEL "+(level+1)+"   /   ELIGE UNA VENTAJA","Equipo de expedición",false);
            for(int i=0;i<3;i++)
            {
                int k=offers[i];float x=24+256*i;
                Sprite icon=k==3?garage[5]:k==4?garage[4]:k==5?garage[1]:k==2?fauna[7]:garage[3];
                bool take=ui.Button("",x,98,244,204);
                ui.Box(x+87,113,70,70,Color.white,0,icon);
                ui.Text("0"+(i+1),x+14,105,66,33,16,Rust,2);
                ui.Text(Workshop.Perks[k],x+6,186,232,37,21,Aqua,1,Mid);
                ui.Text(k==3&&buffs[3]==0?"Un dron ataca a tu lado.":Workshop.Effects[k],x+17,226,210,56,16,Paper,0,Mid,true);
                if(take){Choose(i);return;}
            }
            ui.Text("La ventaja se mantiene hasta que vuelvas a la base o te rescaten.",26,311,758,46,16,Soft,0,Mid);
        }
    }
}
