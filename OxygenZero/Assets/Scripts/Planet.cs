using System.Collections.Generic;
using UnityEngine;

namespace OxygenZero
{
    // Coordenadas de carta: origen NO, eje Y hacia el sur. La conversión sólo se hace al dibujar.
    public static class Planet
    {
        public const int Width = 384, Height = 256, Base = 8, Inlet = 9;
        public static readonly Vector2Int[] Points = {
            new(40,56), new(135,208), new(252,46), new(344,98), new(300,202),
            new(138,106), new(243,130), new(327,162), new(72,132), new(68,132),
            new(36,57), new(248,47), new(296,203)
        };
        public static readonly string[] Names = { "Central eléctrica", "Planta de bombeo", "Observatorio",
            "Repetidor", "Taller de toberas", "Estación S1", "Estación S2", "Estación S3", "Bahía de instalación",
            "Boquilla de la base", "Registro de la central", "Registro del observatorio", "Registro del taller" };
        public static readonly string[] Logs = {
            "«Dejad el circuito de servicio alimentado.»\n\nLa cuadrilla cortó la corriente de las viviendas antes de evacuar. Los tres puestos de aire siguen conectados a la línea auxiliar.",
            "«La última cuadrilla cruzó por el paso sur.»\n\nLa falla cedió al amanecer. Todos llegaron al transporte. La baliza quedó en espera de una respuesta de mantenimiento.",
            "«Todo módulo a la bancada compatible más próxima.»\n\nAl caer la nave, los raíles detectaron cinco acoples sueltos. La planta continuó su turno sin nadie a los mandos."
        };
        // Extremos de los tendidos. Cada fila es un tramo cardinal.
        public static readonly int[,] Tracks = {
            {72,132,72,56},{72,56,40,56},{72,132,138,132},{138,132,138,64},
            {138,64,252,64},{252,64,252,46},{243,64,243,184},
            {243,130,327,130},{292,130,292,98},{292,98,344,98},
            {327,130,327,184},{72,132,72,184},{72,184,327,184},{135,184,135,208},{300,184,300,202}
        };
        public static readonly (Vector2 at,Vector2 bearing,string text)[] Signs={
            (new(72,56),Vector2.left,"Central"), (new(72,184),Vector2.right,"Planta y paso sur"),
            (new(135,184),Vector2.up,"Bombeo"), (new(138,132),Vector2.down,"Paso norte"),
            (new(138,64),Vector2.right,"Fosa de Basalto"), (new(243,64),Vector2.right,"Observatorio"),
            (new(252,64),Vector2.down,"Cúpula"),(new(243,184),Vector2.down,"Puesto de aire"),
            (new(292,130),Vector2.down,"Repetidor"),(new(292,98),Vector2.right,"Antena"),
            (new(327,130),Vector2.up,"Puesto de aire"), (new(300,184),Vector2.up,"Taller de toberas"),
            (new(327,184),Vector2.down,"Puesto de aire"), (new(192,64),Vector2.left,"Salina Roja"),
            (new(192,184),Vector2.left,"Salina Roja")
        };
        public static Vector3 W(Vector2 v) => new Vector3(v.x,-v.y,0);
        public static Vector2 P(Vector3 v) => new Vector2(v.x,-v.y);
        public static bool Near(Vector2 p, int i, float radius) => (p-Points[i]).sqrMagnitude <= radius*radius;
        public static bool Safe(Vector2 p) => Near(p,Base,6) || Near(p,5,3) || Near(p,6,3) || Near(p,7,3);
        public static int Focus(Vector2 p)
        {
            float best = 2.25f;
            int id = -1;
            for (int i=0;i<Points.Length;i++)
            {
                float d=(p-Points[i]).sqrMagnitude;
                if (d < best || (id < 0 && d <= best)) { id = i; best = d; }
            }
            return id;
        }
        public static bool Crossing(int y) => Mathf.Abs(y-64) <= 4 || Mathf.Abs(y-184) <= 4;
        public static int DistanceToRoad(int x,int y)
        {
            int best = 10000;
            for(int i=0;i<Tracks.GetLength(0);i++)
            {
                int a=Tracks[i,0], b=Tracks[i,1], c=Tracks[i,2], d=Tracks[i,3];
                best=Mathf.Min(best, Mathf.Abs(x-Mathf.Clamp(x,Mathf.Min(a,c),Mathf.Max(a,c))) +
                    Mathf.Abs(y-Mathf.Clamp(y,Mathf.Min(b,d),Mathf.Max(b,d))));
            }
            return best;
        }
    }

