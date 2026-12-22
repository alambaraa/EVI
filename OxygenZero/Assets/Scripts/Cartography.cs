using UnityEngine;
namespace OxygenZero
{
    public static class Cartography
    {
        public static Texture2D Create(Landscape level)
        {
            Texture2D tex=new(384,256,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[384*256];
            Color west=Display.Hex("9b543e"),east=Display.Hex("285156"),gulf=Display.Hex("081b22");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++)
            {
                Color c=x<192?west:east;
                float n=Mathf.PerlinNoise(x*.013f,y*.013f);
                c*=.93f+n*.19f;
                if(Mathf.Repeat(n*15,1)<.1f)c*=.83f;
                if(level.solid[x,y])c*=.68f;
                if(Mathf.Abs(x-192)<=5&&!Planet.Crossing(y))c=gulf;
                if(x%32==0||y%32==0)c=Color.Lerp(c,Display.Paper,.12f);
                c.a=1;pixels[(255-y)*384+x]=c;
            }
            for(int i=0;i<Planet.Tracks.GetLength(0);i++)
            {
                int x=Planet.Tracks[i,0],y=Planet.Tracks[i,1],xx=Planet.Tracks[i,2],yy=Planet.Tracks[i,3];
                for(;;)
                {
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)pixels[(255-y+dy)*384+x+dx]=Display.Hex("eec997");
                    if(x==xx&&y==yy)break;
                    x+=System.Math.Sign(xx-x);y+=System.Math.Sign(yy-y);
                }
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
    }
}
