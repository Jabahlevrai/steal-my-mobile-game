# ============================================================
#  DECOUPER UN SON ET LE POSER DANS LE JEU
# ------------------------------------------------------------
#  Usage :
#      python Outils/decouper-son.py <fichier> <numero> [debut] [fin] [net]
#
#  Exemples :
#      python Outils/decouper-son.py "C:/tel/gun.mp3" 2 1.0 1.25
#      python Outils/decouper-son.py "C:/tel/click.wav" 5
#      python Outils/decouper-son.py "C:/tel/gun.mp3" 3 0 0.9 net
#
#  « net » supprime la marge. A employer quand DEUX SONS SE TOUCHENT
#  dans le fichier : la marge sert a rattraper une coupe posee dans du
#  silence, et elle nuit des qu il n y en a pas. Sur le fichier de
#  fusil de Jabah, la pompe et la detonation s enchainent sans un
#  blanc — la marge faisait donc entrer le debut du coup dans le son
#  de pompe, et la fin de la pompe dans le son du coup.
#
#  CE QU IL FAIT, ET POURQUOI
#
#  1. IL DECOUPE la fenetre demandee, avec une marge des deux cotes.
#     La marge est reprise a l etape suivante ; sans elle, une coupe
#     donnee a 1,00 s alors que le son commence a 1,01 s decapite
#     l attaque, et une attaque decapitee ne se rattrape pas.
#
#  2. IL ROGNE LE SILENCE, en tete et en queue, au seuil de -50 dB.
#     C est plus juste que de lire une forme d onde a l oeil, et c est
#     ce qui compte le plus : 40 millisecondes de blanc au debut d un
#     clic d interface, et le jeu parait en retard sur le doigt.
#
#  3. IL EGALISE LE NIVEAU sur le pic, a -3 dBFS. On ne touche PAS a
#     la dynamique : un coup de feu doit rester plus fort qu un clic.
#     Le dosage entre les sons se fait dans le jeu, par le volume de
#     chaque appel — reglable sans redecouper quoi que ce soit.
#
#  4. IL FOND les 3 premieres et 8 dernieres millisecondes. Une coupe
#     franche au milieu d une onde produit un clic parasite, et ce
#     clic s entend surtout sur les sons courts, donc partout ici.
#
#  5. IL MESURE et il affiche. La sonie perçue (RMS) sert a regler les
#     volumes dans le code : c est elle qui dit qu un son PARAIT plus
#     fort qu un autre, ce que le pic ne dit jamais.
# ============================================================

import json
import os
import subprocess
import sys

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SORTIE = os.path.join(RACINE, "Assets", "Resources", "Sons")

MARGE = 0.25          # secondes reprises de chaque cote avant rognage
SEUIL_SILENCE = "-50dB"
PIC_VISE = -3.0       # dBFS

#  Les 33 sons du dossier de commande. Le numero suffit donc a nommer
#  le fichier, et le nom qui arrive dans le jeu ne peut pas diverger
#  de celui que le code appelle.
CUES = {
     1: "01_tir_reel",          2: "02_tir_vide",
     3: "03_pompe",             4: "04_douille",
     5: "05_selection",         6: "06_confirmation",
     7: "07_degat_moi",         8: "08_mort",
     9: "09_loupe",            10: "10_canette_ouverture",
    11: "11_canette_gorgee",   12: "12_inverseur",
    13: "13_menottes_fermees", 14: "14_menottes_ouvertes",
    15: "15_telephone_info",   16: "16_telephone_muet",
    17: "17_potion",           18: "18_bouclier_leve",
    19: "19_hypercharge",      20: "20_coffre_arrive",
    21: "21_coffre_ouvre",     22: "22_objet_monte",
    23: "23_objet_range",      24: "24_arme_tombe",
    25: "25_round",            26: "26_sort",
    27: "27_soin",             28: "28_bouclier_bloque",
    29: "29_bouclier_brise",   30: "30_minuteur",
    31: "31_bourdonnement",    32: "32_etourdi",
    33: "33_ambiance",

    #  Ajoutes apres coup, sur une distinction de Jabah qui est juste :
    #  encaisser et voir encaisser ne sont pas le meme evenement, et un
    #  coup hypercharge doit s entendre plus lourd qu un coup normal
    #  sans quoi la regle des 2 degats ne se percoit que sur la barre.
    34: "34_degat_adverse",
    35: "35_degat_hypercharge",
}


def lancer(args):
    r = subprocess.run(args, capture_output=True, text=True, encoding="utf-8",
                       errors="replace")
    return r.stdout + r.stderr


def duree(chemin):
    s = lancer(["ffprobe", "-v", "error", "-show_entries", "format=duration",
                "-of", "json", chemin])
    try:
        return float(json.loads(s)["format"]["duration"])
    except Exception:
        return 0.0


