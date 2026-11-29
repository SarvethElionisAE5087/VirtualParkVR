Shader "SerenityPeaks/MeadowBlend" {
 Properties {
 _BaseMap("Meadow",2D)="white"{} _LeafMap("Ground cover",2D)="white"{}
 _BankMap("River gravel",2D)="white"{} _BumpMap("Grass normal",2D)="bump"{}
 _BaseColor("Tint",Color)=(1,1,1,1) _BumpScale("Normal strength",Float)=0.4
 _Cutoff("Cutoff",Float)=0.5 _Cull("Cull",Float)=2
 }
 SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Pass { Name "ForwardLit" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 TEXTURE2D(_LeafMap); SAMPLER(sampler_LeafMap);
 TEXTURE2D(_BankMap); SAMPLER(sampler_BankMap);
 TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST; half4 _BaseColor; float _BumpScale;float _Cutoff;float _Cull;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 color:COLOR;half fog:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionCS=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
 half4 frag(V i):SV_Target {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float2 uv=i.world.xz*.42;
 half3 grass=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
 half3 cover=SAMPLE_TEXTURE2D(_LeafMap,sampler_LeafMap,uv*0.79+float2(.37,.19)).rgb;
 half3 bank=SAMPLE_TEXTURE2D(_BankMap,sampler_BankMap,uv*.7).rgb;
 half3 albedo=lerp(lerp(grass,cover,i.color.g*.40),bank,i.color.r)*_BaseColor.rgb;
 albedo*=lerp(.84,1.06,i.color.b);
 half3 n=normalize(i.normal);half3 tangent=normalize(float3(n.y,-n.x,0));half3 binormal=cross(n,tangent);
 half3 detail=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv),_BumpScale*(1-i.color.r));
 n=normalize(tangent*detail.x+binormal*detail.y+n*detail.z);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
 half3 light=SampleSH(n)+l.color*saturate(dot(n,l.direction))*l.shadowAttenuation*l.distanceAttenuation;
 return half4(MixFog(albedo*light,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
