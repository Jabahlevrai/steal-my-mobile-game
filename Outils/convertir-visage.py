# ============================================================
#  UN GIF DEVIENT UN VISAGE
# ------------------------------------------------------------
#  Usage :
#      python Outils/convertir-visage.py <fichier> <nom>
#
#  Exemples :
#      python Outils/convertir-visage.py "C:/tel/etourdi.gif" etourdi
#      python Outils/convertir-visage.py "C:/tel/neutre.mp4" defaut
#
#  UNITY NE LIT PAS LES GIF. Il n en a pas d importateur, et il n en
#  aura pas. On les transforme donc en PLANCHE : toutes les vignettes
#  cote a cote sur une seule image, que le jeu fait defiler en
#  decalant ses coordonnees de texture. C est ce que font tous les
#  jeux 2D depuis toujours, et c est aussi ce qu il y a de moins cher
#  a l affichage — une seule texture, aucun changement de matiere.
#
#  LES VIGNETTES SONT CARREES, TOUJOURS. Le nombre d images se deduit
#  alors de la largeur divisee par la hauteur, et le jeu n a aucune
#  convention de nom a retenir : rien qui puisse se desaccorder entre
#  le fichier et le code.
#
#  LA CADENCE EST FIXE A 12 IMAGES PAR SECONDE. La plupart des GIF
#  tournent autour de cette valeur, et un seul nombre partage entre
#  l outil et le jeu vaut mieux que deux qui doivent s accorder.
# ============================================================

import os
import shutil
import subprocess
import sys
import tempfile

from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SORTIE = os.path.join(RACINE, "Assets", "Resources", "Visages")

CADENCE = 12          # doit rester egal a VisageAdverse.CADENCE
MAX_IMAGES = 32       # au-dela, ce n est plus une expression mais un film
MAX_LARGEUR = 4096    # les vieilles cartes Android calent au-dessus

#  Les expressions attendues. Le nom sert au jeu ; la description dit
#  ce que l expression doit raconter.
ATTENDUES = {
    "defaut":    "au repos, il boucle en permanence (cligner des yeux)",
    "observe":   "il consulte : concentre, sans dire ce qu il a vu",
    "encaisse":  "il vient de prendre une balle",
    "etourdi":   "coup hypercharge, ou elimine",
    "menotte":   "frustre, il saute son tour",
    "boit":      "soda ou potion, soulage",
    "protege":   "son bouclier est leve",
    "charge":    "il vient d hypercharger l arme",
    "vise":      "il s appprete a tirer",
    "soulage":   "une cartouche vide vient de partir",
    "gagne":     "il a gagne",
}


def lancer(args):
    r = subprocess.run(args, capture_output=True, text=True,
                       encoding="utf-8", errors="replace")
    return r.stdout + r.stderr


def carre(im, cote):
    """Une vignette carree, l image centree, le reste transparent."""
    im = im.convert("RGBA")
    r = min(cote / im.width, cote / im.height)
    im = im.resize((max(1, int(im.width * r)), max(1, int(im.height * r))),
                   Image.LANCZOS)
    fond = Image.new("RGBA", (cote, cote), (0, 0, 0, 0))
    fond.alpha_composite(im, ((cote - im.width) // 2, (cote - im.height) // 2))
    return fond


def main():
    if len(sys.argv) < 3:
        print("  python Outils/convertir-visage.py <fichier> <nom>")
        print()
        print("  Les expressions attendues :")
        for n in ATTENDUES:
            print("    %-10s %s" % (n, ATTENDUES[n]))
        return 1

    source, nom = sys.argv[1], sys.argv[2].lower()

    if not os.path.isfile(source):
        print("Fichier introuvable : " + source)
        return 1

    if nom not in ATTENDUES:
        print("Nom inconnu : %s" % nom)
        print("Attendus : %s" % ", ".join(sorted(ATTENDUES)))
        return 1

    dossier = tempfile.mkdtemp(prefix="visage_")
    try:
        #  Le filtre `fps` REECHANTILLONNE : il duplique ou saute des
        #  images pour tenir exactement 12 par seconde, quelle que soit
        #  la cadence du GIF d origine. La duree de l expression est
        #  donc respectee, ce qui compte plus que d economiser quelques
        #  vignettes identiques.
        #
        #  Pas de `-vsync 0` ici : ffmpeg 9 a SUPPRIME cette option et
        #  s arrete net dessus. Le filtre suffit de toute facon.
        lancer(["ffmpeg", "-y", "-v", "error", "-i", source,
                "-vf", "fps=%d" % CADENCE,
                os.path.join(dossier, "i%04d.png")])

        images = sorted(f for f in os.listdir(dossier) if f.endswith(".png"))
        if not images:
            print("Aucune image extraite — format non reconnu ?")
            return 1

        coupees = False
        if len(images) > MAX_IMAGES:
            images = images[:MAX_IMAGES]
            coupees = True

        n = len(images)

        #  La taille des vignettes s adapte au nombre : une planche trop
        #  large ne se charge pas sur les vieux telephones. Mieux vaut
        #  des vignettes plus petites qu une planche refusee.
        cote = min(256, MAX_LARGEUR // n)
        cote = max(32, (cote // 4) * 4)

        planche = Image.new("RGBA", (cote * n, cote), (0, 0, 0, 0))
        for i, f in enumerate(images):
            planche.alpha_composite(carre(Image.open(os.path.join(dossier, f)), cote),
                                    (i * cote, 0))

        os.makedirs(SORTIE, exist_ok=True)
        cible = os.path.join(SORTIE, nom + ".png")
        planche.save(cible)

        opaque = sum(1 for a in planche.getchannel("A").tobytes() if a > 8)
        part = 100.0 * opaque / (planche.width * planche.height)

        print("  %s" % nom)
        print("    images   : %d  (%.2f s a %d im/s)%s"
              % (n, n / float(CADENCE), CADENCE,
                 "  — COUPE a %d" % MAX_IMAGES if coupees else ""))
        print("    vignette : %d x %d px" % (cote, cote))
        print("    planche  : %d x %d px" % (planche.width, planche.height))
        print("    dessin   : %.0f %% de la surface%s"
              % (part, "   <- FOND OPAQUE ? le detourage manque" if part > 92 else ""))
        print("    ecrit    : Assets/Resources/Visages/%s.png" % nom)
        return 0

    finally:
        shutil.rmtree(dossier, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
