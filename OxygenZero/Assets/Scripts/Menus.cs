using UnityEngine;
using static OxygenZero.Display;

namespace OxygenZero
{
    public sealed partial class Game
    {
        float W=>ui.W;
        float H=>ui.H;
        void Draw()
        {
            switch(mode)
            {
                case View.Title: Title();break;
                case View.Intro: Intro();break;
                case View.Play: Hud();break;
                case View.Shop: Shop();break;
                case View.Perk: ChoosePanel();break;
                case View.Garage: Garage();break;
                case View.Pause: Pause();break;
                case View.Settings: Settings();break;
                case View.Controls: Controls();break;
                case View.Inventory: Inventory();break;
                case View.Chart: Map();break;
                case View.Log: Log();break;
                case View.Repair: DrawRepair();break;
                case View.Console: ConsolePanel();break;
                case View.Confirm: Confirmation();break;
                case View.Launch: Launch();break;
                case View.Credits: Credits();break;
                case View.Rescue:
                    ui.Dim(Mathf.Clamp01(1.7f-age*.55f));ui.Text("SEÑAL PERDIDA",0,H*.40f,W,50,31,Paper,1,Mid);
                    ui.Text(cause+"  ·  Rescate en la base  ·  Materiales perdidos   "+lost,0,H*.40f+50,W,34,18,Aqua,0,Mid);break;
                case View.Loading:
                    ui.Dim(1);ui.Text("ENLAZANDO CON LA BALIZA…",0,H*.5f-25,W,50,18,Aqua,2,Mid);break;
            }
            ui.Origin=Vector2.zero;
        }
        void Title()
        {
            ui.Backdrop(cover,1.035f,Mathf.Sin(age*.11f)*8);ui.Shade(W*.73f);
            float x=W*.073f, y=H*.49f-208;
            ui.Box(x,y+6,32,3,Rust);ui.Text("EXPEDICIÓN   /   02",x+44,y-7,340,29,15,Aqua,2);
            ui.Text("OXYGEN",x-4,y+22,440,82,75,Paper,1);
            ui.Text("ZERO",x-4,y+91,350,82,75,Rust,1);
            ui.Text("Cinco minutos de aire. Una salida más.",x,y+185,412,35,20,Paper,0);
            bool exists=data!=null;
            float b=y+243;float width=278;
            if(exists)
            {
                if(ui.Button("Continuar    ·    "+data.Installed+" / 5",x,b,width,48,true))Change("Mundo");
                b+=56;
            }
            if(ui.Button("Nueva partida",x,b,width,48,!exists)){if(exists)Ask(Question.New);else StartNew();}
            if(ui.Button("Ajustes",x,b+56,135,44,false,true,16))Show(View.Settings);
            if(ui.Button("Controles",x+143,b+56,135,44,false,true,16))Show(View.Controls);
            if(!touch && ui.Button("Salir",x,b+108,width,40,false,true,15))Ask(Question.Exit);
            if(exists&&data.ending)ui.Text("TRANSMISIÓN COMPLETADA",W-268,H-52,235,32,14,Aqua,2,Right);
        }
        void Intro()
        {
            ui.Backdrop(cover,1.1f-Mathf.Min(1,age/19)*.09f);
            ui.Box(-100,H-163,W+200,264,Alpha(Ink,.94f));
            int page=Mathf.Min(2,(int)(age/5));
            string[] pages={"Una baliza de la colonia pedía ayuda. Al descender, una nube de partículas inutilizó el navegador.",
                "El anillo de carga amortiguó el golpe. Los raíles de servicio llevaron los cinco módulos a sus talleres.",
                "Repara los cinco sistemas y tráelos de uno en uno. Recoge la batería al este para reparar el buggy. El traje dispara solo."};
            ui.Text("01   /   ATERRIZAJE DE EMERGENCIA",36,H-151,W-80,30,15,Aqua,2);
            ui.Text(pages[page],36,H-117,W-264,76,19,Paper,0,Left,true);
            if(subtitles)ui.Text(page==0?"[Se sella la segunda capa del visor.]":page==2?"[Consola] Reserva exterior de cinco minutos.":"[Baliza de servicio] Solicitud pendiente.",36,H-43,W-230,28,14,Soft);
            if(ui.Button(page<2?"Siguiente":"Salir al exterior",W-202,H-106,170,54,true)||age>18)
            {
                if(page<2)age=(page+1)*5;else Change("Mundo");
            }
        }
        void Panel(float w,float h,string kicker,string name,bool close=true)
        {
            if(!world)ui.Backdrop(cover,1.03f);
            ui.Dim(.68f);ui.Origin=new Vector2((W-w)*.5f,(H-h)*.5f);
            ui.Box(6,7,w,h,Alpha(Deep,.5f)); ui.Frame(0,0,w,h,Ink,Line,1.5f);
            ui.Box(0,0,64,4,Rust);
            ui.Text(kicker,26,14,w-96,26,14,Aqua,2);
            ui.Text(name,25,40,w-86,44,30,Paper,1);
            if(close && ui.Button("×",w-64,18,44,42,false,true,25))Back();
        }
        void Pause()
        {
            Panel(424,400,"SIMULACIÓN DETENIDA","Pausa",false);
            if(ui.Button("Reanudar",30,108,364,54,true))Back();
            if(ui.Button("Controles",30,172,364,54))Show(View.Controls);
            if(ui.Button("Ajustes",30,236,364,54))Show(View.Settings);
            if(ui.Button("Volver al título",30,300,364,54))Ask(Question.Back);
        }
        void Controls()
        {
            Panel(732,438,"GUÍA DE CAMPO","Controles");
            string[] keys=touch?new[]{"Cruceta","Acción","Esquiva","Buggy","Taller","Mapa / Carga","Pausa"}:new[]{"WASD  /  Flechas","E","Espacio","F","T","M  /  I","Esc"};
            string[] desc={"Muévete. El traje apunta y dispara solo.","Usa un banco, carga una pieza o instálala.","Esquiva o usa el turbo si está instalado.","Repara el buggy, sube o baja del vehículo.","Compra mejoras o recupera el buggy en la base.","Consulta la ruta, los recursos y el diario.","Cierra el panel o detén la partida."};
            for(int i=0;i<keys.Length;i++)
            {
                int y=93+i*36;ui.Box(26,y,680,1,Line);
                ui.Text(keys[i],28,y,202,35,16,Aqua,2);ui.Text(desc[i],232,y,470,35,16,Paper);
            }
            ui.Text("Las reparaciones consumen aire. Recarga en la base o en S1, S2 y S3. Un rescate cuesta la mitad de la mochila. Las ventajas duran una salida.",28,353,670,65,16,Rust,0,Left,true);
        }
        bool Stepper(string label,string value,int row,ref int n,int max)
        {
            int y=101+row*62;int before=n;
            ui.Text(label,30,y,270,48,18,Paper,1);
            if(ui.Button("−",304,y,51,46,false,n>0,23))n--;
            ui.Text(value,358,y,119,46,19,Aqua,2,Mid);
            if(ui.Button("+",480,y,51,46,false,n<max,23))n++;
            return n!=before;
        }
        void Settings()
        {
            Panel(564,398,"PREFERENCIAS","Ajustes");
            bool changed=Stepper("Volumen general",master*10+" %",0,ref master,10);
            bool alarm=Stepper("Volumen de avisos",warnings*10+" %",1,ref warnings,10);
            changed|=Stepper("Escala de interfaz",100+zoom*25+" %",2,ref zoom,2);
            ui.Text("Subtítulos",30,286,240,46,18,Paper,1);
            if(ui.Button(subtitles?"Activados":"Desactivados",304,287,227,46,false,true,17,subtitles)){subtitles=!subtitles;changed=true;}
            ui.Text("Los cambios se guardan automáticamente.",30,350,510,25,14,Soft);
            if(changed||alarm){StoreSettings();sound.Play(alarm?"low":"tap",alarm);}
        }
        void Confirmation()
        {
            string[] titles={"¿Empezar de nuevo?","¿Volver al título?","¿Salir del juego?","¿Iniciar despegue?"};
            string[] details={"Se reemplazará tu única partida guardada. Perderás las reparaciones, los registros y los descubrimientos de esta expedición.",
                "Volverás a la base con el traje lleno. La pieza en tránsito regresará reparada a su banco. Conservarás los sistemas instalados.",
                "Podrás volver a abrir Oxygen Zero cuando quieras.","Los cinco sistemas están en línea. Miga subirá a bordo y enviaremos una respuesta a la baliza de la colonia."};
            Panel(577,293,"CONFIRMACIÓN",titles[(int)question],false);
            ui.Text(details[(int)question],28,92,519,103,18,Soft,0,Left,true);
            if(ui.Button("Cancelar",28,211,247,53))Back();
            if(ui.Button(question==Question.Lift?"Despegar":"Confirmar",291,211,256,53,true))Confirm();
        }
        void ConsolePanel()
        {
            Panel(648,383,"BAHÍA   /   BASE",data.Installed==5?"Cinco sistemas en línea":"Sistemas del cohete");
            for(int i=0;i<5;i++)
            {
                float x=26+i*120;bool ready=data.parts[i]==Condition.Installed;
                ui.Frame(x,104,112,139,Face,ready?Aqua:Line);
                ui.Box(x+22,115,68,70,ready?Color.white:Alpha(Color.white,.52f),0,parts[i].icon);
                ui.Text(parts[i].title,x,187,112,27,15,Paper,1,Mid);
                ui.Text(ready?"En línea":"Pendiente",x,213,112,22,13,ready?Aqua:Soft,0,Mid);
            }
            ui.Text(data.Installed==5?"Miga espera junto a la rampa.":"Instala un módulo en cada viaje.",28,283,366,56,17,Soft);
            if(data.Installed<5){if(ui.Button("Taller",407,283,213,54,true))Show(View.Shop);}
            else if(ui.Button("Despegar",407,283,213,54,true))Ask(Question.Lift);
        }
        void Inventory()
        {
            Panel(824,450,"INVENTARIO    /    "+data.Installed+" DE 5 SISTEMAS","Bastidor y diario");
            ui.Text("CARGA   "+(data.Cargo<0?"0/1    VACÍO":"1/1    "+parts[data.Cargo].title.ToUpperInvariant()),385,43,344,33,15,Rust,2,Right);
            for(int i=0;i<5;i++)
            {
                float y=100+64*i;
                ui.Box(25,y,361,58,Face);ui.Box(35,y+5,47,48,Color.white,0,parts[i].icon);
                ui.Text(parts[i].title,96,y+3,184,28,17,Paper,1);
                ui.Text(parts[i].location,96,y+29,185,24,14,Soft);
                ui.Text(States[(int)data.parts[i]],253,y,121,58,15,data.parts[i]==Condition.Installed?Aqua:Rust,1,Right);
            }
            ui.Text("REGISTROS DE SERVICIO",412,97,372,31,15,Aqua,2);
            for(int i=0;i<3;i++)
            {
                bool read=(data.records&(1<<i))!=0;
                if(ui.Button(read?new[]{"Central","Observatorio","Taller"}[i]:"—",412+130*i,137,123,44,false,read,14,entry==i&&read))entry=i;
            }
            ui.Text("MOCHILA   "+Totals(data.pack)+"      BASE   "+Totals(data.stock),414,365,383,27,13,Aqua,2);
            ui.Text("Chatarra   /   Cristal   /   Circuitos",414,394,383,27,14,Soft);
            ui.Text((data.records&(1<<entry))!=0?Planet.Logs[entry]:"Acércate a los terminales de la central, el observatorio y el taller para recuperar los registros de la colonia.",414,196,374,158,16,Paper,0,TextAnchor.UpperLeft,true);
        }
        void Log()
        {
            Panel(648,343,"REGISTRO DE SERVICIO    /    0"+(entry+1),Planet.Names[10+entry]);
            ui.Text(Planet.Logs[entry],26,97,588,166,19,Paper,0,Left,true);
            ui.Text((tank.Air<=30?"! CRÍTICO   ":tank.Air<=90?"! RESERVA   ":"AIRE   ")+tank.Clock,26,273,295,41,17,AirColor,2);
            if(ui.Button("Cerrar",429,266,188,51,true))Back();
        }
        void Launch()
        {
            if(age>3.7f)
            {
                ui.Backdrop(orbit,1.12f-.01f*(age-3.7f));
                ui.Dim(Mathf.Clamp01(1-(age-3.7f)*1.5f));
                if(subtitles || age>7)
                {
                    ui.Box(0,H-111,W,111,Alpha(Ink,.9f));
                    ui.Text(age<7?"[Consola] Estado de la colonia transmitido.":"«Mantenimiento completado».",0,H-92,W,62,24,Paper,1,Mid);
                }
            }
            else if(subtitles)
            {
                ui.Box(0,H-83,W,83,Alpha(Ink,.9f));ui.Text(age<1.6f?"[Miga sube por la rampa.]":"[Escotilla cerrada. Encendido.]",0,H-78,W,68,19,Paper,1,Mid);
            }
        }
        void Credits()
        {
            ui.Backdrop(orbit);ui.Shade(W*.82f);
            float x=W*.075f,y=H*.5f-165;
            ui.Text("TRANSMISIÓN RECIBIDA",x,y,540,32,16,Aqua,2);
            ui.Text("OXYGEN ZERO",x-3,y+38,630,74,55,Paper,1);
            ui.Text("Diseño y desarrollo",x,y+143,460,30,17,Soft);
            ui.Text("Anass Lambaraa",x,y+173,460,41,27,Paper,1);
            ui.Text("Entretenimiento y Videojuegos",x,y+219,480,37,17,Soft);
            if(ui.Button("Volver al título",x,y+293,257,52,true)||age>24)Change("Inicio");
        }
    }
}
