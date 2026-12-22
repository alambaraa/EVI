#if DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace OxygenZero
{
    // Sólo está presente en las compilaciones de desarrollo. Nunca utiliza una partida personal.
    public sealed partial class Game
    {
        static int stage;
        string captureDir;
        partial void ConfigureCheck(ref string folder)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-ozCheck");
            if(i<0||i+1>=args.Length)return;
            captureDir=Path.GetFullPath(args[i+1]);
            Directory.CreateDirectory(captureDir);folder=Path.Combine(captureDir,"test-save");
            Application.runInBackground=true;
        }
        partial void StartCheck()
        {
            if(captureDir!=null)StartCoroutine(CheckPlay());
        }
        void Verify(bool ok,string title)
        {
            if(!ok){Debug.LogError("OZ FAILURE "+title); Application.Quit(2);throw new Exception(title);}
            Debug.Log("OZ PASS "+title);
        }
        IEnumerator Capture(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var img=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(captureDir,name+".png"),img.EncodeToPNG());Destroy(img);
        }
        void Teleport(Vector2 p)
        {
            touchMove=Vector2.zero;motor.Warp(p);SnapCamera();
        }
        IEnumerator Tap(float x,float y,float width=832,float height=458)
        {
            ui.TestTap=new Vector2((W-width)*.5f+x,(H-height)*.5f+y);
            yield return new WaitForEndOfFrame();yield return null;
        }
        IEnumerator CheckPlay()
        {
            yield return null;yield return null;zoom=0;
            if(!world)
            {
                if(stage==0)
                {
                    yield return new WaitForSeconds(.45f);
                    yield return Capture("00-inicio");StartNew();yield return Capture("01-prologo");stage=1;Change("Mundo");
                }
                else
                {
                    Verify(data.ending&&data.Installed==5,"créditos y continuación");
                    stage=3;Change("Mundo");
                }
                yield break;
            }
            if(stage==3)
            {
                Verify(tank.Air==360&&data.Installed==5&&data.ending&&data.buggy&&data.queen&&data.Has(8),"reanudación completa");
                Debug.Log("OZ PLAY OK");Application.Quit(0);yield break;
            }
            Debug.Log("OZ RESOLUTION "+Screen.width+"x"+Screen.height);
            yield return Capture("02-base");
            Verify(Focus==8&&Home&&tank.Air==300&&hp==100,"inicio en el refugio");
            Show(View.Chart);yield return Capture("03-carta");Back();
            Teleport(Parking);Ride();Verify(mode==View.Garage,"garaje inicial");yield return Capture("04-garaje");Back();
            Teleport(new(77,132));Time.timeScale=3;touchMove=Vector2.right;
            float deadline=Time.time+13;
            while(Pos.x<105.7f&&Time.time<deadline)
            {
                if(mode==View.Perk){Choose(0);touchMove=Vector2.right;}
                if(Pos.x>82&&Pos.x<83&&touchMove.x>0){yield return Capture("05-combate");}
                yield return null;
            }
            touchMove=Vector2.zero;
            Verify(data.cell&&data.pack[0]>=4&&data.pack[2]>=2&&xp+level>0,"ruta real, botín, disparo automático y celda");
            Teleport(Parking);yield return new WaitForSeconds(.13f);Time.timeScale=1;
            Verify(CanFix&&level==0&&xp==0,"almacén y fin de ventajas");
            Ride();Verify(mode==View.Repair&&repair.id==5,"cables del buggy");
            var wires=(CablePanel)repair.Panel;
            for(int i=0;i<3;i++)
            {
                yield return Tap(116,241+(wires.ends[i]-1)*69);
                yield return Tap(704,241+(i-1)*69);
            }
            yield return Tap(670,405);yield return new WaitForSeconds(.1f);
            Verify(data.buggy&&wires.Success,"reparación táctil del buggy");
            CollectRepair();Verify(Riding,"subir al buggy");
            Teleport(new(72,113));yield return new WaitForSeconds(.12f);yield return Capture("06-buggy");
            Ride();Boost();Verify(!Riding&&boost>0&&immunity>0,"bajar y esquivar");
            Teleport(new(72,132));yield return new WaitForSeconds(.1f);
            data.stock=new[]{50,50,50};Show(View.Shop);yield return Capture("07-taller");
            for(int i=0;i<9;i++)yield return Tap(124+i%3*264,131+i/3*94);
            Verify(data.upgrades==511&&MaxHp==140&&tank.Air==360,"nueve mejoras permanentes");
            yield return Tap(665,411);Teleport(Parking);Ride();
            Teleport(new(121,132));Boost();yield return new WaitForSeconds(.09f);
            Verify(Riding&&boost>0&&gun.enabled&&energy>110,"turbo, batería y torreta");yield return Capture("08-torreta");
            for(int bridge=0;bridge<2;bridge++)
            {
                int sign=bridge==0?1:-1;
                Teleport(new(192-9*sign,bridge==0?64:184));
                touchMove=Vector2.right*sign;Time.timeScale=2;
                float limit=Time.time+3;
                while((Pos.x-192)*sign<7&&Time.time<limit)
                {
                    if(mode==View.Perk){Choose(0);touchMove=Vector2.right*sign;}
                    yield return null;
                }
                Verify((Pos.x-192)*sign>=7&&Riding,"cruce en buggy "+bridge);
            }
            Time.timeScale=1;touchMove=Vector2.zero;Ride();hp=2;immunity=0;data.pack=new[]{4,4,4};int bank=data.stock[0];Hit(20);yield return new WaitForSeconds(.09f);
            Verify(mode==View.Rescue&&hp==140&&data.stock[0]==bank+2&&lost==6,"rescate por daño y penalización");
            Time.timeScale=4;yield return new WaitForSeconds(2.8f);Teleport(new(138,106));tank.Step(71,false,false);
            Interact();yield return new WaitForSeconds(4.2f);Verify(tank.Air==360&&!tank.Charging,"estación de oxígeno");
            Teleport(new(300,202));Interact();Verify(mode==View.Play&&!data.queen,"bloqueo del motor");
            Teleport(new(300,188));Time.timeScale=1;yield return new WaitForSeconds(.25f);yield return Capture("09-reina");
            xp=Need;Deal();yield return Capture("10-ventajas");Choose(1);
            Verify(level==1&&buffs[offers[1]]==1,"ventaja temporal");Time.timeScale=4;
            buffs[0]=2;buffs[3]=1;
            deadline=Time.time+15;
            while(!data.queen&&mode==View.Play&&Time.time<deadline)yield return null;
            Verify(data.queen,"reina derrotada con fuego automático");
            while(mode==View.Perk)Choose(0);
            Teleport(new(72,133));yield return new WaitForSeconds(.2f);Time.timeScale=1;
            Teleport(new(36,57));Interact();Verify(mode==View.Log&&data.records==1,"registro");Back();
            for(int id=0;id<5;id++)
            {
                Teleport(Planet.Points[id]);yield return new WaitForSeconds(.12f);Interact();
                Verify(mode==View.Repair&&repair.id==id,"abrir banco "+id);
                var r=repair.Panel;double air=tank.Air;float life=hp;
                if(r is CablePanel c)
                {
                    for(int i=0;i<c.ends.Length;i++)
                    {
                        c.Select(c.ends[i]);c.Connect(i);
                        if(i==3)yield return Capture("11-generador");
                    }
                    r.Test();
                }
                if(r is TankPanel t)
                {
                    for(int i=0;i<16;i++)for(int k=0;k<4&&t.pipes[i]!=TankPanel.Route[i];k++)t.Turn(i);
                    yield return Capture("12-deposito");r.Test();
                }
                if(r is NavPanel n)
                {
                    n.Test();Time.timeScale=1.5f;deadline=Time.time+22;bool captured=false;
                    while(!n.Success&&n.Running&&Time.time<deadline)
                    {
                        if(n.elapsed>4&&!captured){captured=true;yield return Capture("13-navegacion");}
                        yield return new WaitForEndOfFrame();
                        // Evita la roca de impacto más inminente mediante la entrada horizontal normal.
                        float closest=2;n.Axis=0;
                        foreach(var stone in n.field)
                        {
                            float remaining=(.84f-stone.y)/stone.speed;
                            if(remaining<-.08f||remaining>.55f||remaining>=closest||Mathf.Abs(stone.x-n.ship)>.092f)continue;
                            closest=remaining;
                            n.Axis=n.ship<.14f?1:n.ship>.86f?-1:n.ship<stone.x?-1:1;
                        }
                    }
                    Time.timeScale=1;
                }
                if(r is MemoryPanel m)
                {
                    m.Test();yield return new WaitForSeconds(.5f);yield return Capture("14-antena");Time.timeScale=4;
                    for(int j=0;j<3;j++)
                    {
                        while(m.showing)yield return null;
                        for(int k=0;k<3+j;k++)m.Press(m.sequence[k]);
                    }
                    Time.timeScale=1;
                }
                if(r is EnginePanel e)
                {
                    yield return new WaitForSeconds(.4f);yield return Capture("15-motor");
                    deadline=Time.time+12;
                    while(!e.Success&&Time.time<deadline){if(Mathf.Abs(e.needle-e.target)<.08f)e.Test();yield return null;}
                }
                Verify(r.Success&&data.parts[id]==Condition.Ready,"banco resuelto "+id);
                yield return new WaitForSeconds(.14f);
                Verify(hp==life&&tank.Air<air,"oxígeno activo y salud protegida "+id);
                CollectRepair();Verify(data.Cargo==id,"cargar "+id);
                if(id==0)
                {
                    tank.Step(tank.Air-.01,false,false);yield return new WaitForSeconds(.1f);
                    Verify(mode==View.Rescue&&data.Cargo<0&&data.parts[id]==Condition.Ready,"rescate por oxígeno y retorno de la pieza");
                    Time.timeScale=4;yield return new WaitForSeconds(2.9f);Time.timeScale=1;
                    Teleport(Planet.Points[id]);Interact();
                }
                Teleport(new(72,133));yield return new WaitForSeconds(.12f);Interact();
                Verify(data.Installed==id+1&&data.Cargo==-1,"instalar "+id);
            }
            Verify(mode==View.Console,"consola final");yield return Capture("16-cohete");Back();
            touch=true;zoom=2;yield return Capture("17-tactil");touch=false;zoom=1;
            Show(View.Chart);yield return Capture("20-carta-completa");Back();zoom=0;
            Show(View.Inventory);yield return Capture("18-inventario");Back();
            Ask(Question.Lift);Confirm();Time.timeScale=4;yield return new WaitForSeconds(6.7f);yield return Capture("19-orbita");
            yield return new WaitForSeconds(5);Verify(mode==View.Credits,"despegue");
            stage=2;Change("Inicio");
        }
    }
}
#endif
