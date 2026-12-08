// Nucleo — draws a cached UI layer (World/PixelUi.Cache.cs) back on the screen, inside OnGUI (Graphics.DrawTexture).
// The layer texture is sRGB like the screen; IMGUI's own texture path samples textures without the sRGB decode (the
// layer would come out one encode too light), so the texture goes through this pass, which returns the stored colour
// as it is: decoded on read, encoded again on write, the same 8-bit value. _Src/_Dst: One/Zero for the opaque stone
// (copied, no blending), SrcAlpha/OneMinusSrcAlpha for the panel's cut corners. _Alpha (1 = as stored) fades it: the
// game's logo (World/TitleLogo.cs) draws its sRGB layers through this pass too. _Encode (0 = off) applies the
// linear->sRGB encode in the shader, for a screen that does not encode on write (a Windows PC: PixelUi.Gamma.cs measures
// it at startup and sets it). Loaded from Resources. No keywords.
Shader "Hidden/Nucleo/UiLayer"
{
    Properties
    {
        _MainTex ("Layer", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst blend", Float) = 0
        _Alpha ("Alpha", Float) = 1
        _Encode ("Encode to sRGB", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Overlay" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend [_Src] [_Dst]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Alpha;
            float _Encode;
            // exact sRGB transfer (IEC 61966-2-1), per channel
            float3 ToSrgb(float3 c)
            {
                c = saturate(c);
                float3 lo = c * 12.92;
                float3 hi = 1.055 * pow(c, 1.0 / 2.4) - 0.055;
                return lerp(hi, lo, step(c, 0.0031308));
            }
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                c.a *= _Alpha;
                if (_Encode > 0.5) c.rgb = ToSrgb(c.rgb);
                return c;
            }
            ENDCG
        }
    }
}
