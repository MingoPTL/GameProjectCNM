Shader "Bloodwood/Menu/Animated Title Background"
{
    Properties
    {
        _MainTex ("Forest artwork", 2D) = "black" {}
        _AnimationTime ("Animation time", Float) = 0
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _AnimationTime;

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 blend = frac(uv);
                blend = blend * blend * (3 - 2 * blend);
                return lerp(
                    lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), blend.x),
                    blend.y);
            }

            float SoftRegion(float2 uv, float2 center, float2 radius)
            {
                float2 offset = (uv - center) / radius;
                return 1 - smoothstep(0, 1, dot(offset, offset));
            }

            float4 WindblownLeaves(float2 uv, float time, float2 grid, float2 velocity, float size)
            {
                float2 movingUV = uv - velocity * time;
                float2 cell = floor(movingUV * grid);
                float seed = Hash(cell);
                float phase = time * (2.4 + 2.0 * seed) + seed * 23;
                // Keep each leaf inside its cell while it flutters with the wind.
                float2 center = 0.32 + 0.36 * float2(seed, Hash(cell + 8.2));
                center += float2(sin(phase * 0.72), cos(phase)) * 0.10;
                float2 p = frac(movingUV * grid) - center;
                float angle = phase * 0.54 + sin(phase) * 0.65;
                float2 axis = float2(cos(angle), sin(angle));
                p = float2(dot(p, axis), dot(p, float2(-axis.y, axis.x)));
                float lengthwise = abs(p.x) / (size * lerp(0.65, 1.15, seed));
                float width = size * lerp(0.21, 0.48, abs(cos(phase * 1.26)));
                float leaf = 1 - smoothstep(0.80, 1.0, lengthwise + abs(p.y) / width);
                float3 color = lerp(float3(0.23, 0.075, 0.033), float3(0.65, 0.32, 0.13), seed);
                return float4(color, leaf * smoothstep(0.32, 0.51, seed));
            }

            fixed4 Fragment(v2f_img input) : SV_Target
            {
                float time = _AnimationTime;
                float3 forest = tex2D(_MainTex, input.uv).rgb;
                // Place effects in the artwork's coordinates, measured from the top left.
                float2 uv = float2(input.uv.x, 1 - input.uv.y);
                float brightness = dot(forest, float3(0.2126, 0.7152, 0.0722));

                float2 clouds = (uv - time * float2(0.074, -0.009)) * float2(10, 18);
                float cloudDensity = smoothstep(0.30, 0.73, Noise(clouds) * 0.74 + Noise(clouds * 2.1) * 0.26);
                float sky = SoftRegion(uv, float2(0.735, 0.105), float2(0.29, 0.29));
                forest = lerp(forest, float3(0.29, 0.35, 0.44),
                    sky * smoothstep(0.10, 0.35, brightness) * cloudDensity * 0.74);
                float moonGlow = SoftRegion(uv, float2(0.762, 0.102), float2(0.115, 0.165));
                forest += float3(0.05, 0.067, 0.09) * moonGlow * smoothstep(0.06, 0.38, brightness) * (1 - cloudDensity);

                float2 lowMist = (uv - time * float2(0.13, -0.015)) * float2(6, 26);
                float2 farMist = (uv - time * float2(0.061, 0.010)) * float2(9, 19);
                float lowDensity = smoothstep(0.28, 0.76, Noise(lowMist) * 0.69 + Noise(lowMist * 2.3) * 0.31);
                float farDensity = smoothstep(0.27, 0.74, Noise(farMist));
                float ground = SoftRegion(uv, float2(0.67, 0.635), float2(0.30, 0.17));
                float clearing = SoftRegion(uv, float2(0.665, 0.405), float2(0.28, 0.24));
                float litForest = lerp(0.40, 1.0, smoothstep(0.04, 0.23, brightness));
                float mist = (ground * lowDensity * 0.66 + clearing * farDensity * 0.32) * litForest;
                forest = lerp(forest, float3(0.45, 0.53, 0.61), mist);

                float lamp = SoftRegion(uv, float2(0.778, 0.508), float2(0.061, 0.092));
                float flicker = sin(time * 3.6) * 0.52 + sin(time * 6.1) * 0.35 + sin(time * 12.5) * 0.13;
                float warmPixels = smoothstep(0.035, 0.42, forest.r - forest.b);
                forest += float3(1, 0.53, 0.19) * lamp * (0.047 + 0.044 * flicker);
                forest *= 1 + lamp * warmPixels * flicker * 0.23;

                // Wind crosses the clearing; keep the foreground tree behind the lettering clear.
                float wind = smoothstep(0.43, 0.58, uv.x) * smoothstep(0.17, 0.35, uv.y)
                    * (1 - smoothstep(0.83, 1, uv.y));
                float4 farLeaves = WindblownLeaves(uv, time, float2(10, 6), float2(0.21, 0.045), 0.072);
                float4 nearLeaves = WindblownLeaves(uv + 0.47, time, float2(7, 4), float2(0.33, -0.082), 0.094);
                forest = lerp(forest, farLeaves.rgb, farLeaves.a * wind * 0.48);
                forest = lerp(forest, nearLeaves.rgb, nearLeaves.a * wind * 0.82);

                return fixed4(forest, 1);
            }
            ENDCG
        }
    }
}
