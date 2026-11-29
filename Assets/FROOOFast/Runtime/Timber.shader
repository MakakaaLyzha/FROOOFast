Shader "FROOOFast/Timber"
{
    Properties { [MainColor] _BaseColor("Timber",Color)=(0.7,0.45,0.22,1) _AlongX("Along X",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _AlongX;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float fog:TEXCOORD2;};
            Varyings Vert(Attributes v){Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 Frag(Varyings i):SV_Target {
                float3 p=i.positionWS;float across=lerp(p.x,p.z,_AlongX),along=lerp(p.z,p.x,_AlongX);float bend=sin(along*.14)*.5+sin(along*.51)*.13;
                float grain=sin(across*26+bend*9)*.025+sin(across*5+bend)*.035;
                float seam=pow(abs(sin((across+bend*.06)*.9)),75)*.055;
                half3 albedo=_BaseColor.rgb*(1+grain-seam);half3 n=normalize(i.normalWS);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));half shade=saturate(dot(n,sun.direction));half3 ambient=SampleSH(n);
                half3 view=GetWorldSpaceNormalizeViewDir(p);half spec=pow(saturate(dot(n,normalize(view+sun.direction))),80)*.35;
                half3 col=albedo*(ambient+sun.color*shade*sun.shadowAttenuation)+spec*sun.color*sun.shadowAttenuation;
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
