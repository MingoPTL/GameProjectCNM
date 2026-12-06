Shader "ForestSurvival/SceneGround"
{
    Properties
    {
        _MainTex ("Original road and ground", 2D) = "white" {}
        _BumpMap ("Original normal", 2D) = "bump" {}
        _DetailAlbedoMap ("Close ground detail", 2D) = "gray" {}
        _DetailNormalMap ("Close ground normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap, _DetailAlbedoMap, _DetailNormalMap;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            #if defined(SHADER_API_MOBILE)
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb;
            #else
            float2 detailUV = IN.worldPos.xz / 3.0;
            half3 detail = tex2D(_DetailAlbedoMap, detailUV).rgb;
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * lerp(half3(1,1,1), detail * 2, .35);
            o.Normal = BlendNormals(UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), .35), UnpackScaleNormal(tex2D(_DetailNormalMap, detailUV), .45));
            #endif
            o.Smoothness = .04;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
