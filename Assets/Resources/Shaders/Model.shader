// v0.32: the look for the CellCog models. Matte (no plastic shine), and drawn from both sides so holes and
// flipped faces in the generated meshes don't show as gaps. ModelFade.shader is the see-through version (Art.FadeMat).
Shader "SurvivalCraft/Model"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Lift ("Shadow lift", Range(0,0.5)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Soft addshadow fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Lift;
        struct Input { float2 uv_MainTex; float facing : VFACE; };

        // soft wrap-around light: the dark side isn't pitch black, like the painted look of the concept art
        half4 LightingSoft(SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = saturate((dot(s.Normal, lightDir) + _Lift) / (1 + _Lift));
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (d * atten);
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            o.Normal = float3(0, 0, IN.facing > 0 ? 1 : -1);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
