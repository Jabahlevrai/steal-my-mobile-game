// ============================================================
//  UNE MATIÈRE QUI SE VOIT À TRAVERS TOUT
// ------------------------------------------------------------
//  Pour la cartouche que la loupe révèle. Elle est VRAIMENT dans
//  le fusil, à l'endroit exact où elle est engagée — donc, sans
//  cette matière, elle est cachée par le boîtier de l'arme et on
//  ne voit rien du tout.
//
//  POURQUOI UN FICHIER À PART, ET PAS UN RÉGLAGE
//  Toutes les autres matières du jeu sont fabriquées par une
//  poignée de lignes dans Modeles.cs, sans jamais écrire de
//  shader. Ici c'est impossible : le test de profondeur — la
//  règle qui dit « ne dessine pas ce qui est derrière » — est
//  ÉCRIT EN DUR dans la matière standard d'URP (ZTest LEqual).
//  Aucun réglage ne l'ouvre. Il faut donc notre propre matière,
//  et c'est la seule du projet.
//
//  Les trois lignes qui comptent sont ZTest / ZWrite / Queue,
//  juste en dessous. Tout le reste n'est que le minimum vital
//  pour qu'une matière existe.
// ============================================================

Shader "Ultrashot/Traversant"
{
    Properties
    {
        _BaseColor ("Couleur", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType"     = "Transparent"
            "Queue"          = "Overlay"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Traversant"
            Tags { "LightMode" = "UniversalForward" }

            ZTest  Always   // dessine même si quelque chose est devant
            ZWrite Off      // et ne bouche pas la vue de ce qui suit
            Cull   Back
            Blend  SrcAlpha OneMinusSrcAlpha

            //  …sauf là où Masque.shader a laissé sa marque, c'est-à-dire
            //  derrière les parties pleines de la loupe. Voir ce fichier
            //  pour l'explication complète.
            Stencil
            {
                Ref 3
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END

            struct Entree
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
            };

            Sortie Sommet(Entree v)
            {
                Sortie o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            //  Un ombrage de pacotille, volontairement.
            //  La pièce ne reçoit pas la lumière de la scène : elle est
            //  hors du monde, elle flotte par-dessus. Mais rendue d'une
            //  seule couleur plate, une cartouche devient une tache et
            //  on ne lit plus sa forme. Ce faux éclairage fixe suffit à
            //  lui rendre son volume.
            half4 Pixel(Sortie i) : SV_Target
            {
                float3 versLaLampe = normalize(float3(0.35, 1.0, -0.55));
                float  jour = saturate(dot(normalize(i.normalWS), versLaLampe) * 0.45 + 0.64);
                return half4(_BaseColor.rgb * jour, _BaseColor.a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
