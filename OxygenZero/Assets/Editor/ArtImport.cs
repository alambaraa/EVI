using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace OxygenZero.Editor
{
    internal static class ArtImport
    {
        public static Sprite[] Atlas(string name, bool suit)
        {
            string path="Assets/Resources/"+name+".png";
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=TextureImporterType.Sprite; t.spriteImportMode=SpriteImportMode.Multiple;
            t.spritePixelsPerUnit=100; t.npotScale=TextureImporterNPOTScale.None;
            t.alphaIsTransparency=true; t.mipmapEnabled=true; t.wrapMode=TextureWrapMode.Clamp;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            var factory=new SpriteDataProviderFactories(); factory.Init();
            var provider=factory.GetSpriteEditorDataProviderFromObject(t); provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects();
            int[] centers={196,536,908,1255,194,523,908,1238,185,531,902,1252};
            int[] top={0,358,722};
            int[,] bounds={{34,7,376,413},{444,24,812,413},{867,0,1207,413},{29,435,394,813},
                {443,434,799,807},{863,429,1228,812},{54,825,402,1248},{436,840,806,1249},{828,855,1251,1222}};
            if(name=="Colonia")bounds=new int[,]{{46,55,383,408},{426,151,820,384},{842,9,1249,409},
                {5,507,418,767},{492,425,816,826},{835,545,1253,759},{47,907,401,1226},{407,897,838,1199},{871,831,1218,1249}};
            if(name=="Fauna")bounds=new int[,]{{10,78,383,362},{426,43,797,365},{832,10,1251,363},
                {1,392,404,813},{405,470,826,793},{838,416,1252,794},{6,880,394,1204},{448,852,776,1201},{830,871,1243,1204}};
            if(name=="Garaje")bounds=new int[,]{{55,9,367,410},{466,15,788,405},{885,5,1209,406},
                {90,427,324,800},{516,454,735,798},{848,453,1239,743},{41,820,378,1252},{437,841,798,1218},{949,849,1136,1206}};
            var rects=new SpriteRect[suit?12:9];
            for(int i=0;i<rects.Length;i++)
            {
                string key = name+"_"+i.ToString("00");
                var rect=suit?new Rect(centers[i]-114,1086-top[i/4]-351,228,351)
                    :new Rect(bounds[i,0],1254-bounds[i,3],bounds[i,2]-bounds[i,0],bounds[i,3]-bounds[i,1]);
                rects[i]=new SpriteRect { name=key, rect=rect, spriteID=old.FirstOrDefault(x=>x.name==key)?.spriteID ?? GUID.Generate(),
                    alignment=SpriteAlignment.Center, pivot=new Vector2(.5f,.5f) };
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(x=>new SpriteNameFileIdPair(x.name,x.spriteID)).ToList());
            provider.Apply(); t.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        }
        public static void Illustration(string file)
        {
            var t=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+file);
            t.npotScale=TextureImporterNPOTScale.None; t.wrapMode=TextureWrapMode.Clamp;
            t.mipmapEnabled=false; t.textureCompression=TextureImporterCompression.Uncompressed; t.SaveAndReimport();
        }
        public static Sprite Single(string path, float units=1)
        {
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=TextureImporterType.Sprite; t.spriteImportMode=SpriteImportMode.Single;
            t.npotScale=TextureImporterNPOTScale.None; t.wrapMode=TextureWrapMode.Clamp;
            t.GetSourceTextureWidthAndHeight(out int w,out _); t.spritePixelsPerUnit=w/units;
            t.alphaIsTransparency=true; t.mipmapEnabled=true; t.textureCompression=TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        public static Sprite Surface(string label, Func<float,float,Color> paint, int width=128, int height=128)
        {
            string path="Assets/Art/"+label+".png";
            var tex = new Texture2D(width,height,TextureFormat.RGBA32,false);
            var col=new Color[width*height];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) col[y*width+x]=paint((x+.5f)/width,(y+.5f)/height);
            tex.SetPixels(col); tex.Apply(); File.WriteAllBytes(path,tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return Single(path);
        }
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out Color color); return color;
        }
        public static Color Panel(float x,float y)
        {
            float u=Mathf.Repeat(x*5,1),v=Mathf.Repeat(y*4,1);
            Color c=Hex("687478");
            if(u<.025f||v<.032f) c=Hex("182f39");
            else if(u<.05f||v<.06f) c=Hex("99a6a0");
            else if(u>.94f||v>.93f) c=Hex("394c53");
            if((u<.14f||u>.86f)&&(v<.16f||v>.84f)) c=Hex("334951");
            if(x<.035f||x>.965f||y<.04f||y>.96f)
                c=Mathf.Repeat((x+y)*26,1)>.5f?Hex("e2ad60"):Hex("363739");
            float a=.7f+.25f*Mathf.PerlinNoise(x*13,y*8)+.16f*Mathf.PerlinNoise(x*90,y*100);
            return new Color(c.r*a,c.g*a,c.b*a,1);
        }
        public static Color Pipe(float x,float y)
        {
            bool rib=x<.055f||x>.945f;
            if(y<.08f) return new Color(.09f,.04f,.04f,.55f);
            if(y<.17f || y>.95f || rib && (y<.26f || y>.87f)) return Hex("2c2a2d");
            if(rib) return y>.66f?Hex("dac093"):Hex("645960");
            return y<.38f?Hex("753522"):y<.68f?Hex("d04d23"):y<.84f?Hex("ffb151"):Hex("df652f");
        }
        public static Color Fence(float x,float y)
        {
            float f=Mathf.Repeat(x*4,1);
            if(y<.15f||y>.96f) return Hex("202f39");
            if(f<.08f||f>.92f) return y>.5f?Hex("d2c3a8"):Hex("3f5154");
            if(y>.83f)return Hex("f8dec0");
            if(y>.55f)return Mathf.Repeat(x*11+y*.6f,1)>.55f?Hex("d48c45"):Hex("364044");
            return Hex("465860");
        }
    }
}
