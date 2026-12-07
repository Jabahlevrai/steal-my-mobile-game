// ============================================================
//  JOUER UNE ANIMATION DEPUIS L'ÉDITEUR
// ------------------------------------------------------------
//  Menu BLANKSHOT > Animations > … : l'animation se déroule dans la
//  fenêtre Scene et dans la fenêtre Game, à sa vraie vitesse, SANS
//  lancer le jeu.
//
//  POURQUOI SANS LANCER LE JEU
//  Appuyer sur Play recharge la scène, démarre une partie, et il faut
//  arriver jusqu'au bon moment pour voir l'animation. Ici, un clic et
//  elle se joue. On peut la relancer dix fois de suite en changeant un
//  chiffre entre deux.
//
//  COMMENT ÇA MARCHE
//  Un geste est une fonction de l'instant (voir Geste.cs). Il suffit
//  donc de lui donner l'heure à chaque rafraîchissement de l'éditeur.
//  C'est le même mécanisme que les planches, sauf qu'au lieu de
//  photographier six instants, on les parcourt tous.
//
//  La scène retrouve toujours sa pose de repos en fin d'animation.
// ============================================================

using UnityEditor;
using UnityEngine;

public static class JouerAnimation
{
    private static Scenario enCours;
    private static Disposition scene;
    private static double derniereHeure;

    [MenuItem("BLANKSHOT/Animations/Je tire sur lui (réelle)", false, 100)]
    public static void JeViseLuiReelle() { Lancer(true, false, true); }

    [MenuItem("BLANKSHOT/Animations/Je tire sur lui (vide)", false, 101)]
    public static void JeViseLuiVide() { Lancer(true, false, false); }

    [MenuItem("BLANKSHOT/Animations/Je tire sur moi (réelle)", false, 102)]
    public static void JeMeViseReelle() { Lancer(true, true, true); }

    [MenuItem("BLANKSHOT/Animations/Je tire sur moi (vide)", false, 103)]
    public static void JeMeViseVide() { Lancer(true, true, false); }

    [MenuItem("BLANKSHOT/Animations/Je tire sur lui (réelle, HYPERCHARGÉE)", false, 104)]
    public static void JeViseLuiHyper() { Lancer(true, false, true, true); }

    [MenuItem("BLANKSHOT/Animations/Il tire sur moi (réelle)", false, 120)]
    public static void IlMeViseReelle() { Lancer(false, false, true); }

    [MenuItem("BLANKSHOT/Animations/Il tire sur moi (vide)", false, 121)]
    public static void IlMeViseVide() { Lancer(false, false, false); }

    [MenuItem("BLANKSHOT/Animations/Il tire sur lui (réelle)", false, 122)]
    public static void IlSeViseReelle() { Lancer(false, true, true); }

    [MenuItem("BLANKSHOT/Animations/Il tire sur lui (vide)", false, 123)]
    public static void IlSeViseVide() { Lancer(false, true, false); }

    [MenuItem("BLANKSHOT/Animations/Je bois le soda", false, 160)]
    public static void JeBois() { LancerSoda(true); }

    [MenuItem("BLANKSHOT/Animations/Il boit le soda", false, 161)]
    public static void IlBoit() { LancerSoda(false); }

    [MenuItem("BLANKSHOT/Animations/Loupe — je vois une RÉELLE", false, 166)]
    public static void LoupeMoiReelle() { LancerLoupe(true, true); }

    [MenuItem("BLANKSHOT/Animations/Loupe — je vois une VIDE", false, 167)]
    public static void LoupeMoiVide() { LancerLoupe(true, false); }

    [MenuItem("BLANKSHOT/Animations/Loupe — lui (je ne vois rien)", false, 168)]
    public static void LoupeLui() { LancerLoupe(false, true); }

    [MenuItem("BLANKSHOT/Animations/J'utilise l'inverseur", false, 164)]
    public static void JInverse() { LancerInverseur(true); }

    [MenuItem("BLANKSHOT/Animations/Il utilise l'inverseur", false, 165)]
    public static void IlInverse() { LancerInverseur(false); }

    [MenuItem("BLANKSHOT/Animations/Téléphone — je vois une RÉELLE", false, 172)]
    public static void TelMoiReelle() { LancerTelephone(true, true, false); }

