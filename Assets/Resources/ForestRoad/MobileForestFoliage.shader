Shader "Bloodwood/Mobile/Foliage"
{
    Properties
    {
        _MainTex ("Foliage Atlas", 2D) = "white" {}
        _Cutoff ("Cutout", Range(0, 1)) = .35
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff noforwardadd novertexlights exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; };
        void surf(Input input, inout SurfaceOutput output)
        {
            fixed4 foliage = tex2D(_MainTex, input.uv_MainTex);
            output.Albedo = foliage.rgb;
            output.Alpha = foliage.a;
        }
        ENDCG
    }
}
