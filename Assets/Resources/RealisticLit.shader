Shader "AGY/RealisticLit"
{
    Properties
    {
        _MainTex ("Albedo Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 1, 1, 1)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.35
        _VertexColorMix ("Vertex Color Mix", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float4 vcol : COLOR;
                UNITY_FOG_COORDS(3)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _EmissionColor;
            float _Smoothness;
            float _VertexColorMix;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vcol = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 L = normalize(float3(0.48, 0.78, 0.38));
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 H = normalize(L + V);

                fixed4 tex = tex2D(_MainTex, i.uv);
                float3 albedo = tex.rgb * _Color.rgb;
                albedo = lerp(albedo, albedo * i.vcol.rgb, _VertexColorMix);

                float ndotl = saturate(dot(N, L));
                float wrapDiff = saturate((dot(N, L) + 0.35) / 1.35);
                float hemi = N.y * 0.5 + 0.5;
                float3 skyAmbient = lerp(float3(0.18, 0.17, 0.15), float3(0.42, 0.52, 0.65), hemi);

                float shininess = lerp(8.0, 96.0, _Smoothness);
                float spec = pow(saturate(dot(N, H)), shininess) * (_Smoothness * 0.65);
                float rim = pow(1.0 - saturate(dot(N, V)), 3.2) * 0.14;

                float3 sunColor = float3(1.05, 0.98, 0.88);
                float3 lit = albedo * (skyAmbient * 0.72 + sunColor * (ndotl * 0.85 + wrapDiff * 0.15));
                lit += sunColor * spec + float3(0.55, 0.72, 0.95) * rim * albedo + _EmissionColor.rgb;

                fixed4 finalCol = fixed4(lit, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, finalCol);
                return finalCol;
            }
            ENDCG
        }
    }
}