    [MenuItem("BLANKSHOT/Animations/Téléphone — je vois une VIDE", false, 173)]
    public static void TelMoiVide() { LancerTelephone(true, false, false); }

    [MenuItem("BLANKSHOT/Animations/Téléphone — en panne (?)", false, 174)]
    public static void TelPanne() { LancerTelephone(true, false, true); }

    [MenuItem("BLANKSHOT/Animations/Téléphone — lui (je ne vois rien)", false, 175)]
    public static void TelLui() { LancerTelephone(false, true, false); }

    [MenuItem("BLANKSHOT/Animations/Il tire sur moi (réelle, HYPERCHARGÉE)", false, 124)]
    public static void IlMeViseHyper() { Lancer(false, false, true, true); }

    [MenuItem("BLANKSHOT/Animations/Je bois la potion (bouclier)", false, 178)]
    public static void JeBoisLaPotion() { LancerPotion(true); }

    [MenuItem("BLANKSHOT/Animations/Il boit la potion (bouclier)", false, 179)]
    public static void IlBoitLaPotion() { LancerPotion(false); }

    [MenuItem("BLANKSHOT/Animations/J'hypercharge le fusil", false, 176)]
    public static void JHypercharge() { LancerHypercharge(true); }

    [MenuItem("BLANKSHOT/Animations/Il hypercharge le fusil", false, 177)]
    public static void IlHypercharge() { LancerHypercharge(false); }

    [MenuItem("BLANKSHOT/Animations/Il est menotté", false, 170)]
    public static void IlEstMenotte() { LancerMenottes(false); }

    [MenuItem("BLANKSHOT/Animations/Il est menotté puis libéré", false, 171)]
    public static void IlEstLibere() { LancerMenottes(true); }

    [MenuItem("BLANKSHOT/Animations/Il encaisse un coup", false, 140)]
    public static void IlEncaisse() { LancerEncaisse(false); }

    [MenuItem("BLANKSHOT/Animations/Il encaisse une HYPERCHARGE", false, 141)]
    public static void IlEncaisseHyper() { LancerEncaisse(true); }

    [MenuItem("BLANKSHOT/Animations/Arrêter et tout remettre en place", false, 200)]
    public static void Arreter()
    {
        Detacher();
        if (scene != null) scene.Appliquer();

        // Le rideau est un état GLOBAL : une animation coupée en plein
        // noir laisserait l'écran éteint pour toujours.
        Rideau.Lever();

        scene = null;
        enCours = null;
    }

    // ------------------------------------------------------------

