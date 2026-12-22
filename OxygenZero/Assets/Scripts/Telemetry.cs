using UnityEngine;
using static OxygenZero.Display;
namespace OxygenZero
{
    public sealed partial class Game
    {
        void MapSymbols(float x,float y,float width,bool mini)
        {
            float s=width/384;
            ui.Picture(chart,x,y,width,256*s,Color.white);
            Vector2 goal=Destination();
            if((Pos-goal).sqrMagnitude>40)
            {
                float tx=x+goal.x*s,ty=y+goal.y*s;
                float r=(mini?7:16)+Mathf.Sin(signal*4)*1.3f;
                ui.Box(tx-r,ty-r,2*r,2*r,Alpha(Rust,.38f),45);
                ui.Box(tx-3,ty-3,6,6,Paper,45);
            }
            if(!mini)
            {
                ui.Text("SALINA ROJA",x+12,y+4,200,30,15,Paper,2);
                ui.Text("FOSA DE BASALTO",x+width-232,y+4,220,30,15,Paper,2,Right);
                foreach(int h in new[]{64,184})
                {
                    float yy=y+h*s;
                    ui.Box(x+width/2-46,yy-28,92,21,Alpha(Ink,.89f));
                    ui.Text(h==64?"Paso norte":"Paso sur",x+width/2-46,yy-28,92,21,13,Paper,1,Mid);
                }
            }
            for(int i=0;i<9;i++)
            {
                if(i!=8&&!data.Known(i))
                {
                    if(!mini&&i<5)
                    {
                        float ax=x+s*Planet.Points[i].x,ay=y+s*Planet.Points[i].y;
                        ui.Circle(ax,ay,21,Ink);ui.Text(data.ids[i].ToString(),ax-11,ay-11,22,22,15,Rust,2,Mid);
                    }
                    continue;
                }
                float px=x+s*Planet.Points[i].x,py=y+s*Planet.Points[i].y;
                if(i==8)
                {
                    float r=mini?8:17;
                    ui.Box(px-r/2,py-r/2,r,r,Paper,45);
                }
                else if(i>=5)
                {
                    float d=mini?12:26;
                    ui.Circle(px,py,d+3,Ink);ui.Circle(px,py,d,Aqua);
                    ui.Text((i-4).ToString(),px-14,py-13,28,26,mini?10:15,Ink,2,Mid);
                }
                else
                {
                    bool done=data.parts[i]==Condition.Installed;
                    int r=mini?8:13;
                    ui.Frame(px-r,py-r,r*2,r*2,done?Ink:Rust,done?Aqua:Deep,1.6f);
                    ui.Text(data.ids[i].ToString(),px-r,py-r,r*2,r*2,mini?11:16,done?Aqua:Ink,2,Mid);
                    if(data.parts[i]==Condition.Ready||data.parts[i]==Condition.Carried)
                    {
                        ui.Stroke(px+r-4,py-r,px+r,py-r+4,Aqua,3);
                        ui.Stroke(px+r,py-r+4,px+r+6,py-r-5,Aqua,3);
                    }
                }
            }
            if(!mini)
            {
                if(!data.cell)ui.Box(x+CellPoint.x*s-12,y+CellPoint.y*s-12,24,24,Color.white,0,garage[8]);
                if(!Riding)ui.Box(x+car.x*s-12,y+car.y*s-12,24,24,Color.white,0,garage[data.buggy?1:0]);
                if(!data.queen)ui.Box(x+300*s-14,y+192*s-14,28,28,Color.white,0,fauna[3]);
            }
            float a=x+Pos.x*s,b=y+Pos.y*s;
            ui.Circle(a,b,mini?13:19,Ink);ui.Arrow(a,b,mini?5:8,motor.Facing,Paper,mini?2:3);
        }
        void Map()
        {
            Panel(832,458,"CARTA DE SUPERFICIE   /   NORTE ARRIBA","Red de servicio");
            ui.Text($"X {(int)Pos.x:000}   Y {(int)Pos.y:000}",478,39,259,40,17,Aqua,2,Right);
            MapSymbols(24,93,516,false);
            ui.Text("HITOS",563,88,228,27,15,Aqua,2);
            for(int i=0;i<9;i++)
            {
                int k=i==0?8:i-1;
                float y=120+i*30;
                bool known=k==8||data.Known(k);
                string id=k==8?"B":k<5?data.ids[k].ToString():"S"+(k-4);
                ui.Text(known||k<5?id:"·",562,y,31,26,14,k>=5?Aqua:Rust,2,Mid);
                ui.Text(k==8?"Base":known?Planet.Names[k]:k<5?parts[k].title+"  ·  ?":"Sin explorar",600,y,202,26,15,known?Paper:Soft,known?1:0);
            }
            ui.Text(data.buggy?"Vehículo   "+(int)car.x+" / "+(int)car.y+"\n"+(data.queen?"Taller de toberas desbloqueado.":"La reina vigila el taller al sureste."):data.cell?"Celda recuperada.\nRepara el buggy en la base.":"Sigue el cable al este.\nBatería   106 / 132",561,394,263,47,14,Soft);
        }
        void Dpad()
        {
            float x=105,y=H-105;
            Vector2[] dirs={Vector2.down,Vector2.left,Vector2.up,Vector2.right};
            touchMove=Vector2.zero;
            for(int i=0;i<4;i++)
            {
                Vector2 v=dirs[i],p=new Vector2(x,y)+v*55;
                Rect box=new Rect(p.x-28,p.y-28,56,56);
                bool down=ui.Held(box);
                ui.Frame(box.x,box.y,56,56,down?Face:Alpha(Ink,.83f),down?Paper:Line);
                ui.Arrow(p.x,p.y,12,v,down?Rust:Paper,4);
                if(down)touchMove=v;
            }
        }
        Vector2 Destination()
        {
            if(data.Cargo>=0||data.Installed==5)return Planet.Points[8];
            if(!data.buggy)return data.cell?car:CellPoint;
            for(int i=0;i<5;i++)if(data.parts[i]!=Condition.Installed)
                return i==4&&!data.queen?new Vector2(300,192):Planet.Points[i];
            return Planet.Points[8];
        }
        string Guide()
        {
            if(data.Cargo>=0||data.Installed==5)return "Bahía de la base   ·   72 / 132";
            if(!data.buggy)return data.cell?"Vuelve al buggy   ·   F para reparar":"Batería   →   X 106   Y 132";
            for(int i=0;i<5;i++)if(data.parts[i]!=Condition.Installed)
                return parts[i].title+"   ·   "+Planet.Points[i].x+" / "+Planet.Points[i].y;
            return "Base   ·   72 / 132";
        }
        void Hud()
        {
            Field();float x=20,y=18;
            bool small=W<1050;bool safe=Planet.Safe(Pos);
            int focus=Focus,carried=data.Cargo;
            foreach(var sign in Planet.Signs)
            {
                if((sign.at-Pos).sqrMagnitude>100)continue;
                var anchor=ui.ScreenPoint(cam.WorldToScreenPoint(Planet.W(sign.at+new Vector2(-2.8f,-2.8f))));
                float span=sign.text.Length*8.6f+51;
                ui.Frame(anchor.x-span/2,anchor.y-34,span,31,Ink,Rust);
                ui.Arrow(anchor.x-span/2+17,anchor.y-19,7,sign.bearing,Rust,2);
                ui.Text(sign.text,anchor.x-span/2+33,anchor.y-34,span-38,31,14,Paper,1);
            }
            // Etiquetas ancladas a la escena, antes de los instrumentos del casco.
            for(int i=0;i<Planet.Points.Length;i++)
            {
                if(i<8&&!data.Known(i))continue;
                if(!Planet.Near(Pos,i,i>=10?6:11))continue;
                Vector3 worldPos=Planet.W(Planet.Points[i]);
                worldPos.y+=i<5?5.95f:i==8?1.65f:i>=10?1.4f:4.25f;
                Vector2 pin=ui.ScreenPoint(cam.WorldToScreenPoint(worldPos));
                if(pin.y<4||pin.x<20||pin.x>W-20)continue;
                string tag=i<5?data.ids[i]+"   "+parts[i].title:i<8?"O2   S"+(i-4):i==8?"BAHÍA":i==9?"O2":"REGISTRO";
                float width=tag.Length*8.6f+24;
                ui.Frame(pin.x-width/2,pin.y-13,width,26,Ink,i==focus?Paper:Line);
                ui.Text(tag,pin.x-width/2,pin.y-13,width,26,13,i<5?Rust:Aqua,2,Mid);
            }
            ui.Frame(x,y,212,159,Ink,Line);ui.Box(x,y,4,159,AirColor);
            ui.Text("O2",x+15,y+9,40,40,17,AirColor,2);
            ui.Text(tank.Clock,x+51,y+4,141,49,32,Paper,2,Right);
            ui.Box(x+16,y+55,178,5,Line);ui.Box(x+16,y+55,(float)tank.Air/tank.Capacity*178,5,AirColor);
            ui.Text(safe?"REFUGIO":tank.Air<=30?"¡CRÍTICO!":tank.Air<=90?"RESERVA":Riding?"BUGGY":"TRAJE",x+15,y+65,103,23,14,AirColor,2);
            ui.Text("PV "+Mathf.CeilToInt(hp),x+110,y+65,84,23,14,Paper,2,Right);
            ui.Box(x+16,y+92,178,5,Line);ui.Box(x+16,y+92,178*hp/MaxHp,5,Rust);
            ui.Text("NV "+level+"    "+xp+"/"+Need+" EXP",x+15,y+103,184,22,13,Soft,2);
            ui.Box(x+16,y+129,178,4,Line);ui.Box(x+16,y+129,178*Mathf.Clamp01((float)xp/Need),4,Aqua);
            ui.Text(Riding?"BATERÍA   "+Mathf.CeilToInt(100*energy/FullBattery)+" %":motor.Soft?"SAL BLANDA":"LÁSER AUTOMÁTICO",x+15,y+134,184,22,12,Paper,2);
            ui.Frame(x,y+164,212,44,Ink,Line);
            for(int i=0;i<3;i++)
            {
                ui.Box(x+8+i*68,y+171,29,29,Color.white,0,fauna[6+i]);
                ui.Text((Home?data.stock[i]:data.pack[i]).ToString(),x+40+i*68,y+171,36,29,15,Paper,2);
            }
            float mapW=small?146:187,mapX=W-20-mapW;
            ui.Frame(mapX-6,y,mapW+12,mapW*2/3+39,Ink,Line);
            MapSymbols(mapX,y+6,mapW,true);
            ui.Text(Pos.x>=192?"FOSA DE BASALTO":"SALINA ROJA",mapX+4,y+7+mapW*2/3,mapW-8,28,small?12:14,Paper,2);
            ui.Text("N",mapX+mapW-26,y+7+mapW*2/3,22,28,13,Aqua,2,Right);
            float buttonsY=y+mapW*2/3+47;
            if(ui.Button(touch?"Mapa":"M",mapX-6,buttonsY,(mapW-2)/3,40,false,true,14))Show(View.Chart);
            if(ui.Button(touch?"Carga":"I",mapX-1+(mapW-2)/3,buttonsY,(mapW-2)/3,40,false,true,14))Show(View.Inventory);
            if(ui.Button(touch?"II":"Esc",mapX+4+2*(mapW-2)/3,buttonsY,(mapW-2)/3,40,false,true,14))Show(View.Pause);
            float cy=touch?233:H-90;
            bool compact=touch&&H<510;
            float bars=cy+(compact?25:37);
            ui.Frame(20,cy,212,compact?51:72,Ink,Line);
            ui.Text(carried<0?"COHETE     "+data.Installed+"/5":"CARGA   "+parts[carried].title.ToUpperInvariant(),33,cy+(compact?0:6),186,25,14,carried<0?Paper:Rust,2);
            for(int i=0;i<5;i++)
            {
                var c=data.parts[i];
                ui.Box(34+i*37,bars,32,21,c==Condition.Installed?Aqua:c==Condition.Carried?Rust:Line);
                ui.Text(data.ids[i].ToString(),34+i*37,bars,32,21,13,c==Condition.Broken?Paper:Ink,2,Mid);
            }
            if(touch)Dpad();
            if(!Home&&data.Cargo<0&&data.buggy&&toastTime<=0&&age<5)
            {
                ui.Box(W/2-137,20,274,38,Alpha(Ink,.89f));
                ui.Text(Guide(),W/2-137,20,274,38,15,Paper,2,Mid);
            }
            float keyY=touch?H-145:H-74;
            if(Home&&ui.Button(touch?"Taller":"T   Taller",W-211,keyY,191,49))Show(View.Shop);
            if(!Home&&ui.Button(cooldown>0?cooldown.ToString("0.0")+" s":(touch?"":"Espacio   ")+(Riding?"Turbo":"Esquiva"),W-211,keyY,191,49,false,cooldown<=0&&(!Riding||data.Has(4)),15))Boost();
            if((Riding||AtCar)&&ui.Button((touch?"":"F   ")+(Riding?"Bajar":data.buggy?"Subir":"Reparar"),W-211,keyY-57,191,49,false,true,16))Ride();
            if(tank.Charging)
            {
                ui.Frame(W/2-160,H/2+57,320,58,Ink,Aqua);
                ui.Text("Recargando     "+(4-tank.Charge).ToString("0.0")+" s",W/2-140,H/2+60,280,35,17,Paper,2,Mid);
                ui.Box(W/2-140,H/2+99,280*tank.Charge/4,5,Aqua);
            }
            if(focus>=0||tank.Charging||AtCar)
            {
                float bx=touch?W-263:W/2-148;
                if(ui.Button((touch?"":"[ E ]    ")+ActionText(focus),bx,H-79,touch?242:296,54,true,true,16))Interact();
            }
            else if(touch)
            {
                if(ui.Button("Acción",W-156,H-93,134,68))Interact();
            }
            else if(Home||!data.buggy||data.Cargo>=0)
            {
                ui.Box(W/2-177,H-66,354,40,Alpha(Ink,.9f));
                ui.Text(Guide(),W/2-177,H-66,354,40,15,Paper,2,Mid);
            }
            if(toastTime>0)
            {
                float w=Mathf.Min(W-490,Mathf.Max(270,toast.Length*8.5f+44));
                ui.Box(W/2-w/2,20,w,56,Alpha(Ink,.94f));ui.Text(toast,W/2-w/2+10,20,w-20,56,15,Paper,1,Mid,true);
            }
        }
    }
}
