// ============================================================
//  LE CONTOUR LUMINEUX DE L'OBJET DÉSIGNÉ
// ------------------------------------------------------------
//  Trois cadres se sont succédé à cet endroit, et les deux premiers
//  ont échoué pour des raisons qui valent d'être écrites :
//
//   1. LE MODÈLE REGROSSI (« inverted hull »). On redessine l'objet
//      un peu plus gros, en blanc, faces retournées. Ça marche sur un
//      objet d'un seul tenant. Nos modèles sont faits de vingt
//      primitives qui s'interpénètrent : chacune recevait son propre
//      contour, et l'arme se retrouvait griffonnée de traits blancs
//      à l'intérieur.
//
//   2. LE RECTANGLE À L'ÉCRAN. Impossible à masquer, lisible partout,
//      et c'est tout : un fusil couché en diagonale se retrouvait dans
//      une grande boîte vide, qui désignait surtout du bois de table.
//
//   3. CELUI-CI. On dessine la silhouette de l'objet, à plat, dans une
//      image à part. On la dilate de quelques pixels, on lui retire
//      son propre intérieur : reste un liseré qui épouse la forme
//      réelle.
//
//  LA DIFFÉRENCE DE FOND avec la première méthode : la silhouette est
//  une UNION prise d'un seul bloc. Les morceaux intérieurs n'existent
//  déjà plus au moment où l'on dilate. Le défaut n'est pas corrigé,
//  il ne peut plus se produire.
//
//  RIEN N'EST MODIFIÉ SUR L'OBJET — ni sa couche, ni ses matières, ni
//  ses composants. Ce projet a été mordu trois fois par des
//  changements « qu'on remettra après » et qui ne se remettaient pas.
//  On lit ses formes, on les dessine ailleurs, on ne le touche pas.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ContourLumineux
{
    //  Le masque est rendu en demi-résolution. Un contour est une tache
    //  floue de quelques pixels : le calculer en pleine résolution
    //  coûterait quatre fois plus cher pour une différence que
    //  personne ne peut voir.
    private const int DIVISEUR = 2;

    //  En pixels du masque, donc en pixels d'écran divisés par DIVISEUR.
    //  Assez épais pour se voir sur un téléphone à 460 points par pouce,
    //  assez fin pour rester un contour.
    private const float EPAISSEUR = 5.5f;
    private const float FORCE = 0.85f;

    private RenderTexture masque, halo;
    private Material matBlanc, matHalo;
    private CommandBuffer commandes;

    private readonly List<Renderer> pieces = new List<Renderer>();
    private Transform derniereCible;
    private int derniereLargeur, derniereHauteur;

    //  L'image à poser sur l'écran, ou null s'il n'y a rien à cerner.
    public Texture Image { get; private set; }

    // ------------------------------------------------------------
    //  À appeler une fois par image, tant qu'un objet est désigné.
    // ------------------------------------------------------------
    public void Preparer(Transform cible, Camera cam)
    {
        Image = null;
        if (cible == null || cam == null) return;
        if (!Outils()) return;

        AssurerLesImages(cam);
        if (masque == null || halo == null) return;

        //  Les formes ne sont relevées que lorsque la cible change :
        //  `GetComponentsInChildren` parcourt tout l'arbre et alloue, et
        //  le faire à chaque image pour un objet qui ne bouge pas serait
        //  du gaspillage pur.
        if (cible != derniereCible)
        {
            derniereCible = cible;
            RelierLesFormes(cible);
        }
        if (pieces.Count == 0) return;

        DessinerLeMasque(cam);
        Graphics.Blit(masque, halo, matHalo);

        Image = halo;
    }

    //  Quand plus rien n'est désigné. Sans ça, la prochaine cible
    //  identique à la précédente ne relèverait pas ses formes.
    public void Oublier()
    {
        Image = null;
        derniereCible = null;
        pieces.Clear();
    }

    // ------------------------------------------------------------

    private bool Outils()
    {
        if (matBlanc == null)
        {
            var sh = Nuanceur("BlancPlat");
            if (sh == null) return false;
            matBlanc = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        if (matHalo == null)
        {
            var sh = Nuanceur("Halo");
            if (sh == null) return false;
            matHalo = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            matHalo.SetFloat("_Epaisseur", EPAISSEUR);
            matHalo.SetFloat("_Force", FORCE);
        }

        if (commandes == null) commandes = new CommandBuffer { name = "Contour lumineux" };
        return true;
    }

    //  Depuis `Resources` d'abord : `Shader.Find` trouve tout dans
    //  l'éditeur et rien dans un APK, faute de matériau qui référence
    //  ces nuanceurs. La leçon a déjà coûté une révélation de loupe
    //  invisible sur téléphone.
    private static Shader Nuanceur(string nom)
    {
        var sh = Resources.Load<Shader>(nom);
        if (sh == null) sh = Shader.Find("Ultrashot/" + nom);
        if (sh == null) Debug.LogWarning("Contour : nuanceur introuvable — " + nom);
        return sh;
    }

    //  DIMENSIONNÉ SUR LA CAMÉRA, PAS SUR `Screen`.
    //
    //  Les deux se valent quand la caméra dessine à l'écran, et c'est
    //  le cas en jeu. Mais `pixelWidth` est la vraie source : elle
    //  suit le rectangle d'affichage de la caméra et l'image dans
    //  laquelle elle dessine, ce que `Screen` ignore.
    //
    //  Ça rend aussi le contrôle en tête possible : sans fenêtre,
    //  `Screen` répond 640×480 et le fusil tenait sur trente pixels —
    //  de quoi conclure n'importe quoi sur la finesse du contour.
    private void AssurerLesImages(Camera cam)
    {
        int l = Mathf.Max(2, cam.pixelWidth / DIVISEUR);
        int h = Mathf.Max(2, cam.pixelHeight / DIVISEUR);

        if (masque != null && l == derniereLargeur && h == derniereHauteur) return;

        Liberer();
        derniereLargeur = l; derniereHauteur = h;

        //  Sans profondeur : on ne teste rien, on peint une ombre
        //  chinoise. Bilinéaire et bornée aux bords, sinon le halo
        //  d'un objet collé au bord irait ressortir de l'autre côté.
        masque = new RenderTexture(l, h, 0, RenderTextureFormat.ARGB32)
        {
            name = "MasqueContour",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        halo = new RenderTexture(l, h, 0, RenderTextureFormat.ARGB32)
        {
            name = "HaloContour",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        masque.Create();
        halo.Create();
    }

    private void RelierLesFormes(Transform cible)
    {
        pieces.Clear();
        foreach (var r in cible.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled) continue;

            //  UNE DOUILLE EN VOL N'EST PAS L'ARME. Elle reste fille du
            //  fusil une fois éjectée — c'est voulu, elle n'a nulle part
            //  ailleurs où vivre — mais elle s'en éloigne d'un demi-
            //  mètre. Comptée dans la silhouette, elle ferait baver le
            //  contour jusqu'à elle, exactement comme elle étirait
            //  l'ancien rectangle.
            if (r.GetComponentInParent<DouilleEjectable>() != null) continue;

            pieces.Add(r);
        }
    }

    private void DessinerLeMasque(Camera cam)
    {
        commandes.Clear();
        commandes.SetRenderTarget(masque);
        commandes.ClearRenderTarget(false, true, Color.clear);

        //  `false`, ET C'EST MESURÉ, PAS DEVINÉ.
        //
        //  J'avais mis `true` — « on dessine dans une image, donc on
        //  applique le retournement ». C'est ce que dit la
        //  documentation, et c'est faux ici : `Graphics.ExecuteCommandBuffer`
        //  pose la cible lui-même et Unity n'ajoute pas sa compensation
        //  habituelle. Le retournement s'appliquait donc UNE FOIS DE
        //  TROP, et le contour du fusil flottait sur le buste de
        //  l'adversaire, à l'exact symétrique du milieu de l'écran.
        //
        //  Le contrôle TraceContour l'a établi en comparant deux
        //  nombres plutôt qu'en regardant une image :
        //
        //      l'arme, projetée : y 0,242 → 0,515
        //      le halo, allumé  : y 0,478 → 0,763
        //      si retourné      : y 0,485 → 0,758   ← celui-ci
        //
        //  L'écart de 0,007 était l'épaisseur de la lueur qui déborde.
        //  Une image composée n'aurait rien prouvé : mon propre montage
        //  pouvait la retourner aussi.
        //
        //  À REVÉRIFIER SUR LE TÉLÉPHONE. Le sens de lecture des images
        //  de rendu diffère entre Direct3D et Vulkan ; le contrôle se
        //  relance en une commande, et ses deux nombres tranchent.
        commandes.SetViewProjectionMatrices(
            cam.worldToCameraMatrix,
            GL.GetGPUProjectionMatrix(cam.projectionMatrix, false));

        for (int i = 0; i < pieces.Count; i++)
        {
            var r = pieces[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

            var f = r.GetComponent<MeshFilter>();
            int sous = f != null && f.sharedMesh != null ? f.sharedMesh.subMeshCount : 1;
            for (int k = 0; k < sous; k++)
                commandes.DrawRenderer(r, matBlanc, k, 0);
        }

        //  Exécutée sur-le-champ : on est appelé après les animations et
        //  avant que l'interface ne se dessine, donc les positions sont
        //  déjà les bonnes pour cette image.
        Graphics.ExecuteCommandBuffer(commandes);
    }

    public void Liberer()
    {
        if (masque != null) { masque.Release(); Object.DestroyImmediate(masque); masque = null; }
        if (halo != null) { halo.Release(); Object.DestroyImmediate(halo); halo = null; }
        Image = null;
    }
}