    private static void LancerLoupe(bool parLeJoueur, bool reelle)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, parLeJoueur, "Modele_loupe");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement de ce côté ne montre de loupe.");
            return;
        }

        scene = dispo;
        enCours = Animations.Regarder(new Animations.Loupe
        {
            loupe = modele,
            fusil = vue != null ? vue.fusil : null,
            parLeJoueur = parLeJoueur,
            reelle = reelle,
            mainQuiTient = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            poitrineAdverse = Poitrine(dispo),
            tete = dispo.tete,
        });

        Demarrer();
    }

    private static void LancerTelephone(bool parLeJoueur, bool reelle, bool enPanne)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, parLeJoueur, "Modele_phone");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement de ce côté ne montre de téléphone.");
            return;
        }

        scene = dispo;
        enCours = Animations.Telephoner(new Animations.Telephone
        {
            telephone = modele,
            parLeJoueur = parLeJoueur,
            reelle = reelle,
            enPanne = enPanne,

            //  Tiré au sort à chaque lancement, tant que la logique du
            //  jeu n'est pas branchée. En partie ce sera
            //  GameState.PhoneRevealPosition, qui va de 1 à 9.
            position = Random.Range(1, 10),

            mainQuiTient = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            poitrineAdverse = Poitrine(dispo),
            tete = dispo.tete,
        });

        Demarrer();
    }

    private static void LancerPotion(bool parLeJoueur)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, parLeJoueur, "Modele_shield");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement de ce côté ne montre de potion.");
            return;
        }

        scene = dispo;
        enCours = Animations.BoirePotion(new Animations.Potion
        {
            fiole = modele,
            parLeJoueur = parLeJoueur,
            mainGauche = parLeJoueur ? dispo.maMainGauche : dispo.mainGauche,
            mainDroite = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            tete = dispo.tete,
        });

        Demarrer();
    }

    private static void LancerHypercharge(bool parLeJoueur)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, parLeJoueur, "Modele_hypercharge");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement de ce côté ne montre d'hypercharge.");
            return;
        }

        scene = dispo;
        enCours = Animations.Hypercharger(new Animations.Hypercharge
        {
            pile = modele,
            fusil = vue != null ? vue.fusil : null,
            parLeJoueur = parLeJoueur,
            mainQuiTient = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            mainQuiPorte = parLeJoueur ? dispo.maMainGauche : dispo.mainGauche,
            poitrineAdverse = Poitrine(dispo),
        });

        Demarrer();
    }

    private static void LancerInverseur(bool parLeJoueur)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, parLeJoueur, "Modele_reverse");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement de ce côté ne montre d'inverseur.");
            return;
        }

        scene = dispo;
        enCours = Animations.Inverser(new Animations.Inverseur
        {
            inverseur = modele,
            parLeJoueur = parLeJoueur,
            // La droite tient, la gauche tourne.
            mainQuiTient = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            mainQuiTourne = parLeJoueur ? dispo.maMainGauche : dispo.mainGauche,
            poitrineAdverse = Poitrine(dispo),
        });

        Demarrer();
    }

    private static void LancerMenottes(bool avecLaLiberation)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var modele = TrouverModele(vue, false, "Modele_handcuffs");
        if (modele == null)
        {
            Debug.LogError("Aucun emplacement adverse ne montre de menottes.");
            return;
        }

        var m = new Animations.Menottes
        {
            menottes = modele,
            surLeJoueur = false,
            mainGauche = dispo.mainGauche,
            mainDroite = dispo.mainDroite,
            poitrineAdverse = Poitrine(dispo),
        };

        var g = dispo.mainGauche != null ? dispo.mainGauche.position : Vector3.zero;
        var d = dispo.mainDroite != null ? dispo.mainDroite.position : Vector3.zero;

        scene = dispo;
        enCours = avecLaLiberation
            ? Animations.Menotter(m).Attendre(0.60f).Puis(Animations.Liberer(m, g, d))
            : Animations.Menotter(m);

        Demarrer();
    }

    private static void LancerSoda(bool parLeJoueur)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        var canette = TrouverSoda(dispo, parLeJoueur);
        if (canette == null)
        {
            Debug.LogError("Aucun emplacement ne montre de soda. " +
                           "Coche « aperçu coloré » sur Disposition.");
            return;
        }

        scene = dispo;
        enCours = Animations.BoireSoda(new Animations.Soda
        {
            fusil = vue != null ? vue.fusil : null,
            canette = canette,
            parLeJoueur = parLeJoueur,
            mainGauche = parLeJoueur ? dispo.maMainGauche : dispo.mainGauche,
            mainDroite = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
            tete = dispo.tete,
        });

        Demarrer();
    }

    // Le premier modèle ALLUMÉ du bon côté de la table. On cherche
    // celui qu'on voit, pas n'importe lequel : chaque emplacement porte
    // les sept objets du jeu, six éteints.
    private static Transform TrouverModele(VueJeu vue, bool duJoueur, string nom)
    {
        if (vue == null) return null;

        var cases = duJoueur ? vue.mesCases : vue.sesCases;
        if (cases == null) return null;

        foreach (var slot in cases)
        {
            if (slot == null) continue;
            var m = slot.Find(nom);
            if (m != null && m.gameObject.activeInHierarchy) return m;
        }
        return null;
    }

    private static Transform TrouverSoda(Disposition dispo, bool duJoueur)
    {
        return TrouverModele(Object.FindFirstObjectByType<VueJeu>(), duJoueur, "Modele_soda");
    }

    private static void LancerEncaisse(bool hypercharge)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        scene = dispo;
        enCours = Animations.Encaisser(new Animations.Encaisse
        {
            tete = dispo.tete,
            buste = dispo.buste,
            chaise = dispo.chaise,
            mainGauche = dispo.mainGauche,
            mainDroite = dispo.mainDroite,
            hypercharge = hypercharge,
        });

        Demarrer();
    }

    private static void Lancer(bool parLeJoueur, bool surSoi, bool reelle,
                               bool hypercharge = false)
    {
        var dispo = Preparer();
        if (dispo == null) return;

        var vue = Object.FindFirstObjectByType<VueJeu>();
        if (vue == null || vue.fusil == null)
        {
            Debug.LogError("Le fusil n'est pas relié dans VueJeu.");
            return;
        }

        scene = dispo;
        enCours = Animations.Tir(new Animations.Coup
        {
            fusil = vue.fusil,
            parLeJoueur = parLeJoueur,
            surSoi = surSoi,
            reelle = reelle,
            hypercharge = hypercharge,
            poitrineAdverse = Poitrine(dispo),
            // Les mains DU TIREUR.
            mainGauche = parLeJoueur ? dispo.maMainGauche : dispo.mainGauche,
            mainDroite = parLeJoueur ? dispo.maMainDroite : dispo.mainDroite,
        });

        Demarrer();
    }

    // ------------------------------------------------------------
    //  La mise en place, commune à toutes les animations
    // ------------------------------------------------------------
    //  On repart TOUJOURS du repos. Sans ça, relancer une animation
    //  pendant qu'une autre tourne empilerait les deux, et les objets
    //  partiraient n'importe où.

    private static Disposition Preparer()
    {
        var dispo = Object.FindFirstObjectByType<Disposition>();
        if (dispo == null)
        {
            Debug.LogError("Ouvre d'abord la scène Partie.");
            return null;
        }

        Detacher();
        Rideau.Lever();
        dispo.PlacerCamera(Disposition.Vue.Principale);
        dispo.Appliquer();
        return dispo;
    }

    private static void Demarrer()
    {
        derniereHeure = EditorApplication.timeSinceStartup;
        EditorApplication.update += Avancer;
        Debug.Log("Animation lancée : " + enCours.Nom);
    }

    // La poitrine d'en face, mesurée sur le buste réel : c'est elle
    // qu'on vise, pas la tête.
    private static Vector3 Poitrine(Disposition dispo)
    {
        if (dispo.buste == null) return new Vector3(0f, 0.95f, 3f);

        var r = dispo.buste.GetComponent<Renderer>();
        if (r == null) return dispo.buste.position;

        return new Vector3(r.bounds.center.x, r.bounds.max.y - 0.42f, r.bounds.center.z);
    }

    private static void Avancer()
    {
        //  ON S'ARRÊTE DÈS QUE LE JEU DÉMARRE.
        //  EditorApplication.update continue de tourner en mode Play :
        //  la prévisualisation et la partie posaient alors l'arme
        //  chacune leur tour, à chaque image. Le fusil clignotait entre
        //  sa position couchée et sa position en joue, et ça ressemblait
        //  à un bug du jeu alors que c'était l'outil de test qui n'avait
        //  pas lâché prise.
        if (Application.isPlaying)
        {
            Detacher();
            Rideau.Lever();
            scene = null;
            enCours = null;
            return;
        }

        double maintenant = EditorApplication.timeSinceStartup;
        float ecoule = (float)(maintenant - derniereHeure);
        derniereHeure = maintenant;

        // Un à-coup de l'éditeur — une compilation, une fenêtre qu'on
        // déplace — peut donner un pas de plusieurs secondes. Sans ce
        // plafond, l'animation sauterait d'un bloc à la fin.
        ecoule = Mathf.Min(ecoule, 0.05f);

        if (enCours == null || !enCours.Avancer(ecoule))
        {
            //  ON LAISSE LA SCÈNE DANS SA POSE FINALE.
            //  Avant, la fin d'une animation remettait tout au repos —
            //  et les mains de l'adversaire menotté se dénouaient
            //  aussitôt, alors qu'elles doivent rester ainsi jusqu'à la
            //  libération. Une animation qui installe un ÉTAT doit
            //  pouvoir le laisser en place.
            //
            //  « Arrêter et tout remettre en place » sert à ça, et à
            //  ça seulement.
            Detacher();
            enCours = null;
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
            return;
        }

        // Les fenêtres de l'éditeur ne se rafraîchissent pas toutes
        // seules hors du mode jeu : il faut le leur demander. La fenêtre
        // Game a besoin d'une demande à part — sans elle, on voit les
        // objets bouger dans la vue Scene mais le rideau noir, qui est
        // de l'affichage, ne se redessine jamais.
        SceneView.RepaintAll();
        EditorApplication.QueuePlayerLoopUpdate();
        if (scene != null) EditorUtility.SetDirty(scene);
    }

    private static void Detacher()
    {
        EditorApplication.update -= Avancer;
    }
}
