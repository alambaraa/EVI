using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using static OxygenZero.Editor.ArtImport;
using Object=UnityEngine.Object;

namespace OxygenZero.Editor
{
    public static class WorldBuilder
    {
        static Sprite[] atlas, suit, details, fauna, garage;
        static Sprite dot, ring, square, platform, trail, salt, pipe, fence, halo, beam;
        static Material basalt;
        static Transform group;
        static PieceDefinition[] parts;
        static GameObject Element(string name, Transform parent=null)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); return go;
        }
        static SpriteRenderer Put(string name,Sprite sprite,float x,float y,float w,float h,int z,Color? tint=null,Transform root=null,float angle=0)
        {
            var go=Element(name,root?root:group); var t=go.transform;
            t.localPosition=new Vector3(x,-y,0); t.localRotation=Quaternion.Euler(0,0,angle);
            var size=sprite.bounds.size;
            t.localScale=new Vector3(w/size.x,h/size.y,1);
            var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sortingOrder=z; sr.color=tint??Color.white;
            return sr;
        }
        static void Shade(float x,float y,float w,float h,Transform root=null) =>
            Put("Sombra",dot,x+.18f,y+.09f,w,h,4,new Color(.12f,.06f,.11f,.48f),root,-12);
        static void Group(string name) { group=Element(name).transform; }
        static GameObject Prefab(GameObject go,string name)
        {
            var pf=PrefabUtility.SaveAsPrefabAsset(go,"Assets/Prefabs/"+name+".prefab");
            Object.DestroyImmediate(go); return pf;
        }
        static GameObject Instance(GameObject pf,Vector2 pos,Transform root)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(pf,root); go.transform.position=Planet.W(pos); return go;
        }
        static T Store<T>(T value,string name) where T:ScriptableObject
        {
            value.name=name;
            string path="Assets/Art/"+name+".asset";
            T prev=AssetDatabase.LoadAssetAtPath<T>(path);
            if(prev) { EditorUtility.CopySerialized(value,prev); EditorUtility.SetDirty(prev); Object.DestroyImmediate(value); return prev; }
            AssetDatabase.CreateAsset(value,path); return value;
        }
        static void Graphics()
        {
            Directory.CreateDirectory("Assets/Prefabs"); AssetDatabase.Refresh();
            atlas=Atlas("Talleres",false); suit=Atlas("Traje",true);details=Atlas("Colonia",false);
            fauna=Atlas("Fauna",false);garage=Atlas("Garaje",false);
            Illustration("Accidente.jpg"); Illustration("Orbita.png");
            square=Surface("Placa",(x,y)=>Color.white,8,8);
            float Radius(float x,float y)=>2*Mathf.Sqrt((x-.5f)*(x-.5f)+(y-.5f)*(y-.5f));
            dot=Surface("Disco",(x,y)=>new Color(1,1,1,Mathf.Clamp01((1-Radius(x,y))*60)));
            ring=Surface("Refugio",(x,y)=>new Color(1,1,1,Radius(x,y)>.974f&&Radius(x,y)<.998f&&Mathf.Repeat(Mathf.Atan2(y-.5f,x-.5f)*10.186f,1)<.7f?.84f:0),512,512);
            halo=Surface("Luz",(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-Radius(x,y)),2)));
            beam=Surface("Faro",(x,y)=>new Color(1,1,1,Mathf.Abs(y-.5f)<x*.47f?.45f*(1-x):0));
            pipe=Surface("Conducto",Pipe,128,24); fence=Surface("Valla",Fence,128,32);
            platform=Surface("Plataforma",Panel,400,320);
            trail=Surface("Rodadas",(x,y)=>{
                float d=Mathf.Abs(y-.5f), n=Mathf.PerlinNoise(x*13,y*13);
                float a=Mathf.Clamp01((.32f-d+.26f*n)*8);
                if(d>.20f&&d<.24f&&Mathf.Repeat(x*25+y*2,1)>.15f)return new Color(.19f,.14f,.12f,.24f);
                return new Color(.99f,.79f,.54f,a*(.18f+.36f*n));
            },256,128);
            salt=Surface("Polvo",(x,y)=>{
                float n=Mathf.PerlinNoise(x*11,y*11);
                float alpha=Mathf.Clamp01((.91f-Radius(x,y)+.14f*n)*12);
                Color c=Mathf.Repeat((y+x*.34f)*21+n*.5f,1)>.79f?Hex("ffbc7c"):Hex("a93728");
                c.a=alpha*(.5f+.42f*n);return c;
            },256,192);
            basalt=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Basalto.mat");
            if(!basalt){ basalt=new Material(Shader.Find("OxygenZero/Basalto")); AssetDatabase.CreateAsset(basalt,"Assets/Art/Basalto.mat"); }
            string[] names={"Generador","Depósito","Navegación","Antena","Motor","Buggy"};
            string[] help={"Arrastra cada cable hasta su símbolo o toca los dos extremos.",
                "Gira las tuberías para llevar el líquido desde la entrada hasta la salida.",
                "Esquiva los asteroides durante 20 segundos. Tres impactos reinician el vuelo.",
                "Observa los destellos y repite la secuencia. Completa tres rondas.",
                "Pulsa en la franja verde cinco veces. La aguja acelera con cada acierto.",
                "Une las tres parejas de símbolos para arrancar el buggy."};
            string[] confirm={"Conectar","Presurizar","Iniciar vuelo","Escuchar","Sincronizar","Arrancar"};
            string[] success={"Circuito cerrado","Flujo confirmado","Rumbo calculado","Enlace confirmado","Empuje estable","Buggy reparado"};
            parts=new PieceDefinition[6];
            for(int i=0;i<6;i++)
            {
                var d=ScriptableObject.CreateInstance<PieceDefinition>();
                d.id=i; d.title=names[i]; d.location=i==5?"Garaje de campaña":Planet.Names[i]; d.instruction=help[i]; d.icon=i==5?fauna[4]:atlas[3+i];
                d.confirm=confirm[i]; d.success=success[i];
                var panel=new GameObject("Instrumento · "+names[i],typeof(RectTransform),typeof(RepairController));
                panel.GetComponent<RepairController>().id=i;
                d.panel=Prefab(panel,"Panel"+i);
                parts[i]=Store(d,"Pieza"+i);
            }
        }
        static Tilemap Layer(Grid grid,string name,int order)
        {
            var go=Element(name,grid.transform); var tm=go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder=order;return tm;
        }
        static void Terrain(Landscape level)
        {
            var terrain=Element("Superficie · módulos de 32").AddComponent<Grid>(); terrain.cellSize=new Vector3(16,16,1);
            terrain.transform.position=new Vector3(-.5f,.5f);
            var red=Layer(terrain,"Salina Roja",0);var black=Layer(terrain,"Fosa de Basalto",0);
            black.GetComponent<TilemapRenderer>().sharedMaterial=basalt;
            var floor=ScriptableObject.CreateInstance<Tile>(); floor.sprite=Single("Assets/Resources/Sal.png",16);
            floor.colliderType=Tile.ColliderType.None; floor.flags=TileFlags.None; floor=Store(floor,"Salina");
            for(int x=0;x<24;x++) for(int y=0;y<16;y++)
            {
                var pos=new Vector3Int(x,-1-y,0);var tm=x<12?red:black; tm.SetTile(pos,floor);
                tm.SetTransformMatrix(pos,Matrix4x4.Scale(new Vector3(x%2==0?1:-1,y%2==0?1:-1,1)));
            }
            var grid=Element("Geología · 1 m").AddComponent<Grid>(); grid.transform.position=new Vector3(-.5f,-.5f);
            var col=Layer(grid,"Colisión · límites, falla, rocas y vallas",-1);
            col.GetComponent<TilemapRenderer>().enabled=false;
            var obstacle=ScriptableObject.CreateInstance<Tile>(); obstacle.colliderType=Tile.ColliderType.Grid;
            obstacle.sprite=square; obstacle=Store(obstacle,"Solido");
            var tiles=new TileBase[384*256];
            for(int y=0;y<256;y++)for(int x=0;x<384;x++) if(level.solid[x,y])tiles[(255-y)*384+x]=obstacle;
            col.SetTilesBlock(new BoundsInt(0,-255,0,384,256,1),tiles);
            var rb=col.gameObject.AddComponent<Rigidbody2D>(); rb.bodyType=RigidbodyType2D.Static;
            var composite=col.gameObject.AddComponent<CompositeCollider2D>();composite.geometryType=CompositeCollider2D.GeometryType.Polygons;
            var tc=col.gameObject.AddComponent<TilemapCollider2D>();tc.compositeOperation=Collider2D.CompositeOperation.Merge;
            tc.ProcessTilemapChanges();composite.GenerateGeometry();
            Group("Afloramientos");
            foreach(var r in level.rocks)
            {
                float x=r.center.x-.5f,y=r.center.y-.5f;
                Shade(x,y+.25f*r.height,r.width*1.35f,r.height*.94f);
                bool columns=x>192&&(r.x%3!=0);
                bool spire=x<192&&r.width==2&&r.y%3==0;
                Sprite art=columns?details[2]:spire?details[8]:r.x%3==0?details[7]:atlas[8];
                float rise=columns||spire?1.65f:.45f;
                var rock=Put("Risco",art,x,y-rise,r.width*1.28f,r.height+.5f+2*rise,6);
                if(x>192&&!columns)rock.sharedMaterial=basalt;
                rock.flipX=(r.x+r.y)%2==1; rock.color=Color.white*(.8f+.05f*(r.y%5));var c=rock.color;c.a=1;rock.color=c;
            }
            Group("Sal blanda");
            foreach(var r in level.salt)
            {
                var s=Put("Estrías",salt,r.center.x-.5f,r.center.y-.5f,r.width,r.height,2);
                s.gameObject.layer=8;
                // Un polígono ajusta la zona a la elipse pintada, incluso con escala no uniforme.
                var poly=s.gameObject.AddComponent<PolygonCollider2D>();poly.isTrigger=true;
                poly.points=Enumerable.Range(0,20).Select(j=>new Vector2(.46f*Mathf.Cos(j*Mathf.PI/10),.46f*salt.bounds.size.y*Mathf.Sin(j*Mathf.PI/10))).ToArray();
            }
            Group("Falla y pasarelas");
            Put("Falla",square,192,127.5f,9,256,1,Hex("10212a"));
            for(int y=0;y<256;y+=3) if(!Planet.Crossing(y))
            {
                Put("Cornisa",atlas[8],188.6f,y,3.8f,4,3);
                Put("Cornisa",details[2],195.4f,y-.35f,3.8f,4.4f,3);
            }
            foreach(int y in new[]{64,184})
            {
                Put("Paso",platform,192,y,13,9,4);
                foreach(int dy in new[]{-4,4}) Put("Pretil",fence,192,y+dy,13,.46f,5);
            }
            Group("Vallas y bancadas");
            foreach(var r in level.walls)
            {
                bool vert=r.width==1;float x=r.center.x-.5f,y=r.center.y-.5f;
                Put("Valla",fence,x,y,Mathf.Max(r.width,r.height),.95f,7,null,null,vert?90:0);
            }
        }
        static void Dress()
        {
            Group("Vestigios de la colonia");
            void Detail(int pic,float x,float y,float width,bool flip=false)
            {
                var sprite=details[pic];float height=width*sprite.bounds.size.y/sprite.bounds.size.x;
                Shade(x,y-.07f,width*1.08f,Mathf.Min(.68f,height*.4f));
                var sr=Put("Vestigio "+pic,sprite,x,y-height*.5f,width,height,7);sr.flipX=flip;
                if(x>192&&pic==1)sr.sharedMaterial=basalt;
            }
            Detail(0,67,135,1.55f);Detail(6,70,135.4f,1.25f);Detail(3,79.7f,132.4f,2.4f);
            Detail(5,63,130,2.7f);Detail(1,79.3f,136.5f,3.6f);Detail(4,65.8f,132,2.15f);
            Detail(1,75.2f,125.2f,2.55f);Detail(5,67,140,2.1f);Detail(1,65,129,1.5f);
            for(int i=0;i<8;i++)
            {
                var p=Planet.Points[i];
                Detail(i%2==0?0:6,p.x-4.9f,p.y-2.15f,1.48f);
                Detail(i>4?5:3,p.x+5.25f,p.y+2.7f,2.62f);
                Detail(1,p.x-6.3f,p.y+4.8f,2.7f);
                if(i<5)Detail(i%2==0?6:0,p.x+4.52f,p.y-.5f,1.61f);
            }
            foreach(var sign in Planet.Signs)Detail(4,sign.at.x-2.8f,sign.at.y-.3f,2.05f);
            var rng=new System.Random(489);
            for(int i=0;i<Planet.Tracks.GetLength(0);i++)
            {
                Vector2 a=new(Planet.Tracks[i,0],Planet.Tracks[i,1]),b=new(Planet.Tracks[i,2],Planet.Tracks[i,3]);
                Vector2 dir=(b-a).normalized;
                for(int d=7;d<(b-a).magnitude;d+=rng.Next(5,14))
                {
                    float side=(rng.Next(2)==0?1:-1)*rng.Next(4,8);
                    var p=a+dir*d+new Vector2(-dir.y,dir.x)*side;
                    if(Planet.Points.Any(v=>(v-p).sqrMagnitude<64)||Mathf.Abs(p.x-192)<7)continue;
                    int r=rng.Next(12);
                    int sprite=r<6?1:r<9&&p.x<192?5:r==11?3:r==10?6:0;
                    Detail(sprite,p.x,p.y,(sprite==1||sprite==5?1.5f:.82f)+.23f*rng.Next(5),rng.Next(2)==0);
                }
            }
        }
        static void Tracks()
        {
            Group("Tendidos y conducciones");
            for(int i=0;i<Planet.Tracks.GetLength(0);i++)
            {
                Vector2 a=new(Planet.Tracks[i,0],Planet.Tracks[i,1]),b=new(Planet.Tracks[i,2],Planet.Tracks[i,3]);
                Vector2 dir=(b-a).normalized;bool vertical=dir.x==0;
                Vector2 offset=vertical?new Vector2(2.28f,0):new Vector2(0,-2.28f);
                float angle=vertical?90:0; bool pump=i>=11;
                for(float start=0,len=(b-a).magnitude;start<len;start+=5)
                {
                    float w=Mathf.Min(5,len-start);Vector2 p=a+dir*(start+w/2);
                    var path=Put("Huella",trail,p.x,p.y,w+.04f,4.7f,1,null,null,angle);
                    if(p.x>192)path.color=new Color(.65f,.92f,1,.65f);
                    p+=offset;
                    if(pump) Put("Tubo",pipe,p.x,p.y,w+.04f,.46f,3,null,null,angle);
                    else
                    {
                        Put("Cable",square,p.x,p.y,w+.04f,.17f,3,Hex("2c2424"),null,angle);
                        Put("Cobre",square,p.x,p.y,w+.04f,.054f,4,Hex("eea759"),null,angle);
                    }
                    if((int)start%15==0)
                    {
                        p-=dir*w*.5f;
                        if(Planet.Points.Any(v=>(v-p).sqrMagnitude<35))continue;
                        Put("Poste",square,p.x,p.y-.44f,.24f,1.3f,5,Hex("303135"));
                        Put("Banda",square,p.x,p.y-.6f,.28f,.22f,6,Hex("f3cf95"));
                        Put("Baliza",dot,p.x,p.y-1.10f,.38f,.31f,6,pump?Hex("ffb259"):Hex("77fff1"));
                        Put("Resplandor",halo,p.x,p.y-1.10f,1.25f,1.25f,7,pump?Hex("ff9f3c"):Hex("69ffec"));
                    }
                }
            }
        }
        static GameObject Station(int i)
        {
            bool bank=i<5;
            var root=Element(bank?parts[i].title:"Puesto de oxígeno");
            var tr=root.transform; var station=root.AddComponent<RepairStation>();station.index=i;
            if(bank)station.piece=parts[i];
            Put("Suelo técnico",platform,0,-1,bank?12:5,bank?8:4,2,null,tr);
            Shade(0,-.8f,bank?5.8f:3.2f,1.5f,tr);
            Put("Equipo",atlas[bank?3+i:2],0,bank?-3.15f:-2.3f,bank?5.1f:3,bank?5.5f:3.8f,8,null,tr);
            Put("Terminal",fence,0,-.41f,1.4f,.7f,9,null,tr);
            station.lamp=Put("Estado",square,0,-.5f,1,.2f,10,Hex(bank?"ff9547":"90ffec"),tr);
            if(!bank)Put("Radio seguro",ring,0,0,6,6,6,Hex("a2ffeb"),tr);
            return Prefab(root,bank?"Banco"+i:"Estacion");
        }
        static void Sites(Game g)
        {
            Group("Bancos y refugios");
            var air=Station(5);g.sites=new RepairStation[8];
            for(int i=0;i<8;i++)
            {
                var go=Instance(i<5?Station(i):air,Planet.Points[i],group);
                var s=go.GetComponent<RepairStation>();s.index=i;go.name=Planet.Names[i];
                PrefabUtility.RecordPrefabInstancePropertyModifications(s);g.sites[i]=s;
            }
            for(int i=10;i<13;i++)
            {
                var p=Planet.Points[i];
                Put("Diario",fence,p.x,p.y-.34f,.93f,1.14f,8);
                Put("Pantalla",square,p.x,p.y-.52f,.68f,.44f,9,Hex("9bdafa"));
            }
            Group("Base · zona presurizada");
            Put("Plataforma",platform,72,132,11.8f,7.3f,2);
            Put("Perímetro",ring,72,132,12,12,4,Hex("87ffe6"));
            Shade(75,131,7.4f,2.4f);Shade(68,131.3f,3.2f,1.5f);
            g.rocket=Put("Nave",atlas[0],75.3f,128.3f,6.35f,7.6f,8).transform;
            Put("Oxígeno",atlas[2],68,130.02f,2.85f,3.7f,8);
            Put("Bahía",fence,72,131.42f,1.7f,.94f,9);
            g.modules=new GameObject[5];
            for(int i=0;i<5;i++)
            {
                float x=71.38f+.31f*i;
                Put("Ranura "+i,square,x,131.31f,.24f,.32f,10,Hex("20292a"));
                var module=Element("Sistema · "+parts[i].title,group);g.modules[i]=module;
                Put("Indicador",square,x,131.31f,.21f,.27f,11,Hex("95ffe5"),module.transform);
                if(i==0)Put("Consola",halo,74.58f,128.44f,2.35f,2.4f,10,Hex("69fff3"),module.transform);
                if(i==1)Put("Combustible",pipe,76.8f,130.3f,1.92f,.49f,9,null,module.transform,69);
                if(i==2)Put("Trayectoria",ring,75.45f,126.76f,1.27f,.73f,10,Hex("baffff"),module.transform,33);
                if(i==3)Put("Mástil",atlas[6],77.6f,127.2f,1.9f,2.3f,9,null,module.transform);
                if(i==4)Put("Tobera",halo,74.8f,131.21f,2.4f,2.4f,10,Hex("ff964d"),module.transform);
                module.SetActive(false);
            }
            var rover=Element("Miga",group);
            g.miga=rover.AddComponent<Miga>();g.miga.ResetPath();
            rover.AddComponent<CircleCollider2D>().isTrigger=true;
            Shade(0,0,1.9f,.62f,rover.transform);
            g.miga.rover=Put("Rover",atlas[1],0,-.79f,1.59f,1.68f,12,null,rover.transform);
            g.miga.eye=Put("Foco",halo,-.31f,-.53f,.85f,.85f,14,null,rover.transform);
            g.miga.beam=Element("Orientación",rover.transform).transform;
            Put("Haz",beam,1,0,2,1.32f,13,Hex("6fffea"),g.miga.beam);
            var player=Element("Astronauta");player.transform.position=Planet.W(new Vector2(72,133));
            var body=player.AddComponent<Rigidbody2D>();body.freezeRotation=true;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            player.AddComponent<CircleCollider2D>().radius=.32f;
            g.motor=player.AddComponent<PlayerMotor>();g.motor.frames=suit;
            Shade(-.09f,0,1.2f,.47f,player.transform);
            g.motor.suit=Put("Traje",suit[1],0,-.66f,1.09f,1.68f,20,null,player.transform);
        }
        static Game Scene(bool world)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=Element("Cámara cenital");cam.tag="MainCamera";
            var c=cam.AddComponent<Camera>();c.orthographic=true;c.orthographicSize=9;c.clearFlags=CameraClearFlags.SolidColor;
            c.backgroundColor=Hex("102329");cam.transform.position=new Vector3(72,-133,-10);
            cam.AddComponent<AudioListener>();
            var g=Element("Oxygen Zero").AddComponent<Game>();g.cam=c;g.parts=parts;g.fauna=fauna;g.garage=garage;g.world=world;g.disc=dot;g.glow=halo;
            g.cover=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Accidente.jpg");
            g.orbit=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Orbita.png");
            if(world){Terrain(new Landscape());Tracks();Dress();Sites(g);}
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),world?"Assets/Scenes/Mundo.unity":"Assets/Scenes/Inicio.unity");
            return g;
        }
        [MenuItem("Oxygen Zero/Autoría/Regenerar escenas y prefabs")]
        public static void Bake()
        {
            if(!Application.isBatchMode && !EditorUtility.DisplayDialog("Regenerar","Se reemplazarán las escenas, piezas y prefabs de Oxygen Zero.","Regenerar","Cancelar"))return;
            PlayerSettings.bundleVersion="2.0";PlayerSettings.Android.bundleVersionCode=2;
            PlayerSettings.productName="Oxygen Zero";PlayerSettings.companyName="Anass Lambaraa";
            PlayerSettings.SplashScreen.show=false;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icono.png");
            if(icon) { var imp=(TextureImporter)AssetImporter.GetAtPath("Assets/Art/Icono.png");imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport(); }
            if(icon)PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.anasslambaraa.oxygenzero");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.anasslambaraa.oxygenzero");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false; PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true; PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=false;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            Graphics();Scene(true);Scene(false);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Inicio.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Mundo.unity",true)};
            AssetDatabase.SaveAssets(); Debug.Log("OZ SCENES OK");
        }
    }
}
