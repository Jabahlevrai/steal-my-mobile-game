// ============================================================
//  LES RÉGLAGES D'IMPORT DES IMAGES D'INTERFACE
// ------------------------------------------------------------
//  Unity applique ses réglages par défaut à toute image qu'on dépose,
//  et ils sont mauvais pour de l'interface :
//
//   - la RÉPÉTITION au lieu du BORD FIXE. C'est le défaut le plus
//     vicieux : dans un découpage en neuf, le bord droit du panneau va
//     chercher le pixel du bord GAUCHE et on récupère un liseré brun
//     là où il ne devrait rien y avoir. Invisible sur un panneau
//     large, évident sur un petit.
//
//   - la COMPRESSION. Elle salit les dégradés doux du cœur et laisse
//     des franges autour de la transparence.
//
//   - les MIPMAPS, qui rendent floues des images dessinées à leur
//     taille exacte.
//
//  Les corriger à la main dans l'inspecteur marcherait — jusqu'au jour
//  où l'on ajoute une icône en oubliant de le faire. Écrits ici, ils
//  s'appliquent tout seuls à ce dossier, aujourd'hui et plus tard.
// ============================================================

using UnityEngine;
using UnityEditor;

public class ReglagesInterface : AssetPostprocessor
{
    private const string DOSSIER = "Assets/Resources/Interface/";

    //  Les planches de visage prennent EXACTEMENT les mêmes réglages.
    //  Le bord fixe compte encore plus ici : les vignettes sont côte à
    //  côte, et une texture qui se répète irait chercher la dernière
    //  image en dessinant la première.
    private const string VISAGES = "Assets/Resources/Visages/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(DOSSIER) && !assetPath.StartsWith(VISAGES)) return;

        var t = (TextureImporter)assetImporter;

        //  Chargée comme une simple image et non comme un « sprite » :
        //  c'est `GUI.DrawTexture` qui la dessine, et il veut une
        //  Texture2D.
        t.textureType = TextureImporterType.Default;

        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.npotScale = TextureImporterNPOTScale.None;

        //  Sans compression. Ces images pèsent quelques dizaines de
        //  kilo-octets en tout : économiser dessus reviendrait à salir
        //  la seule chose que le joueur regarde en permanence.
        t.textureCompression = TextureImporterCompression.Uncompressed;

        var android = t.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.RGBA32;
        android.textureCompression = TextureImporterCompression.Uncompressed;
        t.SetPlatformTextureSettings(android);
    }
}
