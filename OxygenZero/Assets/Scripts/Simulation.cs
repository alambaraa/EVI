using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static OxygenZero.Display;

namespace OxygenZero
{
    public sealed partial class Game
    {
        enum View { Title, Intro, Play, Pause, Settings, Chart, Inventory, Log, Repair, Console, Confirm, Rescue, Launch, Credits, Controls, Loading, Shop, Garage, Perk }
        enum Question { New, Back, Exit, Lift }
        View mode, previous;
        Question question;
        Display ui;
        Soundscape sound;
        SaveService saves;
        Progress data;
        readonly OxygenTank tank=new();
        RepairController repair;
        int master, warnings, zoom, entry;
        bool subtitles, touch, saveError, testQueued;
        Vector2 touchMove;
        float age, toastTime, foot, signal;
        string toast="";
        string[] States={"Averiada","En banco","En tránsito","Instalada"};
        static bool fresh;
        Texture2D chart;
        bool Live => mode==View.Play || mode==View.Log || mode==View.Repair;
        Vector2 Pos => motor.Position;
        int Focus => Planet.Focus(Pos);
        Color AirColor => tank.Air<=30?Hex("ff846a"):tank.Air<=90?Rust:Aqua;

        void Start()
        {
            QualitySettings.vSyncCount=0; Application.targetFrameRate=Application.isMobilePlatform?30:60;
            touch=Application.isMobilePlatform;
            master=Mathf.Clamp(PlayerPrefs.GetInt("master",8),0,10);
            warnings=Mathf.Clamp(PlayerPrefs.GetInt("warnings",8),0,10);
            zoom=Mathf.Clamp(PlayerPrefs.GetInt("zoom",0),0,2);
            subtitles=PlayerPrefs.GetInt("subtitles",1)==1;
            ui=new Display(transform,disc);sound=new Soundscape(gameObject,world);sound.Volumes(master,warnings);
            string folder=Application.persistentDataPath;
            ConfigureCheck(ref folder);
            saves=new SaveService(folder);data=saves.Resume();
            if(world)
            {
                data ??= Progress.NewGame();
                land=new Landscape(); chart=Cartography.Create(land); InitWilds();
                RefreshShip(); SnapCamera();
                mode=View.Play;
                if(fresh) { Toast("Sigue el cable hacia el este para conseguir la batería del buggy.",8); fresh=false; }
                else if(saves.FromBackup)Toast("Se ha recuperado la copia anterior.",5);
                else Toast("Base segura. El traje está cargado.",4);
            }
            else mode=View.Title;
            StartCheck();
        }
        partial void ConfigureCheck(ref string folder);
        partial void StartCheck();
        void OnDestroy() { sound?.Dispose();ui?.Dispose();if(chart)Destroy(chart); }
        void StoreSettings()
        {
            PlayerPrefs.SetInt("master",master);PlayerPrefs.SetInt("warnings",warnings);
            PlayerPrefs.SetInt("subtitles",subtitles?1:0); PlayerPrefs.SetInt("zoom",zoom);PlayerPrefs.Save();
            sound.Volumes(master,warnings);
        }
        void OnApplicationPause(bool paused)
        {
            if(!paused||!world||data==null||mode==View.Loading)return;
            if(Live)Show(View.Pause);
            Save();
        }
        void OnApplicationQuit() { if(world && data!=null && mode!=View.Loading)Save(); }
        void Save(bool reset=false) { saveError=!saves.Write(data,reset); }
        void Toast(string s,float duration=3){ toast=s;toastTime=duration; }
        void Show(View next)
        {
            if(mode==View.Repair && repair) { repair.Close();repair=null; testQueued=false; }
            if(next==View.Settings||next==View.Controls||next==View.Confirm)previous=mode;
            mode=next;age=0;ui.ResetFocus();touchMove=Vector2.zero;
            if(motor){motor.Direction=Vector2.zero;motor.Drive(0);}
        }
        void Change(string scene)
        {
            Show(View.Loading);
            SceneManager.LoadSceneAsync(scene);
        }
        void Ask(Question q) { question=q; Show(View.Confirm); }
        void StartNew()
        {
            data=Progress.NewGame(); Save(true);
            if(saveError){Show(View.Title);return;}
            fresh=true; Show(View.Intro); sound.Play("air");
        }
        void Confirm()
        {
            switch(question)
            {
                case Question.New: StartNew(); break;
                case Question.Back: Save(); if(!saveError)Change("Inicio");else Show(View.Pause);break;
                case Question.Exit:
                    Application.Quit();
                    #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
                    #endif
                    break;
                case Question.Lift:
                    if(data.Installed!=5)return;
                    data.ending=true;Save(); Show(View.Launch);sound.Play("launch"); break;
            }
        }
        void Back()
        {
            switch(mode)
            {
                case View.Title: Ask(Question.Exit);break;
                case View.Play: Show(View.Pause); break;
                case View.Controls:case View.Confirm:case View.Settings: Show(previous);break;
                case View.Intro: Change("Mundo");break;
                case View.Credits: Change("Inicio");break;
                case View.Perk:case View.Launch:case View.Rescue:case View.Loading:break;
                default: Show(View.Play);break;
            }
        }
        void RefreshShip()
        {
            for(int i=0;i<5;i++)
            {
                modules[i].SetActive(data.parts[i]==Condition.Installed);
                sites[i].lamp.color=data.parts[i]==Condition.Broken?Rust:data.parts[i]==Condition.Installed?Line:Aqua;
            }
        }
        void Arrive(int id)
        {
            if(mode!=View.Repair || tank.Air<=0)return;
            if(id==5){if(!data.RepairCar())return;UpdateCar();}
            else if(!data.Repair(id))return;
            Save();RefreshShip();sound.Play("ok");
        }
        string ActionText(int id)
        {
            if(tank.Charging)return "Desconectar";
            if(id<0)return AtCar?(data.buggy?"Subir al buggy":"Reparar buggy"):"";
            if(id==4&&!data.queen)return "Derrota a la reina";
            if(id<5)
            {
                switch(data.parts[id])
                {
                    case Condition.Broken:return "Reparar "+parts[id].title.ToLowerInvariant();
                    case Condition.Ready:return data.Cargo<0?"Cargar "+parts[id].title.ToLowerInvariant():"Bastidor ocupado";
                    case Condition.Installed:return "Pieza instalada";
                    default:return "Pieza en tránsito";
                }
            }
            if(id==8)return data.Cargo>=0?"Instalar "+parts[data.Cargo].title.ToLowerInvariant():"Consola del cohete";
            if(id>=10)return "Leer registro";
            return tank.Air>=tank.Capacity?"Reserva llena":"Recargar oxígeno";
        }
        void OpenRepair(int id)
        {
            Show(View.Repair);
            repair=Instantiate(parts[id].panel,ui.Root).GetComponent<RepairController>();
            repair.Open(parts[id],Arrive);
            repair.Panel.Tone+=n=>sound.Play(n<0?"bad":"tone"+n);
            sound.Play("tap");
        }
        void CollectRepair()
        {
            int id=repair.id;Show(View.Play);
            if(id==5){if(!AtCar&&Home)car=Pos;Ride();}else Interact();
        }
        void Interact()
        {
            if(mode!=View.Play)return;
            if(tank.Charging){tank.Disconnect();Toast("Carga cancelada");return;}
            int id=Focus;
            if(id<0&&AtCar){Ride();return;}
            if(id==4&&!data.queen){Toast("La reina protege el motor. Búscala al norte del taller.");return;}
            if(id<0){Toast("Acércate a una máquina o a su terminal.");return;}
            if(id<5)
            {
                if(data.parts[id]==Condition.Broken)
                {
                    OpenRepair(id);
                }
                else if(data.Load(id)){Save();sound.Play("ok");Toast("Módulo acoplado. Vuelve a la bahía de la base.",5);}
                else Toast(ActionText(id));
            }
            else if(id==8)
            {
                int cargo=data.Cargo;
                if(data.Install())
                {
                    RefreshShip();miga.Deliver(data.Installed==1);sound.Play("ok");Save();
                    Toast(parts[cargo].title+" en línea. "+data.Installed+" de 5 sistemas.",4);
                    if(data.Installed==5)Show(View.Console);
                }
                else Show(View.Console);
            }
            else if(id>=10)
            {
                entry=id-10;data.records|=1<<entry; Save();Show(View.Log);
            }
            else if(tank.Air<tank.Capacity){tank.Connect(id);sound.Play("air");}
            else Toast("Reserva de aire completa.");
        }
        void Update()
        {
            age+=Time.deltaTime;
            if(Input.GetKeyDown(KeyCode.Escape)){ Back();return; }
            if(mode==View.Play)
            {
                if(Input.GetKeyDown(KeyCode.M))Show(View.Chart);
                else if(Input.GetKeyDown(KeyCode.I))Show(View.Inventory);
                else if(Input.GetKeyDown(KeyCode.E))Interact();
                else if(Input.GetKeyDown(KeyCode.F))Ride();
                else if(Input.GetKeyDown(KeyCode.T)&&Home)Show(View.Shop);
                else
                {
                    motor.Direction=touchMove!=Vector2.zero?touchMove:motor.ReadDirection();
                    if(Input.GetKeyDown(KeyCode.Space))Boost();
                }
            }
            else if((mode==View.Chart&&Input.GetKeyDown(KeyCode.M))||(mode==View.Inventory&&Input.GetKeyDown(KeyCode.I)))Show(View.Play);
            else if(mode==View.Perk)
            {
                for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){Choose(i);break;}
            }
            else if(mode==View.Repair)
            {
                var panel=repair.Panel;
                if(panel.Success && Input.GetKeyDown(KeyCode.E)){CollectRepair();return;}
                if(!panel.Success)
                {
                    if(panel is NavPanel nav)nav.Axis=motor.ReadDirection().x;
                    if(Input.GetKeyDown(KeyCode.Space))testQueued=true;
                    if(panel is MemoryPanel memory)
                        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))memory.Press(i);
                }
            }
            else if(mode==View.Rescue && age>2.6f)
            {
                Show(View.Play);Toast("Rescate completado. Los módulos reparados siguen en sus bancos.",6);
            }
            else if(mode==View.Launch)
            {
                miga.Step(Time.deltaTime,Pos,false,true,true);
                if(age>1.3f)miga.gameObject.SetActive(false);
                if(age>1.6f)
                {
                    foreach(var module in modules)module.SetActive(false);
                    rocket.position+=new Vector3(.3f,1,0)*(age-1.6f)*Time.deltaTime*6;
                }
                if(age>11)Show(View.Credits);
            }
        }
        void FixedUpdate()
        {
            if(!world || !Live)return;
            float dt=Time.fixedDeltaTime;
            Vector2 p=Pos;bool safe=Planet.Safe(p);
            var evt=tank.Step(Riding&&data.Has(7)?dt*.5:dt,safe,tank.Charging&&Planet.Near(p,tank.Hose,1.5f));
            switch(evt)
            {
                case AirEvent.Rescue:
                    Rescue("Oxígeno agotado");return;
                case AirEvent.Warning: sound.Play("low",true); Toast("¡Reserva baja! Quedan 90 segundos.",5);break;
                case AirEvent.Critical: sound.Play("critical",true);Toast("¡30 segundos de aire! Busca un refugio.",6); break;
                case AirEvent.Refilled: sound.Play("ok"); Toast("Carga completa");break;
                case AirEvent.Cancelled: Toast("Carga cancelada. Vuelve a la boquilla.");break;
            }
            if(mode==View.Repair)
            {
                var panel=repair.Panel;
                if(testQueued){testQueued=false;panel.Test();if(panel.Fault>=0)sound.Play("bad");}
                panel.Step(dt);
            }
            if(mode==View.Play)
            {
                ExpeditionStep(dt);if(mode!=View.Play)return;
                if(!Riding&&motor.Direction!=Vector2.zero && (foot-=dt)<=0){foot=motor.Soft?.54f:.32f;sound.Play("step");}
                for(int i=0;i<8;i++)if(Planet.Near(p,i,8)&&data.Discover(i))
                { Save();Toast(Planet.Names[i]+" en el mapa");sound.Play("tap"); }
                toastTime-=dt;
            }
            signal+=dt;
            miga.Step(dt,p,tank.Air<=90,data.Installed==5,false);
        }
        Vector3 CameraTarget()
        {
            float half=cam.orthographicSize*cam.aspect;
            return new Vector3(Mathf.Clamp(Pos.x,half-.5f,383.5f-half),-Mathf.Clamp(Pos.y-.65f,8.5f,246.5f),-10);
        }
        void SnapCamera()=>cam.transform.position=CameraTarget();
        void LateUpdate()
        {
            if(world && mode==View.Play)cam.transform.position=Vector3.Lerp(cam.transform.position,CameraTarget(),1-Mathf.Exp(-11*Time.deltaTime));
            ui.Begin(1+zoom*.25f);
            Draw();
            if(saveError)ui.Text("No se pudo guardar la partida.",0,ui.H-38,ui.W,36,16,Rust,1,Mid);
            ui.End();
        }
    }
}
