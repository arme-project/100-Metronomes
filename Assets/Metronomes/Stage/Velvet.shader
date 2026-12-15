Shader "Metronomes/Velvet"
{
    SubShader
    {
        Tags { "Queue"="Background" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Lighting;
            struct Pixel { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Pixel vert(float4 vertex : POSITION)
            {
                Pixel o;
                o.clip = float4(vertex.x, vertex.y * _ProjectionParams.x, 0, 1);
                o.uv = vertex.xy * float2(_ScreenParams.x / _ScreenParams.y,1);
                return o;
            }
            half4 frag(Pixel i) : SV_Target
            {
                float2 p = i.uv;
                float x = p.x + .018 * sin(8*p.x+3*p.y);
                float folds = .5 + .32*sin(x*32) + .18*cos(61*x + cos(13*x));
                float glint = pow(saturate(folds), 3);
                float lum = .28 + .72 * exp(-3*abs(p.y-.51));
                float3 velvet = float3(.006,.019,.029) * (.5 + folds)
                    + float3(.022,.064,.072) * glint * lum;
                velvet += float3(.19,.084,.032) * exp(-7 * abs(abs(x)-1.26)) * lum * glint;
                return half4(_Lighting.x * velvet * .51,1);
            }
            ENDCG
        }
    }
}
