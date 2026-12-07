// ============================================================
//  UN POCHOIR INVISIBLE
// ------------------------------------------------------------
//  Compagnon de Traversant.shader, et il n'a de sens qu'avec lui.
//
//  LE PROBLÈME. La cartouche révélée se dessine par-dessus tout,
//  puisqu'elle est cachée dans le fusil. Mais « tout » comprend
//  la loupe qu'on tient devant l'œil : on voyait la cartouche à
//  travers son manche, qui est en bois plein. On regardait donc
//  au travers d'un bâton.
//
//  LA SOLUTION. Les parties opaques de la loupe déposent une
//  marque invisible là où elles se trouvent à l'écran ; la
//  cartouche refuse de se dessiner sur cette marque. Elle
//  traverse le monde entier — sauf le manche.
//
//  Le verre, lui, ne pose aucune marque : c'est par lui qu'on
//  regarde, et on doit y voir la cartouche.
//
//  Cette passe ne peint rien (ColorMask 0). Elle ne sert qu'à
//  marquer, et son jumeau invisible se pose sur les pièces de la
//  loupe le temps de la révélation.
// ============================================================

Shader "Ultrashot/Masque"
{
    SubShader
    {
        Tags
        {
            // Après tout le décor, donc la profondeur est déjà écrite,
            // et avant la cartouche, qui est en Overlay (4000).
            "RenderType"     = "Transparent"
            "Queue"          = "Transparent+400"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Masque"
            Tags { "LightMode" = "UniversalForward" }

            ColorMask 0     // ne peint rien
            ZWrite Off      // ne bouche la vue de personne
            ZTest LEqual    // ne marque que là où la pièce se voit vraiment
            Cull Back

            Stencil
            {
                Ref 3
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Sommet(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Pixel() : SV_Target
            {
                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
