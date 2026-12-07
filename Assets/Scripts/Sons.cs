// ============================================================
//  LA BANQUE DE SONS
// ------------------------------------------------------------
//  Un seul point d'entrée : `Sons.Jouer("02_tir_vide")`.
//
//  TROIS PRINCIPES, ET LE PREMIER COMMANDE TOUT LE RESTE.
//
//  1. UN SON MANQUANT NE CASSE RIEN.
//     Les fichiers arrivent un par un, au fil de ce que Jabah
//     trouve. Le code appelle donc TOUS les sons dès aujourd'hui,
//     y compris ceux qui n'existent pas encore : un fichier absent
//     ne produit rien, un avertissement une seule fois, et le jeu
//     continue. Poser les appels au fur et à mesure obligerait à
//     rouvrir vingt endroits du code vingt fois.
//
//  2. PAS UN OBJET CRÉÉ PAR SON.
//     `AudioSource.PlayClipAtPoint` fabrique un GameObject à chaque
//     coup et le détruit après. Sur un tir qui déclenche quatre sons,
//     c'est quatre allocations — et le ramasse-miettes d'Android se
//     réveille au pire moment, celui où l'on veut de la fluidité.
//     On garde donc une petite réserve de lecteurs qu'on réutilise.
//
//  3. EN DEUX DIMENSIONS.
//     Les sons du jeu sont ceux d'une table à un mètre de soi. Les
//     placer dans l'espace 3D les ferait varier avec la caméra, pour
//     un réalisme que personne ne demande et un risque réel de son
//     inaudible parce qu'il est né derrière l'objectif.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public static class Sons
{
    //  Assez pour le tir — détonation, pompe, douille, bourdonnement
    //  — plus ce qui traîne encore de l'action précédente.
    private const int LECTEURS = 8;

    private const string DOSSIER = "Sons/";

    private static GameObject porteur;
    private static AudioSource[] lecteurs;
    private static AudioSource ambiance;
    private static int prochain;

    private static readonly Dictionary<string, AudioClip> banque =
        new Dictionary<string, AudioClip>();

    //  Réglable depuis n'importe où — le jour où il y aura un menu.
    public static float Volume = 1f;

    // ------------------------------------------------------------
    //  Un son, une fois.
    // ------------------------------------------------------------
    public static void Jouer(string nom, float volume = 1f)
    {
        var clip = Clip(nom);
        if (clip == null) return;

        Assurer();

        //  À tour de rôle : le neuvième son coupe le premier, ce qui
        //  est exactement ce qu'on veut. Chercher un lecteur libre
        //  ferait taire le neuvième à la place, et c'est toujours le
        //  plus récent qui compte.
        var source = lecteurs[prochain];
        prochain = (prochain + 1) % LECTEURS;

        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * Volume;
        source.pitch = 1f;
        source.Play();
    }

    // ------------------------------------------------------------
    //  Un son, une fois, LÉGÈREMENT DIFFÉRENT à chaque fois.
    // ------------------------------------------------------------
    //  Le même fichier rejoué à l'identique quarante fois par partie
    //  finit par s'entendre comme un fichier. Un écart de hauteur de
    //  quelques pour cent suffit à le rendre vivant, et personne ne
    //  perçoit l'écart lui-même — seulement son absence.
    //
    //  À réserver aux sons répétitifs : le clic, la douille, la
    //  pompe. Un son unique par partie n'en a pas besoin.
    public static void Varier(string nom, float volume = 1f, float ecart = 0.06f)
    {
        var clip = Clip(nom);
        if (clip == null) return;

        Assurer();

        var source = lecteurs[prochain];
        prochain = (prochain + 1) % LECTEURS;

        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * Volume;
        source.pitch = 1f + Random.Range(-ecart, ecart);
        source.Play();
    }

    // ------------------------------------------------------------
    //  Un son ÉTIRÉ pour durer exactement le temps qu'on lui donne.
    // ------------------------------------------------------------
    //  Jouer plus ou moins vite change la hauteur en même temps que la
    //  durée. C'est un défaut sur une voix ou une mélodie ; ici c'est
    //  le contraire d'un défaut.
    //
    //  Le cas est celui de la flèche du sort : elle tourne 2,30 s et
    //  le cliquetis en dure 2,855. En le jouant 1,24 fois plus vite, il
    //  s'arrête PILE quand elle s'arrête — et comme ralentir un
    //  cliquetis baisse sa hauteur, le son décélère avec elle tout
    //  seul. On obtient gratuitement ce qu'il aurait fallu monter à la
    //  main.
    public static void Etirer(string nom, float secondes, float volume = 1f)
    {
        var clip = Clip(nom);
        if (clip == null || secondes <= 0.02f) return;

        Assurer();

        var source = lecteurs[prochain];
        prochain = (prochain + 1) % LECTEURS;

        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * Volume;

        //  Borné : au-delà d'un facteur quatre, ce n'est plus le même
        //  son, c'est un bourdon ou un couinement.
        source.pitch = Mathf.Clamp(clip.length / secondes, 0.25f, 4f);
        source.Play();
    }

    // ------------------------------------------------------------
    //  Le fond sonore de la pièce, en boucle.
    // ------------------------------------------------------------
    public static void Ambiance(string nom, float volume = 0.35f)
    {
        Assurer();

        if (string.IsNullOrEmpty(nom))
        {
            if (ambiance != null) ambiance.Stop();
            return;
        }

        var clip = Clip(nom);
        if (clip == null) return;

        if (ambiance.clip == clip && ambiance.isPlaying)
        {
            ambiance.volume = Mathf.Clamp01(volume) * Volume;
            return;
        }

        ambiance.clip = clip;
        ambiance.loop = true;
        ambiance.volume = Mathf.Clamp01(volume) * Volume;
        ambiance.Play();
    }

    // ------------------------------------------------------------

    private static AudioClip Clip(string nom)
    {
        if (string.IsNullOrEmpty(nom)) return null;

        AudioClip clip;
        if (banque.TryGetValue(nom, out clip)) return clip;

        //  Le résultat est retenu MÊME QUAND IL EST NUL : sans ça, un
        //  son absent relancerait une recherche disque à chaque fois
        //  qu'on l'appelle — et le clic de sélection, lui, s'appelle à
        //  chaque toucher.
        clip = Resources.Load<AudioClip>(DOSSIER + nom);
        banque[nom] = clip;

        if (clip == null)
            Debug.Log("Son pas encore fourni : " + nom + " (le jeu continue)");

        return clip;
    }

    private static void Assurer()
    {
        if (porteur != null && lecteurs != null) return;

        porteur = new GameObject("Sons");
        Object.DontDestroyOnLoad(porteur);
        porteur.hideFlags = HideFlags.HideAndDontSave;

        lecteurs = new AudioSource[LECTEURS];
        for (int i = 0; i < LECTEURS; i++)
        {
            var s = porteur.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // en deux dimensions, voir l'en-tête
            s.bypassReverbZones = true;
            lecteurs[i] = s;
        }

        ambiance = porteur.AddComponent<AudioSource>();
        ambiance.playOnAwake = false;
        ambiance.spatialBlend = 0f;
        ambiance.loop = true;
    }

    //  À appeler quand on recharge la scène : les clips restent en
    //  mémoire, mais les lecteurs appartenaient à l'ancien objet.
    public static void Oublier()
    {
        if (porteur != null) Object.Destroy(porteur);
        porteur = null;
        lecteurs = null;
        ambiance = null;
        prochain = 0;
    }
}
