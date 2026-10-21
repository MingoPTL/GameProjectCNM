Shader "Bloodwood/Toxic/Transparent Acid"
{
 Properties
 {
  _NoiseTex("Surface ripples",2D)="gray"{}
  _Absorption("Acid absorption RGB",Color)=(.28,.08,.4,1)
  _Refraction("Refraction",Range(0,.04))=.0156
  _Cloudiness("Acid cloudiness",Range(0,1))=.5
  _Opacity("Optical surface",Range(0,1))=.8
  _CoreLight("Scattered light from core",Range(0,1))=1
 }
 SubShader
 {
  Tags { "Queue"="Transparent-30" "RenderType"="Transparent" }
  GrabPass { "_ToxicLiquidBackground" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _NoiseTex,_ToxicLiquidBackground;
   float4 _Absorption;float _Refraction,_Opacity,_CoreLight,_Cloudiness;
   struct v2f{float4 pos:SV_POSITION;float4 grab:TEXCOORD0;float3 N:TEXCOORD1;float3 V:TEXCOORD2;float3 local:TEXCOORD3;float2 uv:TEXCOORD4;};
   v2f vert(appdata_base v)
   {
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.grab=ComputeGrabScreenPos(o.pos);
    o.N=UnityObjectToWorldNormal(v.normal);o.V=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
    o.local=v.vertex.xyz;o.uv=v.texcoord.xy;return o;
   }
   float4 frag(v2f i):SV_Target
   {
    float2 ripple=tex2D(_NoiseTex,i.uv*3+float2(.03,-.06)*_Time.y).rg*2-1;
    float3 N=normalize(i.N),V=normalize(i.V);float facing=saturate(dot(N,V));
    float fres=.025+.975*pow(1-facing,5);
    float2 bend=mul((float3x3)UNITY_MATRIX_V,N).xy+ripple*.15;
    float4 samplePos=i.grab;samplePos.xy+=bend*_Refraction*(.35+.65*facing)*samplePos.w;
    float3 background=tex2Dproj(_ToxicLiquidBackground,UNITY_PROJ_COORD(samplePos)).rgb;
    float thickness=.2+facing*1.1;
    float3 transmission=exp(-_Absorption.rgb*thickness);
    float3 L=normalize(float3(-.35,1,.55));float spec=pow(saturate(dot(N,normalize(V+L))),110);
    // The outer liquid has no emission: green comes from transmission and the inner core.
    float coreScatter=_CoreLight/(1+dot(i.local,i.local)*7);
    // Suspended acid reduces background transmission while scattering core light.
    float3 suspendedAcid=float3(.19,.43,.10)*(.25+.75*_CoreLight);
    float3 c=lerp(background*transmission,suspendedAcid,_Cloudiness)+float3(.18,.55,.13)*coreScatter*(.5+.5*facing);
    c=lerp(c,float3(.30,.44,.34),fres*.65)+spec*float3(.65,.75,.65);
    return float4(c,_Opacity);
   }
   ENDCG
  }
 }
}
