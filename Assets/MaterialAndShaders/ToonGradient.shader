Shader "Kristine/Toon Gradient"
{
    Properties
    {
        [Header(Gradient)]
        _TopColor("Top Color", Color) = (1, 0.25, 0.45, 1)
        _BottomColor("Bottom Color", Color) = (1, 0.75, 0.2, 1)
        _MinHeight("Gradient Bottom (world Y)", Float) = 0
        _MaxHeight("Gradient Top (world Y)", Float) = 2

        [Header(Cel Shading)]
        _LightStepFalloff("Light Step Falloff", Range(0, 1)) = 0.1
        _AmbientLight("Ambient Light", Color) = (0, 0.075, 0.15, 1)
        _Gloss("Gloss", Float) = 20
        _GlossStepFalloff("Gloss Step Falloff", Range(0, 1)) = 0.5

        [Header(Optional Gnome Texture)]
        _MainTex("Texture", 2D) = "white" {}
        _TextureStrength("Texture Strength", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float  _TextureStrength;
                float4 _TopColor;
                float4 _BottomColor;
                float  _MinHeight;
                float  _MaxHeight;
                float  _LightStepFalloff;
                float4 _AmbientLight;
                float  _Gloss;
                float  _GlossStepFalloff;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                // Fix: normal converted to world space so lighting works on rotated objects
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 normal  = normalize(i.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);

                // URP main light (the directional sun)
                Light mainLight = GetMainLight();
                float3 lightDir = mainLight.direction;

                // --- Shader 1: Gradient (world height instead of UV) ---
                float t = smoothstep(_MinHeight, _MaxHeight, i.positionWS.y);
                float3 gradient = lerp(_BottomColor.rgb, _TopColor.rgb, t);

                // Optional: blend in the gnome's own texture
                float3 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float3 baseColor = lerp(gradient, gradient * tex, _TextureStrength);

                // --- Shader 2: Cel shading ---
                // Diffuse: hard step between light and shadow
                float diffuse = step(_LightStepFalloff, saturate(dot(lightDir, normal)));
                float3 directLight = mainLight.color * diffuse;

                // Specular (Phong): hard-edged highlight, only on the lit side
                float3 viewReflect = reflect(-viewDir, normal);
                float spec = pow(saturate(dot(viewReflect, lightDir)), _Gloss);
                spec = step(_GlossStepFalloff, spec) * diffuse;
                float3 specular = mainLight.color * spec;

                // --- Combine: the gradient replaces the single colour ---
                float3 result = (_AmbientLight.rgb + directLight) * baseColor + specular;
                return half4(result, 1);
            }
            ENDHLSL
        }

        // Borrowed from URP Lit so the gnome casts shadows and shows up in depth of field
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}