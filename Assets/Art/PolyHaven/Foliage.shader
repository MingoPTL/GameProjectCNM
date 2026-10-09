Shader "ForestSurvival/Foliage"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        _AlphaTex ("Leaf mask", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cutout", Range(0,1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow alphatest:_Cutoff
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex, _AlphaTex, _BumpMap;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a * tex2D(_AlphaTex, IN.uv_MainTex).r;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Normal.z *= IN.facing >= 0 ? 1 : -1;
            o.Metallic = 0; o.Smoothness = 0.05;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
