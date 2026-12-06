Shader "ForestSurvival/CelestialSky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (.5,.65,.65,1)
        _Zenith ("Zenith", Color) = (.16,.37,.65,1)
        _SunDirection ("Sun direction", Vector) = (1,1,0,0)
        _MoonDirection ("Moon direction", Vector) = (-1,-1,0,0)
        _Night ("Night", Range(0,1)) = 0
        _CloudTime ("Cloud drift", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            float4 _Horizon, _Zenith;
            float3 _SunDirection, _MoonDirection;
            float _Night, _CloudTime;
            float hash(float2 p)
            {
                return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
            }
            float noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            float cloudNoise(float2 p)
            {
                float value=0, weight=.5333;
                for(int octave=0;octave<4;octave++)
                {
                    value+=noise(p)*weight;
                    p=p*2.03+float2(17.1,9.2); weight*=.5;
                }
                return value;
            }
            v2f vert(float4 vertex : POSITION)
            {
                v2f o; o.position = UnityObjectToClipPos(vertex);
                o.direction = mul((float3x3)unity_ObjectToWorld, vertex.xyz); return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 ray = normalize(i.direction);
                float3 color = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(ray.y), .55));
                float sunDistance = length(ray - normalize(_SunDirection));
                float moonDistance = length(ray - normalize(_MoonDirection));
                float sun = 1-smoothstep(.025, .028, sunDistance);
                float moon = 1-smoothstep(.021, .024, moonDistance);
                float visible = smoothstep(-.015, .02, ray.y);
                #if defined(SHADER_API_MOBILE)
                color = lerp(color, float3(1,.94,.7), sun * (1-_Night) * visible);
                color = lerp(color, float3(.76,.82,.94), moon * _Night * visible);
                #else
                float sunset = (1-_Night) * (1-smoothstep(.05,.45,_SunDirection.y));
                color += float3(.38,.12,.025) * sunset * exp(-sunDistance*3);
                color += float3(1,.65,.23) * exp(-sunDistance*28) * .5 * (1-_Night) * visible;
                color = lerp(color, float3(1,.94,.7), sun * (1-_Night) * visible);
                float craters = sin(ray.x*680 + sin(ray.z*430)*2) * sin(ray.y*520 + ray.z*310);
                float3 moonColor = float3(.76,.82,.94) * (.88+.12*craters);
                color += float3(.18,.24,.4) * exp(-moonDistance*40) * .35 * _Night * visible;
                color = lerp(color, moonColor, moon * _Night * visible);
                // A sky plane keeps the cloud field continuous across skybox faces.
                // Game time freezes this drift together with the day/night cycle.
                float2 cloudUV=ray.xz/max(ray.y,.12)*2.4+float2(_CloudTime*.009,_CloudTime*.003);
                float density=cloudNoise(cloudUV);
                float clouds=smoothstep(.49,.72,density)*smoothstep(.035,.22,ray.y);
                float shade=smoothstep(.45,.8,density);
                float3 cloudColor=lerp(float3(.68,.76,.83),float3(.97,.96,.92),shade);
                cloudColor=lerp(cloudColor,float3(.065,.085,.14)+shade*.025,_Night);
                cloudColor+=float3(.15,.065,.02)*sunset;
                color=lerp(color,cloudColor,clouds*.78);
                #endif
                return fixed4(color,1);
            }
            ENDCG
        }
    }
}
