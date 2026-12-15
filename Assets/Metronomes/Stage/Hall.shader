Shader "Metronomes/Concert lighting"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            // Exposure, solo spotlight, tap impulse, ensemble coupling.
            float4 _Lighting;
            float2 _Arm;
            float3 _BulbCenter;
            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 clip : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 model : TEXCOORD2;
            };
            Pixel vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Pixel o;
                o.clip = UnityObjectToClipPos(i.vertex);
                o.color = float4(GammaToLinearSpace(i.color.rgb), i.color.a);
                o.world = mul(unity_ObjectToWorld, i.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(i.normal);
                o.model = float4(i.vertex.xyz, i.uv.x);
                if (i.uv.x == 0 && i.vertex.y > _BulbCenter.y - .059 && i.color.a == 0)
                {
                    o.normal = UnityObjectToWorldNormal(i.vertex.xyz - _BulbCenter);
                    o.model.w = -1;
                }
                return o;
            }

            float grain(float2 p)
            {
                float bands = p.x * 43 + 1.4 * sin(p.y * 4 + p.x * 8) + .55 * sin(p.y * 13);
                return 1 + .14 * sin(bands + 1.3 * sin(bands * .38)) + .075 * cos(bands * 3);
            }

            float3 studio(float3 r)
            {
                // Elongated key and rim reflections in the lacquer and turned brass.
                float a = abs(r.x + .42 + r.y * .32);
                float b = abs(r.x - .58 + r.y * .18);
                return float3(1,.8,.52) * (1.6 * exp(-80*a) + .42 * exp(-9*a) + .26 * exp(-5*b))
                    + float3(.52,.8,1) * (1.5 * exp(-60*b) + .52 * pow(saturate(r.y), 6));
            }

            half4 frag(Pixel i) : SV_Target
            {
                float3 p = i.world;
                float3 n = normalize(i.normal);
                float3 eye = normalize(_WorldSpaceCameraPos - p);
                float3 r = reflect(-eye,n);
                float3 key = normalize(float3(-.52,.84,-.62));
                float3 rim = normalize(float3(.66,.48,.45));
                float d = length(p.xz);
                float metal = i.color.a;
                float solo = 1 - smoothstep(.85,2.1,d);
                float power = _Lighting.y * (1 + .32 * _Lighting.z);
                float type = i.model.w;
                float3 base = i.color.rgb;
                float3 amber = float3(1,.59,.235);
                float3 ice = float3(.26,.58,.87);
                float3 fill = float3(.125,.16,.20) + ice * .23 * saturate(n.x);
                float facing = saturate(dot(key,n));
                float fresnel = pow(1 - saturate(dot(n,eye)), 4);
                float3 light = fill + float3(1,.82,.60) * facing * 1.42
                    + saturate(dot(n,rim)) * (ice + .6 * amber);
                float3 reflection = studio(r) + 3 * pow(saturate(dot(key,r)),32) * amber
                    + 2 * pow(saturate(dot(rim,r)),24) * ice;
                float3 emboss = lerp(.023, .42, fresnel) * reflection;
                float3 color = base * light + lerp(emboss, base * (.12 + reflection * 1.8), metal);

                if (type < -.5)
                {
                    // Dark amber glass catches the stage lights even between ticks.
                    color = base * (.32 + .68 * facing) + .26 * reflection
                          + .6 * fresnel * ice + .085 * amber * saturate(-n.y);
                }
                else if (type < .5)
                {
                    float timber = (1-metal) * smoothstep(.005,.05,base.r-base.b) * (1-smoothstep(.38,.8,base.r));
                    color *= lerp(1, grain(i.model.xy),timber);
                    float pool = .66 + .22 * cos(p.x * 2.25 + p.z * .4) + .17 * sin(4*p.z);
                    float depth = exp(-.112 * max(0,p.z));
                    float level = (.08 + .73 * depth) * pool * (1 + .48 * _Lighting.w);
                    float focus = exp(-1.14*pow(abs(p.x+.18),2) - .37*pow(abs(p.y-1.98),2));
                    color *= lerp(level, .16 + 1.19 * power * focus, solo);
                    color += metal * base * float3(1,.77,.45) * (.045 + .115 * solo * power);
                    // A narrow softbox reflected by the curved brass fittings.
                    float band = abs(sin(7*p.x+1.5*p.y + 1.3*p.z));
                    color += (base + .15) * metal * exp(-7*band) * (solo*.73 + level*.41);
                    color += pow(saturate(n.y),3) * float3(.48,.28,.12) * (.08 + .18*solo);
                    color += (1-depth) * float3(.006,.017,.026);
                    if (solo > .5 && i.model.z < -.30)
                    {
                        // The moving poise and shaft cast a short penumbra onto the enamel.
                        float2 offset = i.model.xy - float2(.043,.54);
                        float2 cast = float2(dot(offset,float2(_Arm.y,-_Arm.x)),dot(offset,_Arm));
                        float bar = max(abs(cast.x) - .022,abs(cast.y-.64)-.64);
                        float poise = max(abs(cast.x) - .088,abs(cast.y-.88)-.079);
                        color *= .44 + .56*smoothstep(-.022,.042,min(bar,poise));
                        color *= .70 + .30 * smoothstep(0,.22, i.model.y);
                    }
                }
                else if (type < 3.5)
                {
                    float2 plane = p.xz;
                    float wood = grain(plane * .67);
                    if (type > 2.5)
                    {
                        float plank = frac(p.x * 1.7 + .52);
                        wood *= .72 + .26 * smoothstep(.0,.012, min(plank,1-plank));
                        float luster = exp(-1.5 * abs(p.x)) * exp(-.54 * abs(p.z + 1.25));
                        float highlight = exp(-14 * abs(abs(p.x) - .96));
                        color = base * wood * (.31 + .065 * sin(30 * p.x) + .52 * metal)
                             + amber * (.05 + .12 * highlight) * luster * wood + ice * .022 * (1-solo);
                        color *= smoothstep(1.1,1.65,d) * .9;
                    }
                    else
                    {
                        float angle = atan2(p.x,p.z);
                        float flute = .72 + .28 * cos(172*angle);
                        float rib = step(.186,p.y)*step(p.y,.381)*(1-metal)*(1-abs(n.y));
                        color *= lerp(wood, flute, rib);
                        color *= (type < 1.5) ? .19 + .30*power : .13 * exp(-.09 * p.z);
                        color += (type < 1.5) ? amber * .06 * exp(-24 * abs(p.y-.469)) : ice*.008;
                        color += metal * amber * .35 * exp(-18*abs(abs(p.x)-.87)) * (type < 1.5);
                    }
                }
                else
                {
                    color = amber * ((d < 2) ? .92 + _Lighting.z : .048 + .052 * _Lighting.w);
                }
                // A soft highlight shoulder keeps the scale legible.
                color *= _Lighting.x;
                color = color / (1 + .48*color);
                return half4(color,1);
            }
            ENDCG
        }
    }
}
