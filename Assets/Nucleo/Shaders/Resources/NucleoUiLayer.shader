// Nucleo — draws a cached UI layer (World/PixelUi.Cache.cs) back on the screen, inside OnGUI (Graphics.DrawTexture).
// The layer texture is sRGB like the screen; IMGUI's own texture path samples textures without the sRGB decode (the
// layer would come out one encode too light), so the texture goes through this pass, which returns the stored colour
// as it is: decoded on read, encoded again on write, the same 8-bit value. _Src/_Dst: One/Zero for the opaque stone
// (copied, no blending), SrcAlpha/OneMinusSrcAlpha for the panel's cut corners. _Alpha (1 = as stored) fades it: the
// game's logo (World/TitleLogo.cs) draws its sRGB layers through this pass too. Loaded from Resources. No keywords.
Shader "Hidden/Nucleo/UiLayer"
{
    Properties
    {
        _MainTex ("Layer", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst blend", Float) = 0
        _Alpha ("Alpha", Float) = 1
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
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv); c.a *= _Alpha; return c; }
            ENDCG
        }
    }
}
