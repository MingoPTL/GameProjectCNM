Shader "ForestSurvival/WendigoLava"
{
    Properties
    {
        _MainTex ("Creature albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Creature normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = .55
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = .2
        _Metallic ("Metallic", Range(0,1)) = 0
        _LavaPower ("Lava power", Float) = 0
        _EyePower ("Red eye pulse", Float) = 0
        _HeadPosition ("Head world position", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Glossiness, _Metallic, _LavaPower, _EyePower, _BumpScale;
        float4 _HeadPosition;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 baseColor=tex2D(_MainTex,IN.uv_MainTex).rgb;
            o.Albedo=baseColor*_Color.rgb; o.Alpha=1;
            o.Normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_MainTex),_BumpScale);
            o.Metallic=_Metallic;o.Smoothness=_Glossiness;
            // Only the orange markings glow; bone and grey fur stay naturally lit.
            half molten=saturate((baseColor.r-baseColor.g*1.25)*4)*saturate((baseColor.r-baseColor.b*1.8)*3);
            half head=1-smoothstep(.22,.48,distance(IN.worldPos,_HeadPosition.xyz));
            half eye=head*molten*_EyePower;
            o.Emission=baseColor*molten*(.12+_LavaPower*2.2)+half3(4,.005,0)*eye;
        }
        ENDCG
    }
    FallBack "Standard"
}
