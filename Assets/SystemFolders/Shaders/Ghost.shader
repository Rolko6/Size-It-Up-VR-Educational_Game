// "X-ray" ghost for the size reveal: a translucent, softly shaded silhouette that is drawn
// on top of the 3D scene (ZTest Always), so the real-size ghost stays visible even when it
// sits inside a bigger guessed model. A stencil test lets each pixel be drawn only once,
// so overlapping parts of the ghost (legs behind body, etc.) don't stack up darker.
Shader "SizeItUp/Ghost"
{
    Properties
    {
        _BaseColor("Color", Color) = (0.55, 0.8, 1, 0.45)
        _RimColor("Rim Color", Color) = (0.85, 0.95, 1, 0.8)
        _RimPower("Rim Power", Range(0.5, 8)) = 2.5
        [IntRange] _StencilRef("Stencil Ref", Range(1, 255)) = 77
    }

    SubShader
    {
        // Queue Transparent-1: after all opaque models (so it shows through the guessed one),
        // but before world-space UI and text (queue 3000), which therefore stay on top.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-1" "IgnoreProjector" = "True" }

        Pass
        {
            Name "GhostXRay"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back

            Stencil
            {
                Ref [_StencilRef]
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                float _StencilRef;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewDirWS);
                half facing = saturate(dot(n, v));
                // Simple top light so the shape still reads, plus a bright rim outline.
                half shade = 0.75h + 0.25h * saturate(n.y);
                half rim = pow(1.0h - facing, _RimPower);
                half3 col = lerp(_BaseColor.rgb * shade, _RimColor.rgb, rim);
                half alpha = saturate(lerp(_BaseColor.a, _RimColor.a, rim));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
