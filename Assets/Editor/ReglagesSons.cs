// ============================================================
//  LES RÉGLAGES D'IMPORT DES SONS
// ------------------------------------------------------------
//  Unity applique par défaut les réglages d'une MUSIQUE à tout ce
//  qu'on lui donne : compression Vorbis, décompression à la volée.
//  C'est juste pour un morceau de trois minutes et faux pour un clic
//  de dix millisecondes, qui doit partir À L'INSTANT du toucher.
//  Décompresser un clic prend plus longtemps que le clic lui-même.
//
//  La règle est donc décidée par la DURÉE, relevée sur le fichier, et
//  non par un nom qu'il faudrait penser à donner correctement :
//
//    court (< 4 s)  → décompressé en mémoire, sans compression.
//                     Il part au toucher, et il pèse quelques dizaines
//                     de kilo-octets.
//    long  (≥ 4 s)  → diffusé depuis le disque, compressé. C'est
//                     l'ambiance et la musique : les charger en
//                     mémoire coûterait plusieurs mégaoctets pour
//                     rien.
//
//  Et TOUT EN MONO. Les sons viennent de banques où ils sont en
//  stéréo par habitude ; sur un téléphone tenu à bout de bras, la
//  stéréo ne s'entend pas et double le poids. L'ambiance fait
//  exception, c'est la seule où l'espace s'entend au casque.
// ============================================================

using UnityEngine;
using UnityEditor;

public class ReglagesSons : AssetPostprocessor
{
    private const string DOSSIER = "Assets/Resources/Sons/";
    private const float LONG = 4f;

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(DOSSIER)) return;

        var a = (AudioImporter)assetImporter;

        //  LA DURÉE EST LUE DANS LE FICHIER, PAS DEMANDÉE À UNITY.
        //
        //  Je passais par `AssetDatabase.LoadAssetAtPath` en écrivant
        //  en commentaire que « le réimport suivant corrigera ». Vérifié
        //  sur un fichier de 20 secondes au nom neutre : il ne corrige
        //  rien. Pendant un import, cet appel ne rend pas le clip, la
        //  durée vaut donc toujours zéro et TOUT tombait dans la
        //  branche « court » — une ambiance de 30 secondes chargée en
        //  mémoire vive, décompressée, sans que rien ne le signale.
        //
        //  L'en-tête d'un fichier WAV donne la réponse exacte et sans
        //  dépendre de quoi que ce soit. C'est le format que produit
        //  `Outils/decouper-son.py`, donc le cas normal.
        float secondes = DureeWav(assetPath);
        bool longue = secondes >= LONG;

        //  Le nom tranche quand la durée est inconnue — un fichier
        //  d'un autre format que WAV — ou quand elle hésite : une
        //  ambiance courte reste une ambiance.
        string nom = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        if (nom.Contains("ambiance") || nom.Contains("musique")) longue = true;

        //  ET ON LE DIT. Un fichier dont la durée reste inconnue est
        //  traité comme court : c'est le bon défaut, mais il doit
        //  s'annoncer, sinon il se trompera un jour en silence.
        if (secondes <= 0f && !longue)
            Debug.Log("Son : durée illisible pour " + System.IO.Path.GetFileName(assetPath)
                      + " — traité comme un son court. Ajoute « ambiance » ou "
                      + "« musique » au nom si c'est une boucle longue.");

        a.forceToMono = !longue;
        a.loadInBackground = longue;

        //  `preloadAudioData` A DÉMÉNAGÉ. Il était sur l'importateur ;
        //  il est maintenant DANS les réglages, parce qu'il peut
        //  différer d'une plateforme à l'autre. Le poser à l'ancien
        //  endroit compile en avertissement sur certaines versions et
        //  en erreur ici — donc il est posé au bon endroit, sur chaque
        //  jeu de réglages.
        var r = a.defaultSampleSettings;
        r.loadType = longue ? AudioClipLoadType.Streaming
                            : AudioClipLoadType.DecompressOnLoad;
        r.compressionFormat = longue ? AudioCompressionFormat.Vorbis
                                     : AudioCompressionFormat.PCM;
        r.quality = longue ? 0.7f : 1f;
        r.preloadAudioData = !longue;
        a.defaultSampleSettings = r;

        //  Réglé aussi POUR ANDROID explicitement. Le réglage par
        //  défaut sert de repli, et un repli finit toujours par ne pas
        //  s'appliquer le jour où quelque chose d'autre le remplace.
        var android = a.GetOverrideSampleSettings("Android");
        android.loadType = r.loadType;
        android.compressionFormat = longue ? AudioCompressionFormat.Vorbis
                                           : AudioCompressionFormat.ADPCM;
        android.quality = r.quality;
        android.preloadAudioData = !longue;
        a.SetOverrideSampleSettings("Android", android);
    }

    // ------------------------------------------------------------
    //  LA DURÉE D'UN WAV, LUE DANS SON EN-TÊTE
    // ------------------------------------------------------------
    //  Un WAV est une suite de morceaux nommés. On cherche « fmt » pour
    //  la fréquence, le nombre de voies et la finesse, puis « data »
    //  pour le nombre d'octets de son. La division donne les secondes.
    //
    //  On ne suppose PAS que « data » suit « fmt » immédiatement :
    //  beaucoup d'outils glissent des morceaux entre les deux, et un
    //  lecteur qui les ignore lit n'importe quoi.
    //
    //  Renvoie 0 sur tout ce qui n'est pas un WAV lisible — un MP3
    //  déposé à la main, par exemple. L'appelant le signale alors.
    private static float DureeWav(string chemin)
    {
        try
        {
            using (var f = System.IO.File.OpenRead(chemin))
            using (var l = new System.IO.BinaryReader(f))
            {
                if (f.Length < 44) return 0f;
                if (new string(l.ReadChars(4)) != "RIFF") return 0f;
                l.ReadUInt32();
                if (new string(l.ReadChars(4)) != "WAVE") return 0f;

                int frequence = 0, voies = 0, finesse = 0;
                long octets = 0;

                while (f.Position + 8 <= f.Length)
                {
                    string quoi = new string(l.ReadChars(4));
                    uint taille = l.ReadUInt32();
                    long apres = f.Position + taille;

                    if (quoi == "fmt ")
                    {
                        l.ReadUInt16();                 // forme
                        voies = l.ReadUInt16();
                        frequence = (int)l.ReadUInt32();
                        l.ReadUInt32();                 // débit
                        l.ReadUInt16();                 // alignement
                        finesse = l.ReadUInt16();
                    }
                    else if (quoi == "data")
                    {
                        octets = taille;
                    }

                    //  Les morceaux sont alignés sur deux octets : sauter
                    //  la taille brute décale d'un octet sur les tailles
                    //  impaires, et tout ce qui suit devient illisible.
                    if (apres % 2 != 0) apres++;
                    if (apres <= f.Position) break;
                    f.Position = apres;
                }

                if (frequence <= 0 || voies <= 0 || finesse <= 0 || octets <= 0) return 0f;
                return octets / (float)(frequence * voies * (finesse / 8));
            }
        }
        catch
        {
            return 0f;
        }
    }
}
