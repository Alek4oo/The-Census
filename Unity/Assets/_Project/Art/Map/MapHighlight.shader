// Draws the province-ID map and brightens the one province whose ID colour equals _SelectedColor.
// The texture is imported with sRGB off, so the sampled values are the raw file bytes / 255.
// Set _SelectedColor with Material.SetVector (not SetColor) so Unity does not convert it to linear.
Shader "Census/MapHighlight"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        _SelectedColor ("Selected ID Colour (raw RGB 0..1, -1 = none)", Vector) = (-1, -1, -1, 0)
        _HighlightAmount ("Highlight Amount", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _SelectedColor;
            float _HighlightAmount;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        Varyings vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv; // no tiling/offset: _MainTex_ST would turn off the 2D SRP Batcher
            output.color = input.color;
            return output;
        }

        half4 frag(Varyings input) : SV_Target
        {
            half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

            // Same province = same colour, up to half of one 8-bit step (1/255).
            float3 difference = abs(color.rgb - _SelectedColor.rgb);
            if (all(difference < 0.5 / 255.0))
                color.rgb = lerp(color.rgb, half3(1, 1, 1), _HighlightAmount);

            return color * input.color;
        }
        ENDHLSL

        // Same two passes as URP's Sprite-Unlit-Default: one for the 2D Renderer, one for the forward renderer.
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
