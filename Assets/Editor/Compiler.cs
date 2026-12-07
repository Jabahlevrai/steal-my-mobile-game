// ============================================================
//  COMPILATION POUR ANDROID
// ------------------------------------------------------------
//  Règle les paramètres du projet pour le téléphone et fabrique
//  l'application.
//
//      Unity.exe -batchmode -quit -projectPath "..." \
//                -executeMethod Compiler.PourTelephone
//
//  Le fichier sort dans Builds/UltrashotRoulette.apk ; c'est adb
//  qui l'installe ensuite.
//
//  La toute première compilation est LONGUE (le traducteur IL2CPP
//  convertit tout le code en C++). Les suivantes sont bien plus
//  rapides.
// ============================================================

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Compiler
{
    private const string SCENE = "Assets/Scenes/Partie.unity";
    private const string SORTIE = "Builds/UltrashotRoulette.apk";

    [MenuItem("BLANKSHOT/Compiler pour le téléphone")]
    public static void PourTelephone()
    {
        // Sans ça, VueJeu lit la souris avec l'ancien système alors que
        // le projet est réglé sur le nouveau : exception à chaque image
        // et aucun clic qui passe.
        ReglagesSaisie.Appliquer();

        // On applique aussi les réglages de scène, pour que la
        // compilation parte du même état que les rendus.
        if (!EditorSceneManager.GetActiveScene().isLoaded
            || EditorSceneManager.GetActiveScene().path != SCENE)
        {
            EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        }
        Recaler.Appliquer();
        EditorSceneManager.SaveOpenScenes();

        Reglages();

        var chemin = Path.Combine(Directory.GetCurrentDirectory(), SORTIE);
        Directory.CreateDirectory(Path.GetDirectoryName(chemin));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { SCENE },
            locationPathName = chemin,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };

        Debug.Log("Compilation Android : démarrage. La première prend du temps.");
        var rapport = BuildPipeline.BuildPlayer(options);

        var resume = rapport.summary;
        if (resume.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log(string.Format(
                "COMPILATION REUSSIE : {0}  ({1} Mo, {2} secondes)",
                chemin,
                resume.totalSize / (1024 * 1024),
                (int)resume.totalTime.TotalSeconds));
        }
        else
        {
            Debug.LogError("COMPILATION ECHOUEE : " + resume.result
                           + " — " + resume.totalErrors + " erreur(s)");
        }
    }

    private static void Reglages()
    {
        // --- Identité de l'application ---
        PlayerSettings.companyName = "Jabah";
        PlayerSettings.productName = "Ultrashot Roulette";
        PlayerSettings.SetApplicationIdentifier(
            NamedBuildTarget.Android, "com.jabah.ultrashotroulette");

        // --- Portrait uniquement ---
        //  Le jeu est pensé en vertical de bout en bout : la table, les
        //  bannières, la caméra. Autoriser la rotation casserait toute
        //  la composition.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        // --- Architecture ---
        //  ARM64 seul : c'est ce qu'exigent les téléphones récents et le
        //  Play Store. IL2CPP est obligatoire pour ARM64.
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // --- Versions d'Android ---
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // --- Un APK simple, pas un paquet du Play Store ---
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        // --- Développement : on veut les messages d'erreur ---
        EditorUserBuildSettings.development = true;
        EditorUserBuildSettings.allowDebugging = false;

        // La scène doit figurer dans la liste de compilation.
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SCENE, true)
        };

        Debug.Log("Réglages Android appliqués : portrait, ARM64, IL2CPP.");
    }
}
