Shader "Bloodwood/Toxic/Liquid Splash"
{
 Properties { [HDR]_Color("Acid",Color)=(.7,1.4,.35,1) _Fade("Fade",Range(0,1))=1 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Color;float _Fade;
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   float4 frag(v2f i):SV_Target
   {
    float veins=.5+.5*sin(i.uv.x*94+sin(i.uv.y*12)*2);
    float a=(1-smoothstep(.5,1,i.uv.y))*(.65+.2*veins)*_Fade;
    return float4(_Color.rgb*(.8+veins*.2),a);
   }
   ENDCG
  }
 }
}
