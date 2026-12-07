// ============================================================
//  BLANC PLAT — la matière du masque de silhouette
// ------------------------------------------------------------
//  Elle ne sert jamais à l'écran. On dessine l'objet désigné AVEC
//  elle, dans une image à part, pour obtenir sa silhouette : blanc
//  là où il est, transparent ailleurs.
//
//  ZTest Always et Cull Off : on veut l'ombre chinoise ENTIÈRE, y
//  compris les morceaux qui se cachent les uns les autres. Un fusil
//  est fait d'une vingtaine de pièces qui s'interpénètrent ; les
//  laisser se masquer entre elles percerait des trous dans une
//  silhouette qui n'en a pas.
//
//  ZWrite Off parce qu'il n'y a pas de tampon de profondeur du tout
//  dans l'image où l'on dessine — l'y écrire ne coûterait rien mais
//  ne voudrait rien dire.
// ============================================================

Shader "Ultrashot/BlancPlat"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            Blend One Zero

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct entree
            {
                float4 sommet : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct sortie
            {
                float4 place : SV_POSITION;
            };

            sortie vert(entree v)
            {
                sortie o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.place = UnityObjectToClipPos(v.sommet);
                return o;
            }

            fixed4 frag(sortie i) : SV_Target
            {
                return fixed4(1, 1, 1, 1);
            }
            ENDCG
        }
    }
}
