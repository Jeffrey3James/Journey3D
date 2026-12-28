// Draws only the parts of a hero that are behind something, as a flat tinted shape.
Shader "Hidden/Journey3D/SeeThroughSilhouette"
{
    Properties { _SilhouetteColor ("Colour", Color) = (0.3, 0.75, 1, 0.55) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+470" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Greater
            Offset -1, -1
            // Each pixel is painted once, so overlapping limbs do not stack into darker patches.
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp NotEqual Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _SilhouetteColor;
            CBUFFER_END
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag() : SV_Target { return _SilhouetteColor; }
            ENDHLSL
        }
    }
}
