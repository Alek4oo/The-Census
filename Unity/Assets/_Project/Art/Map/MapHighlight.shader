// Draws the political map: province colours from a palette, shaded relief, depth-coloured water,
// province borders, coastlines and an outline around the selected province.
//
// _IndexTex (built at runtime by MapPainter, point-sampled, linear):
//   r + g * 256 = province id, b = kind (0 water, 1 foreign land, 2 province).
// _PaletteTex: one texel per province id with its display colour.
// _TerrainTex (map_terrain.png): land = hillshade grey, water = final water colour.
Shader "Census/MapHighlight"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture (ID map)", 2D) = "white" {}
        [NoScaleOffset] _IndexTex ("Index (set at runtime)", 2D) = "black" {}
        [NoScaleOffset] _PaletteTex ("Palette (set at runtime)", 2D) = "white" {}
        [NoScaleOffset] _TerrainTex ("Terrain", 2D) = "grey" {}
        _PaletteSize ("Palette Size", Float) = 256
        _SelectedId ("Selected Province Id (-1 = none)", Float) = -1

        _ForeignColor ("Foreign Land", Color) = (0.72, 0.70, 0.65, 1)
        _ReliefStrength ("Relief Strength", Range(0, 1)) = 0.65
        _BorderColor ("Province Border (alpha = strength)", Color) = (0.15, 0.12, 0.10, 0.45)
        _StateBorderColor ("Realm Border (alpha = strength)", Color) = (0.10, 0.06, 0.05, 0.75)
        _CoastColor ("Coastline (alpha = strength)", Color) = (0.12, 0.16, 0.20, 0.6)
        _SelectedBorderColor ("Selected Outline", Color) = (1.0, 0.85, 0.35, 1)
        _SelectedBrighten ("Selected Brighten", Range(0, 1)) = 0.3
        _BorderWidth ("Border Width (screen pixels)", Range(0.5, 3)) = 1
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
        TEXTURE2D(_IndexTex);
        TEXTURE2D(_PaletteTex);
        TEXTURE2D(_TerrainTex);
        SAMPLER(sampler_point_clamp);
        SAMPLER(sampler_linear_clamp);

        // No _ST or _TexelSize here: they would turn off the 2D SRP Batcher.
        CBUFFER_START(UnityPerMaterial)
            float _PaletteSize;
            float _SelectedId;
            float4 _ForeignColor;
            float _ReliefStrength;
            float4 _BorderColor;
            float4 _StateBorderColor;
            float4 _CoastColor;
            float4 _SelectedBorderColor;
            float _SelectedBrighten;
            float _BorderWidth;
        CBUFFER_END

        // Grey of flat ground in map_terrain.png (0.707 in the file), after sRGB -> linear.
        #define FLAT_SHADE 0.466

        #define KIND_WATER 0
        #define KIND_FOREIGN 1
        #define KIND_PROVINCE 2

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

        struct Cell
        {
            float id;
            float kind;
        };

        Cell CellAt(float2 uv)
        {
            float4 s = SAMPLE_TEXTURE2D(_IndexTex, sampler_point_clamp, uv);
            Cell c;
            c.id = round(s.r * 255) + round(s.g * 255) * 256;
            c.kind = round(s.b * 255);
            return c;
        }

        bool SameRegion(Cell a, Cell b)
        {
            return a.id == b.id && a.kind == b.kind;
        }

        bool IsSelected(Cell c)
        {
            return c.kind == KIND_PROVINCE && c.id == _SelectedId;
        }

        Varyings vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv;
            output.color = input.color;
            return output;
        }

        half4 frag(Varyings input) : SV_Target
        {
            float2 uv = input.uv;
            Cell cell = CellAt(uv);
            half3 terrain = SAMPLE_TEXTURE2D(_TerrainTex, sampler_linear_clamp, uv).rgb;

            // Look one screen pixel away in four directions, so lines keep the same width at any zoom.
            float2 offset = fwidth(uv) * _BorderWidth;
            Cell n[4];
            n[0] = CellAt(uv + float2(offset.x, 0));
            n[1] = CellAt(uv - float2(offset.x, 0));
            n[2] = CellAt(uv + float2(0, offset.y));
            n[3] = CellAt(uv - float2(0, offset.y));

            bool differs = false, nearWater = false, nearLand = false, nearSelected = false, realmEdge = false;
            [unroll] for (int i = 0; i < 4; i++)
            {
                differs = differs || !SameRegion(n[i], cell);
                nearWater = nearWater || n[i].kind == KIND_WATER;
                nearLand = nearLand || n[i].kind != KIND_WATER;
                nearSelected = nearSelected || (IsSelected(n[i]) && !SameRegion(n[i], cell));
                realmEdge = realmEdge || (n[i].kind != KIND_WATER && n[i].kind != cell.kind);
            }

            half3 color;
            if (cell.kind == KIND_WATER)
            {
                color = terrain;
                if (nearLand)
                    color = lerp(color, _CoastColor.rgb, _CoastColor.a);
            }
            else
            {
                half3 baseColor = _ForeignColor.rgb;
                if (cell.kind == KIND_PROVINCE)
                    baseColor = SAMPLE_TEXTURE2D(_PaletteTex, sampler_point_clamp, float2((cell.id + 0.5) / _PaletteSize, 0.5)).rgb;

                half relief = lerp(1.0, terrain.r / FLAT_SHADE, _ReliefStrength);
                color = baseColor * relief;

                bool selected = IsSelected(cell);
                if (selected)
                    color = lerp(color, half3(1, 1, 1), _SelectedBrighten);

                if (differs && (selected || nearSelected))
                    color = _SelectedBorderColor.rgb;
                else if (nearWater)
                    color = lerp(color, _CoastColor.rgb, _CoastColor.a);
                else if (realmEdge)
                    color = lerp(color, _StateBorderColor.rgb, _StateBorderColor.a);
                else if (differs)
                    color = lerp(color, _BorderColor.rgb, _BorderColor.a);
            }

            return half4(color, 1) * input.color;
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
