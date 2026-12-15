Shader "Metronomes/Atmosphere"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Lighting;
            float _Atmosphere;
            float _LampLevels[100]; // Centre, then the 99 tier seats.
            struct Pixel { float4 clip : SV_POSITION; float3 uv : TEXCOORD0; float intensity : TEXCOORD1; };

            Pixel vert(float4 v : POSITION, float4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Pixel o;
                o.clip = UnityObjectToClipPos(v);
                o.uv = float3(uv,color.r);
                o.intensity = 0;
                if (color.r > .5)
                {
                    o.clip = float4(v.x, v.y * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE, 1);
                    o.uv.x *= _ScreenParams.x / _ScreenParams.y;
                }
                else if (color.g > .5)
                {
                    int channel = (int)(255 * color.b + .5);
                    o.intensity = _LampLevels[channel];
                    // Place the halo just in front of its glass. Depth testing
                    // still lets nearer instruments occlude lamps behind them.
                    float3 bulb = UnityObjectToViewPos(v.xyz);
                    bulb -= normalize(bulb) * (1.1 * abs(uv.x));
                    bulb.xy += uv * 5.5 * step(.0001, o.intensity);
                    o.clip = mul(UNITY_MATRIX_P, float4(bulb,1));
                    o.uv = float3(sign(uv) * 5.5, -1);
                }
                return o;
            }

            // Distances are measured in bulb radii. Alpha zero adds only light.
            half4 lamp(float2 p, float intensity)
            {
                float r = length(p);
                float core = 1 - smoothstep(.47, 1.06, r);
                float halo = exp(-1.05 * r) * (1 - smoothstep(4,5.5,r));
                float ray = min(abs(p.x), abs(p.y));
                float star = exp(-9 * ray - .39 * r) * (1 - smoothstep(2,5.5,r));
                float3 glow = float3(1.5,.96,.46) * core + float3(1,.36,.065) * halo * 1.55;
                glow += float3(1,.78,.39) * star * intensity;
                return half4(glow * intensity, 0);
            }

            float dust(float2 uv, float speed)
            {
                float t = _Time.y * speed;
                float2 q = uv + float2(.15 * sin(t), t * .5);
                float2 cell = floor(q);
                float seed = frac(sin(dot(cell,float2(59.42,12.47))) * 4563.16);
                float2 offset = .3 * float2(sin(62*seed+t),cos(40*seed+t));
                float2 d = frac(q) - .5 - offset;
                return exp(-dot(d,d)*1150) * pow(seed,4) * (.55 + .45 * cos(t*2 + seed*53));
            }

            half4 frag(Pixel i) : SV_Target
            {
                if (i.uv.z < 0) return lamp(i.uv.xy, i.intensity);
                if (i.uv.z < .5)
                {
                    float2 r = abs(i.uv.xy);
                    float under = 1-smoothstep(.42,.86,max(r.x,r.y));
                    float2 cast = i.uv.xy-float2(.25,.31);
                    float shadow = 1 - smoothstep(.35,.67,length(cast));
                    return half4(0,0,0, max(.95*under,.66*shadow));
                }
                float2 p = i.uv.xy;
                float d = abs(p.x) / (1.22 - .68 * p.y);
                float beams = .5 + .16 * sin(24*d) + .1*cos(49*d) + .18*cos(3*d);
                float glow = exp(-4*d*d) * smoothstep(-.65,.82,p.y) * beams;
                float shafts = exp(-42 * pow(abs(abs(p.x) + p.y * .48 - 1.45),2));
                float2 uv = p * 10;
                float motes = dust(uv,.22) + dust(uv*1.65,-.16);
                float3 light = float3(1,.62,.28) * (.068*glow*_Lighting.y + (.075+glow)*motes);
                light += float3(.021,.042,.059) * shafts * smoothstep(-.65,1,p.y);
                float2 radial = float2(p.x * _ScreenParams.y / _ScreenParams.x, p.y);
                float vignette = .80 * smoothstep(.34,1.96,dot(radial,radial));
                vignette += .40 * (1-vignette) * (1-smoothstep(-1,-.7,p.y));
                return half4(light * _Lighting.x * _Atmosphere, vignette);
            }
            ENDCG
        }
    }
}
