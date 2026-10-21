Shader "Bloodwood/Toxic/Acid Pool"
{
 Properties { _NoiseTex("Flow noise",2D)="gray"{} _Fade("Fade",Range(0,1))=1 [HDR]_Glow("Poison",Color)=(.45,1.8,.045,1) }
 SubShader
 {
  Tags { "Queue"="Transparent-30" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _NoiseTex;float _Fade;float4 _Glow;
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   float4 frag(v2f i):SV_Target
   {
    float2 p=i.uv*2-1;float r=length(p);float t=_Time.y;
    float n=tex2D(_NoiseTex,i.uv*2+float2(.02,-.03)*t).r;
    float n2=tex2D(_NoiseTex,i.uv*5+float2(-.04,.01)*t).g;
    float edge=1-smoothstep(.77+n*.17,.96,r);
    float vein=pow(saturate(1-abs(n2-.52)*15),3);
    float bubbles=pow(saturate(sin((n*12+n2*4)*6.28-t*2)),12);
    float3 c=lerp(float3(.012,.045,.004),_Glow.rgb,n*.35+vein*.45+bubbles*.22);
    return float4(c,edge*_Fade*.91);
   }
   ENDCG
  }
 }
}
