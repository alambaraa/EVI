using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace OxygenZero.Editor
{
    public static class Checks
    {
        static int count;
        static void Expect(bool condition,string test)
        {
            if(!condition)throw new InvalidOperationException("OZ FAIL "+test);
            count++;
        }
        [MenuItem("Oxygen Zero/Pruebas/Reglas y rutas")]
        public static void Run()
        {
            count=0;
            var oxygen=new OxygenTank();
            Expect(oxygen.Step(210,false,false)==AirEvent.Warning && oxygen.Clock=="01:30","01:30");
            Expect(oxygen.Step(60,false,false)==AirEvent.Critical && oxygen.Clock=="00:30","00:30");
            oxygen.Connect(5);oxygen.Step(3.95,true,true);
            Expect(oxygen.Step(.05,true,false)==AirEvent.Cancelled && oxygen.Air==30,"cancelar carga");
            int rescues=0;
            for(int j=0;j<3100;j++)if(oxygen.Step(.02,false,false)==AirEvent.Rescue)rescues++;
            Expect(rescues==1,"rescate único");
            oxygen.Fill();oxygen.Step(80,false,false);oxygen.Connect(5);
            for(int j=0;j<200;j++)oxygen.Step(.02,true,true);
            Expect(oxygen.Air==300&&!oxygen.Charging,"recarga de 4 s");
            oxygen.SetCapacity(true);Expect(oxygen.Air==360,"tanque mejorado");
            var p=Progress.NewGame();
            Expect(!p.Repair(4)&&!p.RepairCar()&&!p.Purchase(0),"bloqueos");
            p.pack=new[]{5,2,3};p.stock=new[]{8,1,1};
            Expect(p.Deposit(true)==5&&p.stock[0]==10&&p.stock[1]==2&&p.stock[2]==3,"mitad de la mochila");
            p.queen=p.cell=true;Expect(p.RepairCar()&&!p.RepairCar()&&p.stock[0]==6,"buggy");
            Expect(p.Purchase(3)&&!p.Purchase(3)&&p.Has(3),"motor permanente");
            for(int i=0;i<6;i++)
            {
                var part=AssetDatabase.LoadAssetAtPath<PieceDefinition>("Assets/Art/Pieza"+i+".asset");
                Expect(part!=null&&part.id==i&&part.icon&&part.panel,"definición "+i);
                int hits=0;
                var panel=Repair.Create(i);panel.Begin(part);
                panel.Solved+=id=>{hits++;if(id<5)p.Repair(id);};
                panel.Test();Expect(hits==0,"sin éxito automático "+i);
                if(panel is CablePanel c)
                {
                    c.Select(c.ends[0]);c.Connect(1);Expect(c.Fault==1,"cable erróneo");
                    for(int j=0;j<c.ends.Length;j++){c.Select(c.ends[j]);c.Connect(j);}
                }
                if(panel is TankPanel t)
                {
                    Expect(!t.Flow,"entrada cerrada");
                    for(int j=0;j<16;j++)for(int k=0;k<4&&t.pipes[j]!=TankPanel.Route[j];k++)t.Turn(j);
                    Expect(t.Flow,"caudal");
                }
                if(panel is NavPanel n)
                {
                    for(int j=0;j<3;j++){n.field.Add(new NavPanel.Stone{x=.5f,y=.84f,r=15});n.safe=0;n.Step(.02f);}
                    Expect(!n.Running&&n.impacts==3,"tres impactos");n.Test();
                    for(int j=0;j<1002;j++){n.field.Clear();n.Step(.02f);}
                }
                if(panel is MemoryPanel m)
                {
                    for(int r=0;r<3;r++)
                    {
                        for(int j=0;j<500&&m.showing;j++)m.Step(.02f);
                        for(int j=0;j<3+r;j++)m.Press(m.sequence[j]);
                    }
                }
                if(panel is EnginePanel e)
                    for(int j=0;j<1000&&!e.Success;j++){e.Step(.02f);if(Mathf.Abs(e.needle-e.target)<.07f)e.Test();}
                panel.Test();panel.Step(3);panel.Test();
                Expect(hits==1&&panel.Success,"único éxito "+i);panel.Cancel();
            }
            Expect(p.Load(0)&&!p.Load(1)&&p.Install()&&!p.Install()&&p.Load(1),"bastidor único");
            string folder=Path.Combine(Application.temporaryCachePath,"prueba-"+Guid.NewGuid().ToString("N"));
            var save=new SaveService(folder);
            p.records=7;p.Discover(7);
            Expect(save.Write(p,true)&&save.Write(p),"escritura");
            var q=save.Resume();
            Expect(q.parts[0]==Condition.Installed&&q.parts[1]==Condition.Ready&&q.Cargo==-1,"reanudación");
            File.WriteAllText(Path.Combine(folder,"oxygen-v2.json"),"{}");
            q=save.Resume();
            Expect(save.FromBackup&&q!=null&&q.Installed==1&&q.records==7&&q.Known(7),"copia previa");
            q.parts[2]=q.parts[3]=Condition.Carried;
            Expect(!q.Valid()&&!save.Write(q),"carga duplicada");
            q=save.Resume();
            for(int i=1;i<5;i++){q.Load(i);q.Install();}
            q.ending=true;Expect(q.Installed==5&&save.Write(q)&&save.Resume().ending,"final persistente");
            File.Delete(Path.Combine(folder,"oxygen-v2.json"));File.Delete(Path.Combine(folder,"oxygen-v2.json.bak"));Directory.Delete(folder);
            var terrain=new Landscape();
            var visited=new bool[384,256];var pending=new Queue<Vector2Int>();
            pending.Enqueue(Planet.Points[8]); visited[72,132]=true;
            Vector2Int[] dirs={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            while(pending.Count>0)
            {
                var pos=pending.Dequeue();
                foreach(var dir in dirs)
                {
                    var v=pos+dir;
                    if(!terrain.solid[v.x,v.y]&&!visited[v.x,v.y]){visited[v.x,v.y]=true;pending.Enqueue(v);}
                }
            }
            foreach(var pos in Planet.Points)Expect(visited[pos.x,pos.y],"ruta a "+pos);
            Expect(visited[192,64]&&visited[192,184]&&!visited[192,127],"cruces de la falla");
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/Mundo.unity");
            try
            {
                Game g=null;CompositeCollider2D solid=null;
                foreach(var go in scene.GetRootGameObjects())
                {
                    if(go.TryGetComponent<Game>(out var game))g=game;
                    var c=go.GetComponentInChildren<CompositeCollider2D>();if(c)solid=c;
                }
                Expect(g && g.parts.Length==6 && g.fauna.Length==9 && g.garage.Length==9 && g.sites.Length==8 && g.motor.frames.Length==12,"referencias del mundo");
                Expect(solid && solid.pathCount>0,"colisión compuesta");
                for(int i=0;i<8;i++) Expect(g.sites[i].index==i && Planet.P(g.sites[i].transform.position)==Planet.Points[i],"banco "+i);
                Expect(Planet.Focus(new Vector2(72,133))==8&&Planet.Safe(new Vector2(72,133)),"aparición");
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            Debug.Log("OZ CHECKS OK · "+count+" verificaciones");
        }
    }
}
