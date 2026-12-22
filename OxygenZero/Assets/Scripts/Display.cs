using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OxygenZero
{
    // Lienzo uGUI reutilizable. Las coordenadas de la interfaz parten de la esquina superior izquierda.
    public sealed class Display
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out Color color); return color;
        }
        public static readonly Color Ink=Hex("0b2025"), Paper=Hex("fff0d4"), Aqua=Hex("8fe5d6"),
            Rust=Hex("ffa46c"), Soft=Hex("b0c9c4"), Face=Hex("17373b"), Line=Hex("486a69"), Deep=Hex("09191e");
        public static Color Alpha(Color c,float a) { c.a=a; return c; }
        public const TextAnchor Left=TextAnchor.MiddleLeft, Mid=TextAnchor.MiddleCenter, Right=TextAnchor.MiddleRight;
        public float W,H;
        public Vector2 Pointer;
        public bool Pressed, Released;
        #if DEVELOPMENT_BUILD
        public Vector2? TestTap;
        #endif
        public Vector2 Origin;
        public RectTransform Root {get;}
        readonly Sprite disc;
        readonly Font[] fonts;
        readonly Canvas canvas;
        readonly Texture2D fade;
        readonly List<Slot> slots=new();
        int used, lastUsed, buttons, previous, focus=-1;
        bool submit;
        float scale;
        Rect safe;
        sealed class Slot
        {
            public RectTransform box;
            public Text text;
            public Image image;
            public RawImage raw;
            public Graphic current;
            public T Graphic<T>(ref T g) where T:Graphic
            {
                if(!g)
                {
                    var child=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
                    var r=(RectTransform)child.transform;r.SetParent(box,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
                    r.offsetMin=r.offsetMax=Vector2.zero;
                    g=child.GetComponent<T>();g.raycastTarget=false;
                }
                if(current!=g){if(current)current.enabled=false;current=g;current.enabled=true;}
                return g;
            }
        }
        public Display(Transform parent,Sprite round)
        {
            disc=round;
            fonts=new[]{Resources.Load<Font>("Inter-Regular"),Resources.Load<Font>("Inter-SemiBold"),Resources.Load<Font>("RobotoMono-Bold")};
            var go=new GameObject("Instrumentos",typeof(RectTransform),typeof(Canvas));
            go.transform.SetParent(parent,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var content=new GameObject("Área segura",typeof(RectTransform));
            Root=(RectTransform)content.transform;Root.SetParent(go.transform,false);Root.anchorMin=Root.anchorMax=Root.pivot=Vector2.up;
            fade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<128;i++)fade.SetPixel(i,0,Alpha(Ink,1-Mathf.SmoothStep(0,1,(i-16)/106f)));fade.Apply();
        }
        public void Dispose() => Object.Destroy(fade);
        public void ResetFocus(){focus=-1;submit=Pressed=false;previous=0;}
        public void Begin(float zoom)
        {
            safe=Screen.safeArea;
            if(safe.width<1||safe.height<1)safe=new Rect(0,0,Screen.width,Screen.height);
            scale=Mathf.Min(safe.width/1280,safe.height/720)*zoom;
            W=safe.width/scale;H=safe.height/scale;
            canvas.scaleFactor=scale;canvas.pixelPerfect=true;
            Root.anchoredPosition=new Vector2(safe.xMin,safe.yMax-Screen.height)/scale;
            Root.sizeDelta=new Vector2(W,H);
            Origin=Vector2.zero;used=buttons=0;
            Pointer=ScreenPoint(Input.mousePosition);
            Pressed=Input.GetMouseButtonDown(0);Released=Input.GetMouseButtonUp(0);
            if(Input.touchCount>0)
            {
                Pressed=false;
                for(int i=0;i<Input.touchCount;i++)
                {
                    var t=Input.GetTouch(i);
                    if(t.phase==TouchPhase.Ended){Pointer=ScreenPoint(t.position);Released=true;}
                    if(t.phase==TouchPhase.Began){Pointer=ScreenPoint(t.position);Pressed=true;break;}
                }
            }
            #if DEVELOPMENT_BUILD
            if(TestTap.HasValue){Pointer=TestTap.Value;Pressed=true;TestTap=null;}
            #endif
            if(Pressed)focus=-1;
            if(Input.GetKeyDown(KeyCode.Tab)&&previous>0)
            {
                bool back=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                focus=focus<0?(back?previous-1:0):(focus+(back?-1:1)+previous)%previous;
            }
            submit=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            if(submit&&focus<0)focus=0;
        }
        public void End()
        {
            for(int i=used;i<lastUsed;i++)slots[i].box.gameObject.SetActive(false);
            lastUsed=used;previous=buttons;
        }
        public Vector2 ScreenPoint(Vector2 p)=>new Vector2((p.x-safe.xMin)/scale,(safe.yMax-p.y)/scale);
        public bool Held(Rect r)
        {
            if(Input.touchCount==0)return Input.GetMouseButton(0)&&r.Contains(Pointer-Origin);
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch t=Input.GetTouch(i);
                if(t.phase!=TouchPhase.Ended&&t.phase!=TouchPhase.Canceled&&r.Contains(ScreenPoint(t.position)-Origin)) return true;
            }
            return false;
        }
        Slot Next(float x,float y,float w,float h,float angle=0)
        {
            if(used==slots.Count)
            {
                var go=new GameObject("Elemento "+used,typeof(RectTransform));
                var rect=(RectTransform)go.transform;rect.SetParent(Root,false);rect.anchorMin=rect.anchorMax=Vector2.up;
                slots.Add(new Slot{box=rect});
            }
            var slot=slots[used++]; var t=slot.box;
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            var position=new Vector2(x+Origin.x+w*.5f,-(y+Origin.y+h*.5f));var size=new Vector2(w,h);
            if(t.anchoredPosition!=position)t.anchoredPosition=position;
            if(t.sizeDelta!=size)t.sizeDelta=size;
            var rotation=angle==0?Quaternion.identity:Quaternion.Euler(0,0,-angle);
            if(t.localRotation!=rotation)t.localRotation=rotation;
            return slot;
        }
        public void Box(float x,float y,float w,float h,Color c,float angle=0,Sprite sprite=null)
        {
            var s=Next(x,y,w,h,angle);var g=s.Graphic(ref s.image);
            if(g.sprite!=sprite)g.sprite=sprite;
            g.color=c;
        }
        public void Circle(float x,float y,float d,Color c)=>Box(x-d/2,y-d/2,d,d,c,0,disc);
        public void Stroke(float x,float y,float xx,float yy,Color c,float thick=2)
        {
            float dx=xx-x,dy=yy-y,len=Mathf.Sqrt(dx*dx+dy*dy);
            Box((x+xx-len)/2,(y+yy-thick)/2,len+.3f,thick,c,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
        }
        public void Frame(float x,float y,float w,float h,Color color,Color border,float b=1)
        {
            Box(x,y,w,h,border);Box(x+b,y+b,w-2*b,h-2*b,color);
        }
        public void Text(string value,float x,float y,float w,float h,int size,Color c,int font=0,TextAnchor align=Left,bool wrap=false)
        {
            var s=Next(x,y,w,h);var t=s.Graphic(ref s.text);
            if(t.font!=fonts[font])t.font=fonts[font];
            t.fontSize=size;t.color=c;t.alignment=align;t.supportRichText=false;
            t.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;t.text=value;
        }
        public void Picture(Texture tex,float x,float y,float w,float h,Color color)
        {
            var s=Next(x,y,w,h);var g=s.Graphic(ref s.raw);g.texture=tex;g.color=color;
        }
        public void Backdrop(Texture tex,float factor=1,float move=0)
        {
            float ratio=Mathf.Max(Screen.width/(float)tex.width,Screen.height/(float)tex.height)*factor/scale;
            float w=tex.width*ratio,h=tex.height*ratio;
            Picture(tex,(W-w)*.5f+move,(H-h)*.5f,w,h,Color.white);
        }
        public void Shade(float width)=>Picture(fade,-safe.xMin/scale,-(Screen.height-safe.yMax)/scale,width,Screen.height/scale,Color.white);
        public void Dim(float a)=>Box(-safe.xMin/scale,-(Screen.height-safe.yMax)/scale,Screen.width/scale,Screen.height/scale,Alpha(Deep,a));
        public bool Button(string label,float x,float y,float w,float h,bool primary=false,bool enabled=true,int size=17,bool selected=false)
        {
            bool over=enabled&&new Rect(x,y,w,h).Contains(Pointer-Origin);
            bool key=enabled&&buttons++==focus;
            bool hit=enabled&&(over&&Pressed||key&&submit);
            if(hit) { Pressed=submit=false; }
            Color edge=!enabled?Line:key?Color.white:over?Paper:primary?Rust:selected?Aqua:Line;
            Color fill=!enabled?Face:primary?(over||key?Paper:Rust):selected?Hex("2d5a58"):over||key?Hex("2a5154"):Face;
            Frame(x,y,w,h,fill,edge,over||key?2:1);
            if(label.Length>0)Text(label,x+2,y,w-4,h,size,!enabled?Hex("75908e"):primary?Ink:selected?Aqua:Paper,1,Mid);
            return hit;
        }
        public void Arrow(float x,float y,float r,Vector2 dir,Color c,float weight=3)
        {
            Vector2 d=dir.normalized*r, side=new Vector2(-d.y,d.x)*.68f;
            Vector2 p=new(x,y), tip=p+d,a=p-.62f*d+side,b=p-.62f*d-side;
            Stroke(a.x,a.y,tip.x,tip.y,c,weight);Stroke(b.x,b.y,tip.x,tip.y,c,weight);
            Stroke(x-d.x*.1f,y-d.y*.1f,tip.x,tip.y,c,weight);
        }
    }
}
