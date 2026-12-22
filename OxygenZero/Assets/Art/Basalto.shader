Shader "OxygenZero/Basalto" {
 Properties { [PerRendererData] _MainTex ("Textura", 2D) = "white" {} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
 Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR;};
 V vert(appdata_full v) { V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord; o.col=v.color; return o; }
 sampler2D _MainTex;
 half4 frag(V i):SV_Target {
 half4 c=tex2D(_MainTex,i.uv);
 half g=dot(c.rgb,half3(.33,.51,.16));
 c.rgb=lerp(half3(.028,.062,.109),half3(.57,.74,.77),saturate(g*1.35-.13));
 return c*i.col; }
 ENDCG
 }
 }
}
