# ============================================================
#  DECOUPER UNE PLANCHE D EXPRESSIONS
# ------------------------------------------------------------
#  Usage :
#      python Outils/planche-visages.py <image>            (apercu numerote)
#      python Outils/planche-visages.py <image> --poser    (ecrit dans le jeu)
#
#  Les planches d illustrations vendues en ligne rangent leurs visages
#  en grille. On MESURE cette grille au lieu de la supposer : les
#  lignes et colonnes entierement blanches separent les vignettes.
#  Compter « six par quatre » a l oeil marcherait sur cette planche-ci
#  et casserait sur la suivante.
#
#  DEUX PIEGES, ET LE PREMIER N EST PAS EVIDENT.
#
#  1. UNE RANGEE SE COUPE EN DEUX. Beaucoup de visages ont les
#     sourcils DETACHES des yeux : la bande blanche entre les deux
#     ressemble a une separation de rangee. On recolle donc les blocs
#     separes de moins de 100 pixels — mesure sur les vrais ecarts,
#     qui sont de 5 a 15 pixels a l interieur d un visage et de 150 a
#     250 entre deux rangees.
#
#  2. LE FOND NE SE DETOURE PAS PAR REMPLISSAGE. Pour les icones de
#     cartouches, on remplissait depuis les bords. Ici le dessin est un
#     TRAIT : l opacite se deduit directement de la clarte, ce qui
#     garde l anticrenelage des courbes intact. Le blanc DANS l oeil
#     devient transparent lui aussi, et c est voulu — le creme du crane
#     se voit au travers, comme sur les deux points qu on remplace.
# ============================================================

import os
import sys

import numpy as np
from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SORTIE = os.path.join(RACINE, "Assets", "Resources", "Visages")

BLANC = 240        # au-dessus, c est du fond
RECOLLE = 100      # deux blocs plus proches que ca sont le meme visage
MARGE = 0.06       # marge autour du dessin, en part du cote
COTE = 256

#  Quelle case joue quelle expression. Releve a l oeil sur l apercu
#  numerote — c est le seul endroit du procede qui demande un humain,
#  et il est fait pour etre relu.
CHOIX = {
    "defaut":   (1, 2),   # neutre, bouche plate
    "observe":  (3, 2),   # regard en coin, sans rien dire
    "encaisse": (2, 0),   # crispe, bouche en dents de scie
    "etourdi":  (2, 5),   # assomme, grande bouche ouverte
    "menotte":  (3, 3),   # contrarie, sourcils plats
    "boit":     (0, 1),   # satisfait
    "protege":  (0, 4),   # confiant, un sourcil leve
    "charge":   (3, 0),   # determine, sourcils fronces
    "vise":     (1, 4),   # concentre
    "soulage":  (0, 5),   # il rit, soulage
    "gagne":    (0, 0),   # grand sourire
    "perd":     (1, 5),   # il pleure
}


def blocs(vide, mini=40):
    out, debut = [], None
    for i, v in enumerate(vide):
        if not v and debut is None:
            debut = i
        elif v and debut is not None:
            if i - debut > mini:
                out.append([debut, i])
            debut = None
    if debut is not None and len(vide) - debut > mini:
        out.append([debut, len(vide)])
    return out


def recoller(bs, ecart):
    """Fusionne les blocs trop proches — voir le piege 1 en tete."""
    if not bs:
        return bs
    out = [bs[0][:]]
    for b in bs[1:]:
        if b[0] - out[-1][1] < ecart:
            out[-1][1] = b[1]
        else:
            out.append(b[:])
    return out


def vignette(im, boite):
    """Une case detouree, recadree sur son dessin, carree."""
    x0, x1, y0, y1 = boite
    bout = im.crop((x0, y0, x1, y1)).convert("L")
    a = np.array(bout).astype(np.float32)

    #  L opacite se deduit de la clarte : le trait noir est plein, le
    #  blanc disparait, et les bords adoucis gardent leur demi-teinte.
    alpha = np.clip((255.0 - a) / 255.0 * 1.25, 0, 1)

    #  L encre reprend la couleur des yeux qu elle remplace.
    h, w = alpha.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = 23
    rgba[:, :, 1] = 20
    rgba[:, :, 2] = 26
    rgba[:, :, 3] = (alpha * 255).astype(np.uint8)

    out = Image.fromarray(rgba, "RGBA")

    bb = out.getbbox()
    if bb:
        out = out.crop(bb)

    #  Carree, avec une marge : le plan qui la porte est carre lui
    #  aussi, et un visage colle aux bords parait deborder du crane.
    cote = int(max(out.size) * (1 + 2 * MARGE))
    fond = Image.new("RGBA", (cote, cote), (0, 0, 0, 0))
    fond.alpha_composite(out, ((cote - out.width) // 2, (cote - out.height) // 2))
    return fond.resize((COTE, COTE), Image.LANCZOS)


def main():
    if len(sys.argv) < 2:
        print("  python Outils/planche-visages.py <image> [--poser]")
        return 1

    source = sys.argv[1]
    poser = "--poser" in sys.argv

    if not os.path.isfile(source):
        print("Fichier introuvable : " + source)
        return 1

    im = Image.open(source).convert("RGB")
    g = np.array(im.convert("L"))

    rangees = recoller(blocs((g > BLANC).all(axis=1)), RECOLLE)
    colonnes = recoller(blocs((g > BLANC).all(axis=0)), RECOLLE)

    print("  grille mesuree : %d rangees x %d colonnes = %d visages"
          % (len(rangees), len(colonnes), len(rangees) * len(colonnes)))

    if not poser:
        #  L apercu numerote : c est lui qui sert a decider quelle case
        #  joue quelle expression, et a relire ce choix plus tard.
        from PIL import ImageDraw
        ap = im.copy()
        d = ImageDraw.Draw(ap)
        for r, (y0, y1) in enumerate(rangees):
            for c, (x0, x1) in enumerate(colonnes):
                d.rectangle([x0, y0, x1, y1], outline=(220, 40, 40), width=6)
                d.text((x0 + 14, y0 + 8), "%d,%d" % (r, c), fill=(220, 40, 40))
        petit = ap.resize((1600, int(1600 * ap.height / ap.width)), Image.LANCZOS)
        chemin = os.path.join(os.path.dirname(source), "grille.png")
        petit.save(chemin)
        print("  apercu numerote : " + chemin)
        print("  relancer avec --poser pour ecrire les visages dans le jeu")
        return 0

    os.makedirs(SORTIE, exist_ok=True)
    for nom, (r, c) in CHOIX.items():
        if r >= len(rangees) or c >= len(colonnes):
            print("  %-10s case (%d,%d) hors grille" % (nom, r, c))
            continue
        y0, y1 = rangees[r]
        x0, x1 = colonnes[c]
        v = vignette(im, (x0, x1, y0, y1))
        v.save(os.path.join(SORTIE, nom + ".png"))
        print("  %-10s case (%d,%d)  ->  %s.png" % (nom, r, c, nom))

    print("  %d visages ecrits dans Assets/Resources/Visages/" % len(CHOIX))
    return 0


if __name__ == "__main__":
    sys.exit(main())
