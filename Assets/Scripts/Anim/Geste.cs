// ============================================================
//  UN GESTE
// ------------------------------------------------------------
//  Une durée, et une façon de placer les objets à un instant donné
//  de cette durée.
//
//  POURQUOI CE N'EST PAS UNE COROUTINE
//  Une coroutine avance toute seule avec le temps qui passe. On ne
//  peut pas lui demander « montre-moi à quoi tu ressembles à
//  mi-parcours » : il faut la lancer et attendre.
//
//  Ici un geste est une FONCTION de l'instant : on lui donne un
//  nombre entre 0 et 1, il place les objets. On peut donc l'arrêter
//  n'importe où, revenir en arrière, et surtout LE PHOTOGRAPHIER
//  DEPUIS L'ÉDITEUR, Unity fermé.
//
//  C'est la seule façon pour moi de voir une animation sans demander
//  à Jabah de lancer le jeu et de filmer son téléphone. Le même
//  principe que les captures de scène : mesurer et regarder plutôt
//  que supposer.
// ============================================================

using System;
using UnityEngine;

public class Geste
{
    public readonly string nom;
    public readonly float duree;

    // Reçoit l'avancement du geste, de 0 (pas commencé) à 1 (fini).
    private readonly Action<float> placer;

    public Geste(string nom, float duree, Action<float> placer)
    {
        this.nom = nom;
        this.duree = Mathf.Max(0.0001f, duree);
        this.placer = placer;
    }

    // Place les objets à cet avancement. Toujours borné : un geste
    // appelé à 1,3 doit poser sa position finale, pas extrapoler au
    // delà et envoyer le fusil dans le mur.
    public void A(float avancement)
    {
        if (placer != null) placer(Mathf.Clamp01(avancement));
    }
}

// ------------------------------------------------------------
//  LES COURBES
// ------------------------------------------------------------
//  Un mouvement à vitesse constante paraît mécanique : c'est le
//  premier réflexe qui trahit une animation faite à la va-vite. Un
//  geste réel démarre doucement, accélère, freine.
//
//  Ces quatre courbes suffisent à tout ce qu'on a prévu.

public static class Courbes
{
    // Démarre doucement, finit doucement. Le passe-partout.
    public static float Doux(float t)
    {
        return t * t * (3f - 2f * t);
    }

    // Part vite, freine. Pour ce qui arrive et se pose : le fusil qui
    // tombe du ciel, un objet qui rejoint son emplacement.
    public static float Sortie(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    // Part lentement, accélère. Pour ce qui s'élance : le recul du
    // tir, un objet qu'on lâche.
    public static float Entree(float t)
    {
        return t * t * t;
    }

    // Dépasse la cible puis revient. C'est ce qui donne du poids —
    // sans lui, un objet qui se pose a l'air de se garer.
    public static float Depassement(float t)
    {
        const float force = 1.70158f;
        float u = t - 1f;
        return u * u * ((force + 1f) * u + force) + 1f;
    }

    // Va jusqu'au bout puis revient au départ. Pour les allers-retours
    // d'une seule pièce : la pompe qu'on tire et qu'on repousse.
    public static float AllerRetour(float t)
    {
        return Doux(t < 0.5f ? t * 2f : (1f - t) * 2f);
    }
}
