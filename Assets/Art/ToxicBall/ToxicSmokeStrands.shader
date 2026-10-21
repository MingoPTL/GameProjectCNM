Shader "Bloodwood/Toxic/Smoke Filaments"
{
 Properties { _NoiseTex("Flow noise",2D)="gray"{} _Fade("Fade",Range(0,1))=1 _Opacity("Density",Range(0,2))=.8 }
 SubShader
 {
  Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _NoiseTex;float _Fade,_Opacity;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target
   {
    float2 uv=i.uv;float t=_Time.y;
    // Broad, broken density clouds. High cross-ribbon frequencies produce
    // parallel wires instead of vapor when the ribbon is stretched in flight.
    float2 seed=i.color.rg*3;
    float n=tex2D(_NoiseTex,float2(uv.x*.55,uv.y*1.8-t*.16)+seed).r;
    float detail=tex2D(_NoiseTex,float2(uv.x*1.4+n*.2,uv.y*5.5-t*.28)+seed.yx).g;
    float edge=uv.x-.5+(n-.5)*.22;
    float thread=pow(saturate(1-edge*edge*4),2.5);
    float ends=smoothstep(0,.08,uv.y)*(1-smoothstep(.68,1,uv.y));
    float density=smoothstep(.29,.73,n*.65+detail*.35);
    float3 color=lerp(float3(.018,.028,.021),float3(.29,.40,.28),smoothstep(.28,.68,detail));
    return float4(color,thread*ends*density*_Opacity*_Fade*i.color.a);
   }
   ENDCG
  }
 }
}
