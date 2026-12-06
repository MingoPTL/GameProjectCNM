Shader "Bloodwood/Mobile/Forest Ground"
{
    Properties { _MainTex ("Road and ground", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; };
        void surf(Input input, inout SurfaceOutput output)
        {
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb;
            output.Alpha = 1;
        }
        ENDCG
    }
}
