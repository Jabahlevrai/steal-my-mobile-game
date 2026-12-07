// ============================================================
//  LE RIDEAU NOIR
// ------------------------------------------------------------
//  Quand une cartouche réelle part sur MOI, l'écran tombe au noir
//  d'un coup, y reste deux secondes, puis revient en fondu.
//
//  Le compte des deux secondes n'est PAS ici : il est réparti sur les
//  gestes de Tir, qui se déroulent sous le noir. C'est pour ça qu'il
//  a pu dériver jusqu'à 4,84 s sans que rien ne le signale — chaque
//  geste allongé rallongeait le noir. Voir le commentaire de `Tir`,
//  qui porte l'addition complète.
//
//  POURQUOI PAS UN OBJET NOIR DEVANT LA CAMÉRA
//  C'est la solution évidente : un panneau noir transparent collé à
//  l'objectif. Mais il faudrait une matière transparente réglée à la
//  main — et dans ce projet, chaque fois que j'ai quitté la matière
//  ordinaire, le rendu est parti de travers : une flamme magenta, un
//  cône noir. Le noir de l'écran est une affaire d'AFFICHAGE, pas de
//  scène.
//
//  Il vit donc ici, dans un simple nombre, et deux endroits savent le
//  dessiner : le jeu, et l'outil de planches. Ça garantit que je peux
//  VOIR le fondu sans lancer le jeu, comme tout le reste.
//
//  ATTENTION : c'est un état global. Une animation interrompue en
//  plein noir laisserait l'écran noir pour toujours. Tout ce qui
//  arrête une animation doit appeler Lever().
// ============================================================

using UnityEngine;

public static class Rideau
{
    // 0 = on voit tout, 1 = noir complet.
    public static float Noirceur;

    //  CE QUI S'ÉCRIT DANS LE NOIR.
    //  Le rideau est dessiné APRÈS toute l'interface — c'est tout son
    //  intérêt. Un message posé par la vue passerait donc dessous et
    //  resterait invisible. Il vit ici, avec ce qui le recouvre.
    public static string Mot;

    //  L'opacité du mot, réglée à part : il apparaît et s'efface au
    //  lieu de surgir. Un texte qui paraît d'un coup sur du noir a l'air
    //  d'un message d'erreur.
    public static float Voile = 1f;

    public static void Lever()
    {
        Noirceur = 0f;
        Mot = null;
        Voile = 1f;
    }

    // ------------------------------------------------------------
    //  L'affichage en jeu
    // ------------------------------------------------------------
    //  Appelé À LA FIN de OnGUI, pour passer par-dessus tout le reste.

    private static Texture2D carre;

    private static GUIStyle plume;

    public static void Dessiner()
    {
        if (Noirceur <= 0.001f) return;

        if (carre == null)
        {
            carre = new Texture2D(1, 1);
            carre.SetPixel(0, 0, Color.white);
            carre.Apply();
            carre.hideFlags = HideFlags.HideAndDontSave;
        }

        var avant = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(Noirceur));

        // En coordonnées d'écran BRUTES : le reste de l'interface est
        // dessiné à travers une mise à l'échelle, mais le rideau doit
        // couvrir l'écran physique entier, quelle que soit celle-ci.
        var matrice = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), carre);
        GUI.color = avant;

        // Le mot, s'il y en a un, et seulement quand le noir est plein :
        // à moitié effacé sur le décor, il ne serait plus qu'une salissure.
        if (!string.IsNullOrEmpty(Mot) && Noirceur > 0.98f)
        {
            if (plume == null) plume = new GUIStyle(GUI.skin.label);
            plume.alignment = TextAnchor.MiddleCenter;
            plume.fontSize = Mathf.RoundToInt(Screen.height * 0.045f);
            plume.normal.textColor = new Color(0.86f, 0.84f, 0.80f,
                                                Mathf.Clamp01(Voile));

            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), Mot, plume);
        }

        GUI.matrix = matrice;
    }
}
