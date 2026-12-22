using UnityEditor;
using UnityEngine;
namespace OxygenZero.Editor
{
    public sealed class SpriteEdges : AssetPostprocessor
    {
        void OnPostprocessTexture(Texture2D tex)
        {
            if(assetPath!="Assets/Resources/Garaje.png"&&assetPath!="Assets/Resources/Fauna.png")return;
            var pixels=tex.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
                pixels[i].a=(byte)Mathf.Clamp((pixels[i].a-105)*2,0,255);
            tex.SetPixels32(pixels);tex.Apply();
        }
    }
}
