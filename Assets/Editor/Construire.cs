// ============================================================
//  CONSTRUIRE L'APPLICATION POUR LE TÉLÉPHONE
// ------------------------------------------------------------
//  Fabrique un .apk qu'on installe directement par le câble.
//
//  Deux versions, et la différence compte :
//
//   - « Test » : version de développement. Elle garde les noms
//     des méthodes et les numéros de ligne, donc le journal du
//     téléphone dit EXACTEMENT où ça casse. C'est celle qu'on
//     installe tant qu'on cherche.
//
//   - « Sortie » : version normale. Plus petite, plus rapide,
//     mais quand elle plante elle ne dit rien d'utile.
//
//  Toujours commencer par la première. Une erreur muette sur un
//  téléphone coûte une demi-journée ; le même plantage avec un
//  numéro de ligne coûte deux minutes.
// ============================================================

using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

public static class Construire
{
    private const string DOSSIER = "Builds";

    [MenuItem("BLANKSHOT/Construire pour téléphone (test)")]
    public static void Test() { Fabriquer(true); }

    [MenuItem("BLANKSHOT/Construire pour téléphone (sortie)")]
    public static void Sortie() { Fabriquer(false); }

    //  Appelées depuis la ligne de commande.
    public static void TestEnLigneDeCommande() { Fabriquer(true); }
    public static void SortieEnLigneDeCommande() { Fabriquer(false); }

    private static void Fabriquer(bool developpement)
    {
        //  Les scènes viennent des réglages du projet et non d'une
        //  liste écrite ici : sinon le jour où on en ajoute une, la
        //  version téléphone garderait l'ancienne sans le dire.
        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled) scenes.Add(s.path);

        if (scenes.Count == 0)
        {
            UnityEngine.Debug.LogError("CONSTRUCTION : aucune scène activée dans les réglages.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        Directory.CreateDirectory(DOSSIER);

        //  Un fichier .apk, pas un .aab : le .aab ne s'installe pas
        //  par le câble, il ne sert qu'à déposer sur le magasin.
        EditorUserBuildSettings.buildAppBundle = false;

        string nom = developpement ? "Ultrashot-test.apk" : "Ultrashot.apk";
        string chemin = Path.Combine(DOSSIER, nom);

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = chemin,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = developpement
                ? (BuildOptions.Development | BuildOptions.AllowDebugging)
                : BuildOptions.None,
        };

        UnityEngine.Debug.Log("CONSTRUCTION : " + (developpement ? "test" : "sortie")
                              + " — " + scenes.Count + " scène(s) → " + chemin);

        var chrono = Stopwatch.StartNew();
        BuildReport rapport = BuildPipeline.BuildPlayer(options);
        chrono.Stop();

        var bilan = rapport.summary;
        int minutes = (int)chrono.Elapsed.TotalMinutes;
        int secondes = chrono.Elapsed.Seconds;

        if (bilan.result == BuildResult.Succeeded)
        {
            //  La taille en mégaoctets : c'est ce qu'on regarde en
            //  premier quand une version se met à grossir sans raison.
            float mo = new FileInfo(chemin).Length / 1024f / 1024f;
            UnityEngine.Debug.Log(
                "CONSTRUCTION RÉUSSIE\n"
                + "  fichier  : " + chemin + "\n"
                + "  taille   : " + mo.ToString("F1") + " Mo\n"
                + "  durée    : " + minutes + " min " + secondes + " s\n"
                + "  erreurs  : " + bilan.totalErrors
                + "   avertissements : " + bilan.totalWarnings);
            return;
        }

        //  Elle échoue pour de bon — même raison que l'épreuve
        //  d'endurance : un contrôle qu'on peut ignorer n'en est pas un.
        var texte = "CONSTRUCTION ÉCHOUÉE (" + bilan.result + ") après "
                    + minutes + " min " + secondes + " s\n";

        foreach (var etape in rapport.steps)
            foreach (var message in etape.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    texte += "  [" + etape.name + "] " + message.content + "\n";

        UnityEngine.Debug.LogError(texte);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
