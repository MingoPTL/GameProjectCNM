Shader "ForestSurvival/TrialWendigo"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _MetalMap ("Metallic", 2D) = "black" {}
        _BumpScale ("Normal strength", Range(0,2)) = .7
        _Color ("Hit tint", Color) = (1,1,1,1)
        _LavaPower ("Chest charge", Range(0,1)) = 0
        _EyePower ("Eye pulse", Float) = 0
        _HeadPosition ("Head", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap, _RoughnessMap, _MetalMap;
        fixed4 _Color;
        half _BumpScale, _LavaPower;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 albedo = tex2D(_MainTex, IN.uv_MainTex).rgb;
            o.Albedo = albedo * _Color.rgb;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            o.Smoothness = clamp(1 - tex2D(_RoughnessMap, IN.uv_MainTex).r, .12, .65);
            o.Metallic = tex2D(_MetalMap, IN.uv_MainTex).r * .25;
            // Vertex mask follows the skinned chest. Orange chest markings become
            // red embers, without illuminating grey fur, antlers or arm tendons.
            half hot = saturate((albedo.r - albedo.g * .85) * 4)
                     * saturate((albedo.r - albedo.b * 1.3) * 4) * IN.color.r;
            half pulse = 1 + .06 * sin(_Time.y * 17);
            o.Emission = hot * lerp(albedo * .4, half3(4.8,.07,.008) * pulse, _LavaPower);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