    public sealed class Landscape
    {
        public readonly bool[,] solid = new bool[Planet.Width, Planet.Height];
        public readonly List<RectInt> rocks = new(), salt = new(), walls = new();
        public Landscape()
        {
            void Block(RectInt r)
            {
                for(int x=r.xMin;x<r.xMax;x++) for(int y=r.yMin;y<r.yMax;y++) solid[x,y]=true;
            }
            void Wall(int x,int y,int w,int h)
            {
                RectInt r = new(x,y,w,h); walls.Add(r); Block(r);
            }
            void Rock(int x,int y,int w,int h)
            {
                RectInt r = new(x,y,w,h); rocks.Add(r); Block(r);
            }
            Block(new(0,0,384,1));Block(new(0,255,384,1));Block(new(0,0,1,256));Block(new(383,0,1,256));
            for(int y=0;y<256;y++)if(!Planet.Crossing(y))Block(new(188,y,9,1));
            Block(new(73,128,5,4));Block(new(67,130,3,2));
            for (int i=0; i<8; i++)
            {
                var p=Planet.Points[i];
                if(i<5)
                {
                    Block(new(p.x-2,p.y-3,5,3));
                    Wall(p.x-7,p.y-5,1,9); Wall(p.x-7,p.y-5,6,1);
                    Wall(p.x+3,p.y-5,5,1); Wall(p.x+7,p.y-5,1,5);
                    Wall(p.x-7,p.y+5,5,1); Wall(p.x+3,p.y+5,5,1);
                }
                else Block(new(p.x-1,p.y-2,3,2));
            }
            Wall(44,55,1,3); Wall(132,205,1,6); Wall(138,207,1,5);
            Wall(250,49,5,1); Wall(339,98,3,1);
            Rock(296,198,2,3);Rock(302,203,3,2);Rock(299,204,2,2);
            Rock(61,126,5,3);Rock(81,134,4,3);Rock(63,137,3,2);Rock(79,124,3,2);
            var rng = new System.Random(2719);
            // Distribución determinista por módulos, con corredores reservados para las conducciones.
            for(int a=0;a<384;a+=32) for(int b=0;b<256;b+=32)
            {
                for(int i=0;i<8;i++)
                {
                    int x=a+rng.Next(1,27), y=b+rng.Next(1,27), w=rng.Next(2,6), h=rng.Next(2,5);
                    if (Mathf.Abs(x-192)<12 || Planet.DistanceToRoad(x+w/2,y+h/2)<7) continue;
                    bool local=false;
                    for(int j=0;j<=8;j++) if(Planet.Near(new Vector2(x,y),j,14)) local=true;
                    if(local) continue;
                    if(i==0 && x<184) salt.Add(new(x,y,w+3,h+2));
                    else Rock(x,y,w,h);
                }
            }
            salt.Add(new(68,117,5,6)); salt.Add(new(96,180,8,5)); salt.Add(new(140,76,5,7));
        }
        public bool Clear(Vector2 p)
        {
            int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y);
            return x>=0 && x<Planet.Width && y>=0 && y<Planet.Height && !solid[x,y];
        }
        public bool Visible(Vector2 a,Vector2 b)
        {
            int steps=Mathf.CeilToInt((b-a).magnitude*3);
            for(int n=1;n<steps;n++) if(!Clear(Vector2.Lerp(a,b,n/(float)steps)))return false;
            return true;
        }
    }
}
