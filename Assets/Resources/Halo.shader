// ============================================================
//  LE HALO — dilater la silhouette, puis lui retirer son intérieur
// ------------------------------------------------------------
//  Ce qui reste est un liseré lumineux qui épouse la vraie forme de
//  l'objet, et NON un rectangle.
//
//  POURQUOI CETTE MÉTHODE ET PAS UNE AUTRE.
//
//  La façon classique — regrossir le modèle et n'en garder que les
//  faces arrière — a été essayée sur ce projet et abandonnée : elle
//  trace un trait autour de CHAQUE morceau. Sur un fusil fait d'une
//  vingtaine de primitives qui s'interpénètrent, on obtenait un
//  gribouillis de lignes blanches à l'intérieur de l'arme.
//
//  Ici, la silhouette est prise d'un seul bloc, à plat, dans une
//  image. C'est une UNION : les morceaux intérieurs n'existent déjà
//  plus quand on dilate. Le problème n'est pas résolu, il ne peut
//  plus se poser.
//
//  LE MAXIMUM ET NON LA MOYENNE. Une moyenne des voisins donne un
//  flou : le liseré s'épaissit là où l'objet est large et s'efface
//  sur les pointes. Le maximum donne une distance constante au bord,
//  ce que l'œil lit comme un contour et non comme une lueur sale.
//
//  Trois anneaux de poids décroissant : le premier fait le trait net,
//  les deux autres l'étalent en lueur. C'est ce qui donne le
//  « modéré » demandé — ni un trait dur, ni un nuage.
// ============================================================

Shader "Ultrashot/Halo"
{
    Properties
    {
        _MainTex ("Masque de silhouette", 2D) = "black" {}
        _Epaisseur ("Épaisseur en pixels", Float) = 6
        _Force ("Force", Float) = 0.85
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Epaisseur;
            float _Force;

            #define DIRECTIONS 12
            #define ANNEAUX     3

            fixed4 frag(v2f_img i) : SV_Target
            {
                float dedans = tex2D(_MainTex, i.uv).a;

                float halo = 0;

                [unroll]
                for (int a = 1; a <= ANNEAUX; a++)
                {
                    //  Le premier anneau pèse plein, les suivants
                    //  s'éteignent : c'est ce dégradé qui fait la
                    //  lueur plutôt qu'un trait découpé.
                    float poids = 1.0 - (a - 1) / (float)ANNEAUX;
                    float rayon = _Epaisseur * a / (float)ANNEAUX;

                    float bord = 0;
                    [unroll]
                    for (int k = 0; k < DIRECTIONS; k++)
                    {
                        float angle = 6.2831853 * k / DIRECTIONS;
                        float2 pas = float2(cos(angle), sin(angle))
                                   * rayon * _MainTex_TexelSize.xy;
                        bord = max(bord, tex2D(_MainTex, i.uv + pas).a);
                    }

                    halo = max(halo, bord * poids);
                }

                //  On retire l'intérieur : sans cette soustraction,
                //  l'objet désigné serait recouvert d'un aplat blanc
                //  au lieu d'être cerné.
                float force = saturate(halo - dedans) * _Force;

                return fixed4(1, 1, 1, force);
            }
            ENDCG
        }
    }
}
