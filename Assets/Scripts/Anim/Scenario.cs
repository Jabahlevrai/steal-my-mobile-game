// ============================================================
//  UN SCÉNARIO
// ------------------------------------------------------------
//  Une suite de gestes joués l'un après l'autre.
//
//  C'est ce qui manquait pour animer quoi que ce soit. Aujourd'hui
//  VueJeu demande une action aux règles et affiche le résultat
//  aussitôt. Avec des animations il faut l'inverse : les règles
//  produisent un enchaînement, l'affichage le joue morceau par
//  morceau, chacun attendant la fin du précédent.
//
//  Sans ça, le coup de feu part pendant que le fusil pivote encore.
//
//  POURQUOI DES FABRIQUES DE GESTES ET PAS DES GESTES
//  Un geste retient d'où il part. Si on le construit à l'avance, il
//  retient la position d'AVANT le geste précédent, et l'objet saute.
//  On garde donc une recette, et on ne la déroule qu'au moment de la
//  jouer, quand la position de départ est enfin la bonne.
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

public class Scenario
{
    private readonly List<Func<Geste>> recettes = new List<Func<Geste>>();

    private int rang = -1;          // quel geste est en cours
    private Geste courant;
    private float ecoule;

    public string Nom { get; private set; }
    public bool Fini { get { return rang >= recettes.Count; } }

    public Scenario(string nom)
    {
        Nom = nom;
    }

    public Scenario Puis(Func<Geste> recette)
    {
        recettes.Add(recette);
        return this;
    }

    // Enchaîne un scénario entier derrière celui-ci. Sert à composer :
    // « il est menotté, PUIS on le libère » sans réécrire ni l'un ni
    // l'autre.
    public Scenario Puis(Scenario autre)
    {
        if (autre != null) recettes.AddRange(autre.recettes);
        return this;
    }

    // Un temps mort : rien ne bouge, mais on laisse respirer. C'est ce
    // qui fait le suspense avant un tir.
    public Scenario Attendre(float secondes)
    {
        return Puis(() => new Geste("attente", secondes, null));
    }

    // Fait avancer le scénario. Renvoie faux quand tout est joué.
    //
    // La boucle est un « tant que » et non un « si » : avec un geste
    // très court et une image lente, plusieurs gestes peuvent tomber
    // dans la même image. Traiter le premier seulement les ferait
    // défiler une image sur deux.
    public bool Avancer(float secondes)
    {
        if (Fini) return false;

        if (rang < 0) Commencer(0);
        ecoule += secondes;

        while (courant != null && ecoule >= courant.duree)
        {
            // On pose TOUJOURS la fin du geste avant de passer au
            // suivant. Sans ça, un geste court sauté entre deux images
            // laisse son objet à mi-chemin pour toujours.
            courant.A(1f);
            ecoule -= courant.duree;
            Commencer(rang + 1);
        }

        if (courant != null) courant.A(ecoule / courant.duree);
        return !Fini;
    }

    // Saute directement à un instant donné du scénario entier. Sert au
    // contrôle depuis l'éditeur : on demande « à quoi ça ressemble à
    // 0,8 seconde ? » et on photographie.
    public void PoserA(float instant)
    {
        Reprendre();

        float reste = Mathf.Max(0f, instant);
        for (int i = 0; i < recettes.Count; i++)
        {
            Commencer(i);
            if (courant == null) continue;

            if (reste >= courant.duree)
            {
                courant.A(1f);
                reste -= courant.duree;
            }
            else
            {
                courant.A(reste / courant.duree);
                return;
            }
        }
    }

    public float DureeTotale()
    {
        Reprendre();

        float total = 0f;
        for (int i = 0; i < recettes.Count; i++)
        {
            var g = recettes[i]();
            if (g != null) total += g.duree;
        }
        return total;
    }

    private void Reprendre()
    {
        rang = -1;
        courant = null;
        ecoule = 0f;
    }

    private void Commencer(int nouveau)
    {
        rang = nouveau;
        courant = rang < recettes.Count ? recettes[rang]() : null;
    }
}
