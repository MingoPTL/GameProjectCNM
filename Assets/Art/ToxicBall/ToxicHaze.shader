Shader "Bloodwood/Toxic/Vapour Distortion"
{
 Properties { _NoiseTex("RG Noise",2D)="gray"{} _Strength("Screen distortion",Range(0,.03))=.006 _Opacity("Opacity",Range(0,1))=.28 }
 SubShader
 {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
  GrabPass { "_ToxicBackground" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _NoiseTex,_ToxicBackground;float _Strength,_Opacity;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float4 grab:TEXCOORD0;float2 uv:TEXCOORD1;float alpha:TEXCOORD2;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.grab=ComputeGrabScreenPos(o.pos);o.uv=v.uv;o.alpha=v.color.a;return o;}
   float4 frag(v2f i):SV_Target
   {
    float mask=pow(saturate(1-length(i.uv*2-1)),1.6)*i.alpha;
    float2 flow=tex2D(_NoiseTex,i.uv*2+float2(.12,-.22)*_Time.y).rg*2-1;
    i.grab.xy+=flow*_Strength*mask*i.grab.w;
    float3 scene=tex2Dproj(_ToxicBackground,UNITY_PROJ_COORD(i.grab)).rgb;
    return float4(scene*lerp(float3(1,1,1),float3(.8,1.08,.7),mask*.22),mask*_Opacity);
   }
   ENDCG
  }
 }
}
