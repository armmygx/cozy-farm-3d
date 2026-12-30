Shader "CozyFarm/CozyToonLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Color ("Fallback Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.68, 0.64, 0.74, 1)
        _RimColor ("Rim Highlight Color", Color) = (1.0, 0.97, 0.85, 0.35)
        _RimPower ("Rim Sharpness", Range(1.0, 8.0)) = 3.2
        _OutlineColor ("Cartoon Outline Color", Color) = (0.23, 0.17, 0.13, 1)
        _OutlineWidth ("Outline Width (World)", Range(0.0, 0.06)) = 0.018
    }

    // ========================================================================
    // SUBSHADER 1: UNIVERSAL RENDER PIPELINE (URP - Unity 2022 LTS & Unity 6)
    // ========================================================================
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        // Pass 1: 3-Band Warm Cozy Cel-Shading + Rim Light + Real Cast Shadows
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4 color       : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4 vertColor   : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.vertColor = (dot(IN.color.rgb, IN.color.rgb) > 0.001) ? IN.color : half4(1, 1, 1, 1);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);

                float ndotl = dot(N, L);
                float shadow = mainLight.shadowAttenuation;

                // Soft 3-band cozy cel-shading with smooth transitions
                float litFactor = ndotl * 0.5 + 0.5;
                float celBand = smoothstep(0.35, 0.48, litFactor) * 0.65 + smoothstep(0.72, 0.84, litFactor) * 0.35;
                celBand *= lerp(0.42, 1.0, shadow);

                // Trilight sky/ground bounce for rich 3D volume
                float upBounce = saturate(N.y * 0.5 + 0.5);
                half3 bounceLight = lerp(half3(0.84, 0.90, 0.78), half3(1.02, 0.99, 0.94), upBounce);

                half3 albedo = _BaseColor.rgb * IN.vertColor.rgb;
                half3 shaded = albedo * lerp(_ShadowTint.rgb, half3(1.06, 1.04, 1.0), celBand) * bounceLight * mainLight.color;

                // Warm sunlight Fresnel Rim Light for 3D pop on mobile screens
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * saturate(ndotl + 0.35);
                shaded += _RimColor.rgb * (rim * _RimColor.a);

                return half4(shaded, 1.0);
            }
            ENDHLSL
        }

        // Pass 2: Inverted-Hull 3D Cartoon Outline
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                if (_OutlineWidth <= 0.0001)
                {
                    OUT.positionCS = float4(0.0, 0.0, 0.0, 0.0);
                    return OUT;
                }
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                posWS += normWS * _OutlineWidth;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                clip(_OutlineWidth - 0.0001);
                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }

    // ========================================================================
    // SUBSHADER 2: BUILT-IN RENDER PIPELINE FALLBACK
    // ========================================================================
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Back
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Lighting.cginc"

            fixed4 _BaseColor;
            fixed4 _ShadowTint;
            fixed4 _RimColor;
            float _RimPower;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNrm : TEXCOORD1;
                fixed4 vcol     : COLOR;
                SHADOW_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNrm = UnityObjectToWorldNormal(v.normal);
                o.vcol = (dot(v.color.rgb, v.color.rgb) > 0.001) ? v.color : fixed4(1, 1, 1, 1);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNrm);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float shadow = SHADOW_ATTENUATION(i);

                float litFactor = dot(N, L) * 0.5 + 0.5;
                float celBand = smoothstep(0.35, 0.48, litFactor) * 0.65 + smoothstep(0.72, 0.84, litFactor) * 0.35;
                celBand *= lerp(0.42, 1.0, shadow);

                float upBounce = saturate(N.y * 0.5 + 0.5);
                float3 bounceLight = lerp(float3(0.84, 0.90, 0.78), float3(1.02, 0.99, 0.94), upBounce);

                float3 albedo = _BaseColor.rgb * i.vcol.rgb;
                float3 shaded = albedo * lerp(_ShadowTint.rgb, float3(1.06, 1.04, 1.0), celBand) * bounceLight;

                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * saturate(dot(N, L) + 0.35);
                shaded += _RimColor.rgb * (rim * _RimColor.a);

                return fixed4(shaded, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                if (_OutlineWidth <= 0.0001)
                {
                    o.pos = float4(0.0, 0.0, 0.0, 0.0);
                    return o;
                }
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = normalize(UnityObjectToWorldNormal(v.normal));
                wp += wn * _OutlineWidth;
                o.pos = UnityWorldToClipPos(wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(_OutlineWidth - 0.0001);
                return fixed4(_OutlineColor.rgb, 1.0);
            }
            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    FallBack "Diffuse"
}