def mesurer(chemin):
    """Pic et sonie percue, en dBFS."""
    s = lancer(["ffmpeg", "-v", "info", "-i", chemin, "-af", "astats=measure_perchannel=none",
                "-f", "null", "-"])
    pic = rms = None
    for ligne in s.splitlines():
        if "Peak level dB" in ligne:
            pic = float(ligne.split(":")[1])
        elif "RMS level dB" in ligne and rms is None:
            rms = float(ligne.split(":")[1])
    return pic, rms


def main():
    if len(sys.argv) < 3:
        print(__doc__ or "")
        print("  python Outils/decouper-son.py <fichier> <numero> [debut] [fin]")
        print()
        for n in sorted(CUES):
            print("   %2d  %s" % (n, CUES[n]))
        return 1

    source = sys.argv[1]
    numero = int(sys.argv[2])

    if not os.path.isfile(source):
        print("Fichier introuvable : " + source)
        return 1
    if numero not in CUES:
        print("Numero inconnu : %d (1 a 33)" % numero)
        return 1

    nom = CUES[numero]
    ambiance = nom.endswith("ambiance")

    total = duree(source)
    debut = float(sys.argv[3]) if len(sys.argv) > 3 else 0.0
    fin = float(sys.argv[4]) if len(sys.argv) > 4 else total

    # 1. la fenetre, avec sa marge — sauf si on demande net
    marge = 0.0 if (len(sys.argv) > 5 and sys.argv[5].lower() == "net") else MARGE
    d = max(0.0, debut - marge)
    f = min(total, fin + marge)
    if f <= d:
        print("Fenetre vide : %.3f a %.3f" % (d, f))
        return 1

    os.makedirs(SORTIE, exist_ok=True)
    cible = os.path.join(SORTIE, nom + ".wav")
    brut = cible + ".brut.wav"

    lancer(["ffmpeg", "-y", "-v", "error", "-i", source,
            "-ss", "%.4f" % d, "-to", "%.4f" % f,
            "-ac", "2" if ambiance else "1", "-ar", "48000",
            "-c:a", "pcm_s24le", brut])

    if not os.path.isfile(brut):
        print("La decoupe a echoue.")
        return 1

    # 2. rognage du silence, 3. niveau, 4. fondus
    pic, _ = mesurer(brut)
    gain = 0.0 if pic is None else (PIC_VISE - pic)

    #  Le rognage de queue passe par un double retournement : ffmpeg ne
    #  sait rogner qu au debut. C est le procede habituel, et il est
    #  exact — pas une approximation.
    filtres = (
        "silenceremove=start_periods=1:start_threshold=%s:start_silence=0"
        ":detection=peak,areverse,"
        "silenceremove=start_periods=1:start_threshold=%s:start_silence=0"
        ":detection=peak,areverse,"
        "volume=%.2fdB,"
        "afade=t=in:st=0:d=0.003"
    ) % (SEUIL_SILENCE, SEUIL_SILENCE, gain)

    #  L ambiance ne se rogne pas et ne se fond pas : elle boucle, et
    #  un fondu dedans s entendrait a chaque tour.
    if ambiance:
        filtres = "volume=%.2fdB" % gain

    lancer(["ffmpeg", "-y", "-v", "error", "-i", brut, "-af", filtres,
            "-c:a", "pcm_s24le", cible])

    if not ambiance and os.path.isfile(cible):
        #  Le fondu de sortie demande la duree finale, connue seulement
        #  maintenant : on repasse une fois.
        dd = duree(cible)
        tmp = cible + ".tmp.wav"
        lancer(["ffmpeg", "-y", "-v", "error", "-i", cible,
                "-af", "afade=t=out:st=%.4f:d=0.008" % max(0.0, dd - 0.008),
                "-c:a", "pcm_s24le", tmp])
        if os.path.isfile(tmp):
            os.replace(tmp, cible)

    try:
        os.remove(brut)
    except OSError:
        pass

    # 5. le compte rendu
    dd = duree(cible)
    pic, rms = mesurer(cible)
    mange = (f - d) - dd
    if marge <= 0.0:
        print("  (coupe nette, sans marge)")

    print("  %s" % nom)
    print("    duree    : %.3f s" % dd)
    print("    pic      : %s dBFS" % ("%.1f" % pic if pic is not None else "?"))
    print("    sonie    : %s dBFS   <- sert a regler le volume dans le code"
          % ("%.1f" % rms if rms is not None else "?"))
    print("    silence rogne : %.3f s" % max(0.0, mange))
    print("    ecrit    : Assets/Resources/Sons/%s.wav" % nom)
    return 0


if __name__ == "__main__":
    sys.exit(main())
