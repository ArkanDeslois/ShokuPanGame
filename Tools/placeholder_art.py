"""Genera el arte provisional de ShokuPan (semana 1 del GDD: "arte provisional").

Cada sprite se dibuja por código con la paleta de la marca (naranja, dorado, crema, madera clara)
y se guarda en Assets/ShokuPan/Art/Placeholder. Para reemplazar un sprite por arte final basta
con sobrescribir el PNG con el mismo nombre y tamaño: la escena lo toma solo.

Uso:
    python Tools/placeholder_art.py                 genera los PNG
    python Tools/placeholder_art.py --preview x.png  además arma una vista previa de la pantalla
"""
import math
import os
import sys

from PIL import Image, ImageDraw

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
OUT = os.path.join(ROOT, "Assets", "ShokuPan", "Art", "Placeholder")


def rgba(hex_color, alpha=255):
    h = hex_color.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


CLEAR = (0, 0, 0, 0)
INK = rgba("#3B2416")          # contorno
CREAM = rgba("#FFF4DC")
WALL = rgba("#F6E7C8")
WALL_LINE = rgba("#EAD6AE")
WOOD = rgba("#E3B778")
WOOD_HI = rgba("#F0CC95")
WOOD_MID = rgba("#C98F4E")
WOOD_DARK = rgba("#8A5A2B")
ORANGE = rgba("#F28C28")
GOLD = rgba("#F2B544")
GOLD_HI = rgba("#FFE08A")
STEEL = rgba("#C3CCD6")
STEEL_HI = rgba("#E6ECF2")
STEEL_DARK = rgba("#7C8894")
OVEN = rgba("#4A4A55")
OVEN_DARK = rgba("#2E2E36")
RED = rgba("#D9534F")
GREEN = rgba("#6DBE6D")
WATER = rgba("#7CC4E8")
SKIN = rgba("#F2C9A0")
WHITE = rgba("#FFFFFF")
SHADE = rgba("#D5D5DA")
SHADE_DARK = rgba("#A9A9B2")
NAVY = rgba("#2F3E63")
STONE = rgba("#D9CBB3")
STONE_LINE = rgba("#C4B397")


def canvas(w, h, fill=CLEAR):
    img = Image.new("RGBA", (w, h), fill)
    return img, ImageDraw.Draw(img)


def box(d, x, y, w, h, fill, outline=None):
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=fill, outline=outline)


def outline(img, color=INK):
    """Contorno de 1 px alrededor de todo lo opaco (el dibujo debe dejar 1 px de margen)."""
    src = img.load()
    w, h = img.size
    result = img.copy()
    dst = result.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] != 0:
                    dst[x, y] = color
                    break
    return result


def save(img, folder, name):
    path = os.path.join(OUT, folder)
    os.makedirs(path, exist_ok=True)
    img.save(os.path.join(path, name + ".png"))
    return img


# ---------------------------------------------------------------------------
# Pisos y paredes (tiles de 16 px)
# ---------------------------------------------------------------------------

def floor():
    img, d = canvas(16, 16, WOOD)
    d.line([0, 7, 15, 7], fill=WOOD_MID)
    d.line([0, 15, 15, 15], fill=WOOD_MID)
    d.line([5, 0, 5, 6], fill=WOOD_MID)
    d.line([12, 8, 12, 14], fill=WOOD_MID)
    d.point([(2, 2), (9, 4), (3, 11), (14, 10), (8, 1)], fill=WOOD_HI)
    return img


def wall():
    img, d = canvas(16, 16, WALL)
    d.line([7, 0, 7, 15], fill=WALL_LINE)
    d.point([(3, 4), (12, 9), (10, 2)], fill=WALL_LINE)
    return img


def street():
    img, d = canvas(16, 16, STONE)
    d.line([0, 0, 15, 0], fill=STONE_LINE)
    d.line([0, 0, 0, 15], fill=STONE_LINE)
    d.point([(5, 6), (11, 11), (9, 3)], fill=STONE_LINE)
    return img


# ---------------------------------------------------------------------------
# Estaciones (el tamaño coincide con el cuerpo definido en KitchenLayout)
# ---------------------------------------------------------------------------

def table(w, h):
    """Mesa de madera vista desde arriba con su frente abajo."""
    img, d = canvas(w, h)
    box(d, 0, 0, w, h - 8, WOOD, INK)
    box(d, 1, 1, w - 2, 1, WOOD_HI)
    box(d, 0, h - 9, w, 9, WOOD_MID, INK)
    box(d, 2, h - 6, w - 4, 1, WOOD_DARK)
    return img, d


def st_kneading():
    img, d = table(28, 28)
    d.ellipse([5, 4, 19, 14], fill=WHITE)            # harina
    d.ellipse([8, 6, 16, 12], fill=CREAM, outline=rgba("#E2CFA6"))
    d.line([20, 5, 26, 11], fill=WOOD_DARK, width=2)  # rodillo
    d.point([(20, 4), (26, 12)], fill=INK)
    return img


def st_matcha():
    """Puesto de matcha junto al amasado: lata de matcha, cuenco y batidor."""
    img, d = table(18, 28)
    box(d, 2, 2, 7, 10, rgba("#4F7A2E"), INK)        # lata
    box(d, 3, 3, 5, 2, rgba("#8DB255"))
    box(d, 3, 6, 5, 3, CREAM)                        # etiqueta
    d.point([(4, 7), (6, 7)], fill=rgba("#4F7A2E"))
    d.ellipse([10, 5, 16, 11], fill=rgba("#F3EAD7"), outline=INK)   # cuenco
    d.ellipse([11, 6, 15, 9], fill=rgba("#8DB255"))
    d.line([15, 2, 13, 6], fill=WOOD_DARK)           # batidor
    return img


def st_board():
    """Puesto de la mesa de moldeado: tabla de madera donde va la bandeja."""
    img, d = table(16, 28)
    box(d, 2, 3, 12, 14, rgba("#F0CC95"), WOOD_DARK)  # tabla de picar
    box(d, 3, 4, 10, 1, rgba("#FFE2B8"))
    d.point([(4, 14), (11, 14)], fill=WOOD_DARK)
    return img


def st_griddle():
    """Plancha: mueble de acero con la plancha negra arriba y dos lugares para cocinar."""
    img, d = canvas(24, 26)
    box(d, 0, 0, 24, 24, STEEL, INK)
    box(d, 2, 2, 20, 14, rgba("#2B2B30"), INK)       # plancha
    box(d, 3, 3, 18, 1, rgba("#4A4A52"))
    d.line([4, 9, 19, 9], fill=rgba("#3A3A40"))      # división entre los dos lugares
    box(d, 2, 17, 20, 2, STEEL_DARK)
    d.point([(5, 21), (9, 21)], fill=RED)            # perillas
    d.point([(14, 21), (18, 21)], fill=GOLD)
    box(d, 2, 24, 4, 2, INK)
    box(d, 18, 24, 4, 2, INK)
    return img


def shelf():
    """Repisa de madera de la pared, donde cada mesa muestra el pan que va a hacer."""
    img, d = canvas(64, 4)
    box(d, 0, 0, 64, 3, WOOD_MID, INK)
    box(d, 1, 0, 62, 1, WOOD_HI)
    box(d, 3, 3, 2, 1, INK)
    box(d, 59, 3, 2, 1, INK)
    return img


def st_fermenter():
    img, d = canvas(24, 32)
    box(d, 0, 0, 24, 30, STEEL, INK)
    box(d, 1, 1, 22, 2, STEEL_HI)
    box(d, 3, 5, 18, 20, rgba("#5B3A22"), INK)       # puerta de vidrio
    box(d, 4, 6, 16, 18, rgba("#F6C56A"))
    box(d, 4, 14, 16, 1, rgba("#C98F4E"))            # rejilla
    box(d, 5, 7, 3, 1, rgba("#FFE9B8"))
    box(d, 21, 12, 1, 6, STEEL_DARK)                 # manija
    box(d, 2, 30, 4, 2, INK)
    box(d, 18, 30, 4, 2, INK)
    return img


def st_oven():
    img, d = canvas(24, 32)
    box(d, 0, 0, 24, 30, OVEN, INK)
    box(d, 1, 1, 22, 2, rgba("#6A6A78"))
    box(d, 3, 6, 18, 14, OVEN_DARK, INK)             # ventana
    box(d, 4, 7, 16, 12, rgba("#E8742A"))
    box(d, 4, 15, 16, 4, rgba("#F9B24A"))
    box(d, 5, 8, 4, 1, rgba("#FFD9A0"))
    box(d, 3, 22, 18, 2, STEEL_DARK)                 # manija
    d.point([(5, 26), (8, 26), (11, 26)], fill=GOLD)  # perillas
    box(d, 2, 30, 4, 2, INK)
    box(d, 18, 30, 4, 2, INK)
    return img


def st_sink():
    img, d = canvas(24, 32)
    box(d, 0, 0, 24, 30, STEEL, INK)
    box(d, 1, 1, 22, 2, STEEL_HI)
    box(d, 3, 6, 18, 16, STEEL_DARK, INK)            # tarja
    box(d, 4, 7, 16, 14, WATER)
    box(d, 5, 8, 5, 1, WHITE)
    d.ellipse([12, 13, 16, 17], fill=WHITE)          # espuma
    box(d, 10, 2, 4, 5, STEEL_HI, INK)               # grifo
    box(d, 2, 30, 4, 2, INK)
    box(d, 18, 30, 4, 2, INK)
    return img


def st_phone():
    img, d = canvas(24, 22)
    box(d, 0, 0, 24, 20, WOOD_MID, INK)              # repisa
    box(d, 1, 1, 22, 1, WOOD)
    box(d, 5, 4, 14, 12, RED, INK)                   # teléfono
    box(d, 7, 6, 10, 4, rgba("#F3E6C4"))
    d.point([(8, 12), (11, 12), (14, 12), (8, 14), (11, 14), (14, 14)], fill=INK)
    box(d, 3, 3, 3, 14, rgba("#A93A37"), INK)        # auricular
    box(d, 2, 20, 4, 2, INK)
    box(d, 18, 20, 4, 2, INK)
    return img


def st_trash():
    img, d = canvas(24, 22)
    box(d, 4, 4, 16, 17, rgba("#7E9A82"), INK)
    box(d, 2, 1, 20, 4, rgba("#9DB7A0"), INK)        # tapa
    box(d, 10, 0, 4, 2, INK)
    d.line([8, 8, 8, 17], fill=rgba("#5E7A63"))
    d.line([12, 8, 12, 17], fill=rgba("#5E7A63"))
    d.line([16, 8, 16, 17], fill=rgba("#5E7A63"))
    return img


def st_vitrina():
    img, d = canvas(96, 18)
    box(d, 0, 0, 96, 18, WOOD_MID, INK)
    box(d, 2, 2, 92, 14, rgba("#FDF6E3"), WOOD_DARK)  # repisa donde van los panes
    box(d, 3, 14, 90, 1, rgba("#E8D8B4"))
    box(d, 3, 3, 90, 1, rgba("#DFF2FA"))             # reflejo del vidrio
    return img


def st_counter():
    img, d = canvas(42, 18)
    box(d, 0, 0, 42, 18, WOOD, INK)
    box(d, 1, 1, 40, 1, WOOD_HI)
    box(d, 1, 13, 40, 4, WOOD_MID)
    box(d, 3, 4, 12, 7, CREAM, WOOD_DARK)            # charola de entrega
    box(d, 24, 2, 15, 11, rgba("#8D97A3"), INK)      # caja registradora
    box(d, 26, 4, 11, 3, rgba("#BFE3C0"))
    d.point([(27, 9), (30, 9), (33, 9), (36, 9)], fill=GOLD)
    box(d, 24, 12, 15, 2, rgba("#5F6873"))
    return img


# ---------------------------------------------------------------------------
# Personajes (16 × 32, pies abajo al centro)
# ---------------------------------------------------------------------------

def baker():
    img, d = canvas(16, 32)
    d.ellipse([4, 1, 11, 7], fill=WHITE)             # gorro
    box(d, 5, 6, 6, 3, WHITE)
    box(d, 5, 8, 6, 1, SHADE)
    box(d, 5, 9, 6, 6, SKIN)                         # cara
    d.point([(6, 11), (9, 11)], fill=INK)
    box(d, 7, 13, 2, 1, rgba("#C98A6B"))
    box(d, 3, 15, 10, 10, WHITE)                     # chaqueta
    box(d, 2, 16, 1, 6, WHITE)
    box(d, 13, 16, 1, 6, WHITE)
    d.point([(2, 22), (13, 22)], fill=SKIN)
    box(d, 5, 17, 6, 9, ORANGE)                      # delantal
    box(d, 6, 15, 4, 2, ORANGE)
    box(d, 5, 26, 2, 4, rgba("#4B4F63"))             # piernas
    box(d, 9, 26, 2, 4, rgba("#4B4F63"))
    box(d, 4, 30, 3, 1, INK)
    box(d, 9, 30, 3, 1, INK)
    return outline(img)


def customer():
    """En tonos claros para teñirlo con un color distinto por cliente."""
    img, d = canvas(16, 32)
    d.ellipse([4, 4, 11, 10], fill=rgba("#6B5548"))   # pelo
    box(d, 5, 8, 6, 6, SKIN)
    d.point([(6, 10), (9, 10)], fill=INK)
    box(d, 3, 14, 10, 11, WHITE)                     # ropa
    box(d, 2, 15, 1, 7, WHITE)
    box(d, 13, 15, 1, 7, WHITE)
    box(d, 5, 16, 6, 1, SHADE)
    d.point([(2, 22), (13, 22)], fill=SKIN)
    box(d, 5, 25, 2, 5, SHADE_DARK)
    box(d, 9, 25, 2, 5, SHADE_DARK)
    box(d, 4, 30, 3, 1, INK)
    box(d, 9, 30, 3, 1, INK)
    return outline(img)


# ---------------------------------------------------------------------------
# Caminata en cuatro direcciones (GDD: "caminata en cuatro direcciones"). Cada vista tiene un
# cuadro quieto (0) y dos pasos (1 y 2). La vista de perfil mira a la izquierda; a la derecha
# se usa espejada.
# ---------------------------------------------------------------------------

PANTS = rgba("#4B4F63")
HAIR = rgba("#5A3A28")
MOUTH = rgba("#C98A6B")


def legs_front(d, step, top, color, shoe):
    """Piernas de frente o de espaldas: en cada paso un pie se levanta un píxel."""
    left_up = step == 1
    right_up = step == 2
    box(d, 5, top, 2, (29 - top) if left_up else (30 - top), color)
    box(d, 9, top, 2, (29 - top) if right_up else (30 - top), color)
    box(d, 4, 29 if left_up else 30, 3, 1, shoe)
    box(d, 9, 29 if right_up else 30, 3, 1, shoe)


def baker_frame(view, step):
    img, d = canvas(16, 32)
    # Gorro de chef (igual en las tres vistas).
    d.ellipse([4, 1, 11, 7], fill=WHITE)
    box(d, 5, 6, 6, 3, WHITE)
    box(d, 5, 8, 6, 1, SHADE)

    if view == "side":
        box(d, 5, 9, 5, 6, SKIN)                     # cabeza de perfil
        d.point([(4, 12)], fill=SKIN)                # nariz
        d.point([(6, 11)], fill=INK)                 # ojo
        box(d, 9, 9, 2, 4, HAIR)                     # pelo de la nuca
        box(d, 5, 15, 6, 10, WHITE)                  # chaqueta
        box(d, 4, 17, 3, 9, ORANGE)                  # delantal, del lado de adelante
        arm_x = {0: 8, 1: 6, 2: 10}[step]            # el brazo se balancea
        box(d, arm_x, 16, 2, 6, WHITE)
        box(d, arm_x, 22, 2, 1, SKIN)
        if step == 0:
            box(d, 6, 25, 2, 5, PANTS)
            box(d, 8, 25, 2, 5, PANTS)
            box(d, 5, 30, 3, 1, INK)
            box(d, 8, 30, 3, 1, INK)
        elif step == 1:                              # pierna de adelante estirada
            box(d, 4, 25, 2, 5, PANTS)
            box(d, 9, 25, 2, 5, PANTS)
            box(d, 3, 30, 3, 1, INK)
            box(d, 9, 30, 3, 1, INK)
        else:                                        # las piernas se cruzan
            box(d, 7, 25, 2, 5, PANTS)
            box(d, 6, 25, 2, 4, PANTS)
            box(d, 6, 30, 3, 1, INK)
            box(d, 5, 29, 3, 1, INK)
        return outline(img)

    if view == "up":
        box(d, 5, 9, 6, 5, HAIR)                     # nuca
        box(d, 5, 14, 6, 1, SKIN)
    else:
        box(d, 5, 9, 6, 6, SKIN)                     # cara
        d.point([(6, 11), (9, 11)], fill=INK)
        box(d, 7, 13, 2, 1, MOUTH)

    box(d, 3, 15, 10, 10, WHITE)                     # chaqueta
    left_hand = 21 if step == 1 else (23 if step == 2 else 22)
    right_hand = 23 if step == 1 else (21 if step == 2 else 22)
    box(d, 2, 16, 1, left_hand - 16, WHITE)
    box(d, 13, 16, 1, right_hand - 16, WHITE)
    d.point([(2, left_hand), (13, right_hand)], fill=SKIN)

    if view == "up":
        box(d, 4, 20, 8, 1, ORANGE)                  # tiras del delantal con su moño
        d.point([(7, 19), (8, 19), (7, 21), (8, 21), (6, 22), (9, 22)], fill=ORANGE)
    else:
        box(d, 5, 17, 6, 9, ORANGE)                  # delantal
        box(d, 6, 15, 4, 2, ORANGE)

    legs_front(d, step, 25, PANTS, INK)
    return outline(img)


def customer_layers(view, step):
    """Cliente en dos capas: el cuerpo (pelo, piel, piernas) y la ropa en blanco para teñirla."""
    body, bd = canvas(16, 32)
    clothes, cd = canvas(16, 32)

    if view == "side":
        # De perfil, mirando a la izquierda: para avanzar en la fila hacia la caja.
        bd.ellipse([5, 4, 11, 10], fill=HAIR)
        box(bd, 5, 8, 5, 6, SKIN)
        bd.point([(4, 11)], fill=SKIN)               # nariz
        bd.point([(6, 10)], fill=INK)                # ojo
        box(bd, 9, 8, 2, 4, HAIR)                    # nuca
        arm_x = {0: 7, 1: 5, 2: 9}[step]
        if step == 0:
            box(bd, 6, 25, 2, 5, SHADE_DARK)
            box(bd, 8, 25, 2, 5, SHADE_DARK)
            box(bd, 5, 30, 3, 1, INK)
            box(bd, 8, 30, 3, 1, INK)
        elif step == 1:
            box(bd, 4, 25, 2, 5, SHADE_DARK)
            box(bd, 9, 25, 2, 5, SHADE_DARK)
            box(bd, 3, 30, 3, 1, INK)
            box(bd, 9, 30, 3, 1, INK)
        else:
            box(bd, 7, 25, 2, 5, SHADE_DARK)
            box(bd, 6, 25, 2, 4, SHADE_DARK)
            box(bd, 6, 30, 3, 1, INK)
            box(bd, 5, 29, 3, 1, INK)
        bd.point([(arm_x, 22), (arm_x + 1, 22)], fill=SKIN)
        box(cd, 5, 14, 6, 11, WHITE)                 # ropa
        box(cd, arm_x, 15, 2, 7, WHITE)              # brazo que se balancea
        whole = body.copy()
        whole.alpha_composite(clothes)
        edge = outline(whole)
        body_px, edge_px, whole_px = body.load(), edge.load(), whole.load()
        for y in range(32):
            for x in range(16):
                if whole_px[x, y][3] == 0 and edge_px[x, y][3] != 0:
                    body_px[x, y] = edge_px[x, y]
        return body, clothes

    bd.ellipse([4, 4, 11, 10], fill=HAIR)
    if view == "up":
        box(bd, 5, 8, 6, 5, HAIR)
        box(bd, 5, 13, 6, 1, SKIN)
    else:
        box(bd, 5, 8, 6, 6, SKIN)
        bd.point([(6, 10), (9, 10)], fill=INK)
    left_hand = 21 if step == 1 else (23 if step == 2 else 22)
    right_hand = 23 if step == 1 else (21 if step == 2 else 22)
    bd.point([(2, left_hand), (13, right_hand)], fill=SKIN)
    legs_front(bd, step, 25, SHADE_DARK, INK)

    box(cd, 3, 14, 10, 11, WHITE)                    # ropa
    box(cd, 2, 15, 1, left_hand - 15, WHITE)
    box(cd, 13, 15, 1, right_hand - 15, WHITE)
    if view != "up":
        box(cd, 5, 16, 6, 1, SHADE)                  # cuello

    # El contorno se calcula con las dos capas juntas y se queda en la capa del cuerpo.
    whole = body.copy()
    whole.alpha_composite(clothes)
    edge = outline(whole)
    body_px, edge_px, whole_px = body.load(), edge.load(), whole.load()
    for y in range(32):
        for x in range(16):
            if whole_px[x, y][3] == 0 and edge_px[x, y][3] != 0:
                body_px[x, y] = edge_px[x, y]
    return body, clothes


# ---------------------------------------------------------------------------
# El tutorial: el niño y la abuela (16 × 32, pies abajo al centro, mismas vistas que el panadero)
# ---------------------------------------------------------------------------

KID_SHORTS = rgba("#3E5C8A")
KID_SHOES = rgba("#D9534F")
CHEEK = rgba("#F2A7A0")
GRAY_HAIR = rgba("#DCD6CF")
GRAY_SHADE = rgba("#B3AAA0")
PLUM = rgba("#8A4F7D")
SKIRT = rgba("#4B3B5C")
GLASSES = rgba("#7A5C3E")
GLASSES_LIGHT = rgba("#B08D6B")
LENS = rgba("#E3F2FA")
STOCKING = rgba("#E9D7C3")


def kid_frame(view, step):
    """El niño del tutorial: bajito, cabeza grande y el delantal naranja de la panadería, que le queda grande."""
    img, d = canvas(16, 32)

    if view == "side":
        d.ellipse([5, 10, 11, 16], fill=HAIR)
        box(d, 5, 13, 5, 6, SKIN)                    # cara de perfil
        d.point([(4, 16)], fill=SKIN)                # nariz
        d.point([(6, 15)], fill=INK)                 # ojo
        d.point([(6, 17)], fill=CHEEK)
        box(d, 9, 12, 2, 5, HAIR)                    # nuca
        d.point([(5, 12), (6, 11), (4, 13)], fill=HAIR)   # mechones
        box(d, 5, 19, 6, 7, WHITE)                   # polera
        box(d, 4, 20, 3, 7, ORANGE)                  # delantal, del lado de adelante
        box(d, 6, 26, 4, 2, KID_SHORTS)
        arm_x = {0: 8, 1: 6, 2: 10}[step]
        box(d, arm_x, 20, 2, 3, WHITE)
        box(d, arm_x, 23, 2, 1, SKIN)
        if step == 0:
            box(d, 6, 28, 2, 2, SKIN)
            box(d, 8, 28, 2, 2, SKIN)
            box(d, 5, 30, 3, 1, KID_SHOES)
            box(d, 8, 30, 3, 1, KID_SHOES)
        elif step == 1:
            box(d, 5, 28, 2, 2, SKIN)
            box(d, 9, 28, 2, 2, SKIN)
            box(d, 4, 30, 3, 1, KID_SHOES)
            box(d, 9, 30, 3, 1, KID_SHOES)
        else:
            box(d, 7, 28, 2, 2, SKIN)
            box(d, 6, 28, 2, 1, SKIN)
            box(d, 6, 30, 3, 1, KID_SHOES)
            box(d, 5, 29, 3, 1, KID_SHOES)
        return outline(img)

    d.ellipse([4, 10, 11, 16], fill=HAIR)            # cabeza grande, pelo desordenado
    if view == "up":
        box(d, 4, 13, 8, 5, HAIR)
        box(d, 5, 18, 6, 1, SKIN)                    # cuello
    else:
        box(d, 5, 13, 6, 6, SKIN)                    # cara
        d.point([(5, 13), (8, 13), (10, 13)], fill=HAIR)   # flequillo
        d.point([(6, 15), (9, 15)], fill=INK)
        d.point([(5, 16), (10, 16)], fill=CHEEK)
        box(d, 7, 17, 2, 1, MOUTH)

    box(d, 4, 19, 8, 7, WHITE)                       # polera
    left_hand = 22 if step == 1 else (24 if step == 2 else 23)
    right_hand = 24 if step == 1 else (22 if step == 2 else 23)
    box(d, 3, 20, 1, left_hand - 20, WHITE)
    box(d, 12, 20, 1, right_hand - 20, WHITE)
    d.point([(3, left_hand), (12, right_hand)], fill=SKIN)
    box(d, 5, 26, 6, 2, KID_SHORTS)

    if view == "up":
        box(d, 4, 22, 8, 1, ORANGE)                  # tiras del delantal con su moño
        d.point([(7, 21), (8, 21), (7, 23), (8, 23)], fill=ORANGE)
    else:
        box(d, 5, 20, 6, 7, ORANGE)                  # delantal casi hasta las rodillas
        box(d, 6, 19, 4, 1, ORANGE)

    left_up = step == 1
    right_up = step == 2
    box(d, 5, 28, 2, 1 if left_up else 2, SKIN)
    box(d, 9, 28, 2, 1 if right_up else 2, SKIN)
    box(d, 4, 29 if left_up else 30, 3, 1, KID_SHOES)
    box(d, 9, 29 if right_up else 30, 3, 1, KID_SHOES)
    return outline(img)


def grandma_frame(view, step):
    """La abuela: moño gris, lentes redondos, chaleco morado y el mismo delantal naranja."""
    img, d = canvas(16, 32)

    if view == "side":
        d.ellipse([9, 1, 12, 4], fill=GRAY_HAIR)     # moño atrás
        d.point([(9, 5)], fill=GRAY_SHADE)
        d.ellipse([5, 5, 11, 11], fill=GRAY_HAIR)
        box(d, 5, 8, 5, 7, SKIN)                     # cara de perfil
        d.point([(4, 11)], fill=SKIN)                # nariz
        d.point([(4, 10), (6, 10), (7, 10), (8, 10)], fill=GLASSES_LIGHT)   # lentes y patilla
        d.point([(5, 10)], fill=INK)                 # ojo
        d.point([(6, 12)], fill=CHEEK)
        d.point([(5, 13)], fill=MOUTH)
        box(d, 9, 7, 2, 6, GRAY_HAIR)                # pelo de atrás
        d.point([(9, 3), (10, 9)], fill=GRAY_SHADE)
        box(d, 5, 24, 6, 4, SKIRT)
        box(d, 5, 15, 6, 10, PLUM)                   # chaleco
        box(d, 4, 17, 3, 9, ORANGE)                  # delantal, del lado de adelante
        arm_x = {0: 8, 1: 6, 2: 10}[step]
        box(d, arm_x, 16, 2, 6, PLUM)
        box(d, arm_x, 22, 2, 1, SKIN)
        if step == 0:
            box(d, 6, 28, 2, 2, STOCKING)
            box(d, 8, 28, 2, 2, STOCKING)
            box(d, 5, 30, 3, 1, INK)
            box(d, 8, 30, 3, 1, INK)
        elif step == 1:
            box(d, 5, 28, 2, 2, STOCKING)
            box(d, 9, 28, 2, 2, STOCKING)
            box(d, 4, 30, 3, 1, INK)
            box(d, 9, 30, 3, 1, INK)
        else:
            box(d, 7, 28, 2, 2, STOCKING)
            box(d, 6, 28, 2, 1, STOCKING)
            box(d, 6, 30, 3, 1, INK)
            box(d, 5, 29, 3, 1, INK)
        return outline(img)

    # Moño redondo arriba, separado de la cabeza por un nudo más angosto.
    box(d, 6, 1, 4, 1, GRAY_HAIR)
    box(d, 5, 2, 6, 3, GRAY_HAIR)
    box(d, 6, 5, 4, 1, GRAY_SHADE)
    box(d, 5, 6, 6, 1, GRAY_HAIR)
    box(d, 4, 7, 8, 5, GRAY_HAIR)
    d.point([(6, 2), (7, 3)], fill=WHITE)            # brillo del moño
    if view == "up":
        box(d, 5, 12, 6, 2, GRAY_HAIR)               # nuca
        d.point([(7, 8), (8, 8), (6, 10), (9, 11)], fill=GRAY_SHADE)
        box(d, 6, 14, 4, 1, SKIN)
    else:
        box(d, 5, 8, 6, 7, SKIN)                     # cara
        d.point([(5, 10), (7, 10), (8, 10), (10, 10)], fill=GLASSES_LIGHT)   # lentes redondos
        d.point([(6, 9), (9, 9)], fill=GLASSES_LIGHT)
        d.point([(6, 10), (9, 10)], fill=INK)
        d.point([(5, 12), (10, 12)], fill=CHEEK)
        d.point([(7, 13), (8, 13)], fill=MOUTH)

    box(d, 4, 24, 8, 4, SKIRT)
    box(d, 3, 15, 10, 10, PLUM)                      # chaleco
    left_hand = 21 if step == 1 else (23 if step == 2 else 22)
    right_hand = 23 if step == 1 else (21 if step == 2 else 22)
    box(d, 2, 16, 1, left_hand - 16, PLUM)
    box(d, 13, 16, 1, right_hand - 16, PLUM)
    d.point([(2, left_hand), (13, right_hand)], fill=SKIN)

    if view == "up":
        box(d, 4, 20, 8, 1, ORANGE)                  # tiras del delantal con su moño
        d.point([(7, 19), (8, 19), (7, 21), (8, 21), (6, 22), (9, 22)], fill=ORANGE)
    else:
        box(d, 5, 17, 6, 9, ORANGE)                  # delantal
        box(d, 6, 15, 4, 2, ORANGE)
        d.point([(7, 21), (8, 21)], fill=rgba("#D9761A"))   # bolsillo

    legs_front(d, step, 28, STOCKING, INK)
    return outline(img)


def grandma_face():
    """Retrato de la abuela para el cuadro de diálogo (16 × 16 más el contorno)."""
    face, d = canvas(16, 16)
    d.ellipse([1, 3, 14, 15], fill=GRAY_HAIR)        # pelo
    d.ellipse([5, 0, 10, 4], fill=GRAY_HAIR)         # moño
    d.point([(6, 4), (7, 4), (8, 4), (9, 4), (2, 9), (2, 10), (3, 12)], fill=GRAY_SHADE)
    d.ellipse([3, 5, 12, 15], fill=SKIN)             # cara
    box(d, 4, 5, 8, 2, GRAY_HAIR)                    # pelo sobre la frente
    d.point([(5, 6), (8, 6)], fill=GRAY_SHADE)
    d.rectangle([3, 8, 6, 10], outline=GLASSES, fill=LENS)   # lentes redondos
    d.rectangle([9, 8, 12, 10], outline=GLASSES, fill=LENS)
    d.point([(7, 9), (8, 9)], fill=GLASSES)
    d.point([(3, 8), (6, 8), (3, 10), (6, 10), (9, 8), (12, 8), (9, 10), (12, 10)], fill=SKIN)   # esquinas redondas
    d.point([(5, 9), (10, 9)], fill=INK)             # ojos
    d.point([(4, 12), (11, 12)], fill=CHEEK)
    d.point([(6, 13), (9, 13), (7, 14), (8, 14)], fill=MOUTH)   # sonrisa
    box(d, 3, 15, 10, 1, PLUM)                       # cuello del chaleco
    img, _ = canvas(18, 18)
    img.alpha_composite(face, (1, 1))
    return outline(img)


DIALOG_FILL = rgba("#1D1828")
DIALOG_LINE = rgba("#4A4060")


def dialog():
    """Ventana de diálogo al estilo de los RPG de 16 bits: borde claro redondeado y fondo oscuro.
    Se usa en 9 partes (borde de 4 px)."""
    img, d = canvas(12, 12)
    box(d, 1, 0, 10, 12, INK)
    box(d, 0, 1, 12, 10, INK)
    box(d, 2, 1, 8, 10, CREAM)
    box(d, 1, 2, 10, 8, CREAM)
    box(d, 3, 3, 6, 6, DIALOG_LINE)                  # línea fina por dentro del borde
    box(d, 4, 4, 4, 4, DIALOG_FILL)
    return img


def ui_next():
    """Triángulo que parpadea al terminar de escribir: toca para seguir."""
    img, d = canvas(7, 4)
    box(d, 0, 0, 7, 1, WHITE)
    box(d, 1, 1, 5, 1, WHITE)
    box(d, 2, 2, 3, 1, WHITE)
    d.point([(3, 3)], fill=WHITE)
    return img


# ---------------------------------------------------------------------------
# Ajustes: engranaje e íconos de música, efectos, vibración e idioma (12 × 12)
# ---------------------------------------------------------------------------

ICON_OFF = rgba("#B8AE9C")


GEAR = [
    ".....XX.....",
    ".XX..XX..XX.",
    ".XXXXXXXXXX.",
    "..XXX..XXX..",
    "..XX....XX..",
    "XXXX....XXXX",
    "XXXX....XXXX",
    "..XX....XX..",
    "..XXX..XXX..",
    ".XXXXXXXXXX.",
    ".XX..XX..XX.",
    ".....XX.....",
]


def ui_gear():
    """Engranaje de los ajustes, claro para ir sobre el botón oscuro (llega al borde: sin contorno)."""
    img, d = canvas(12, 12)
    px = img.load()
    for y, row in enumerate(GEAR):
        for x, c in enumerate(row):
            if c == "X":
                px[x, y] = CREAM if x + y < 13 else rgba("#E9D9B8")   # la mitad de abajo, un poco en sombra
    return img


def slash(img):
    """Raya roja de "apagado", encima del dibujo ya contorneado."""
    d = ImageDraw.Draw(img)
    d.line([10, 1, 1, 10], fill=RED)
    d.line([10, 2, 2, 10], fill=rgba("#A93A36"))
    return img


def icon_music(off=False):
    """Nota musical (corchea)."""
    img, d = canvas(12, 12)
    color = ICON_OFF if off else ORANGE
    box(d, 6, 1, 1, 7, color)               # plica
    box(d, 7, 1, 2, 1, color)               # bandera
    box(d, 8, 2, 2, 1, color)
    d.point([(9, 3)], fill=color)
    d.ellipse([2, 6, 6, 9], fill=color)     # cabeza
    d.point([(3, 7)], fill=WHITE if off else GOLD_HI)
    img = outline(img)
    return slash(img) if off else img


def icon_sound(off=False):
    """Parlante con ondas (o con raya si está apagado)."""
    img, d = canvas(12, 12)
    color = ICON_OFF if off else ORANGE
    box(d, 1, 4, 2, 4, color)                       # caja
    d.polygon([(3, 4), (6, 1), (6, 10), (3, 7)], fill=color)
    img = outline(img)
    if off:
        return slash(img)
    d = ImageDraw.Draw(img)
    d.point([(8, 4), (9, 5), (9, 6), (8, 7)], fill=INK)                                # onda corta
    d.point([(9, 2), (10, 3), (11, 4), (11, 5), (11, 6), (11, 7), (10, 8), (9, 9)], fill=INK)   # onda larga
    return img


def icon_vibration(off=False):
    """Teléfono vibrando: rayitas a los lados."""
    img, d = canvas(12, 12)
    color = ICON_OFF if off else ORANGE
    box(d, 4, 1, 4, 10, color)
    box(d, 5, 2, 2, 6, rgba("#E8E2D6") if off else WHITE)        # pantalla
    d.point([(5, 9), (6, 9)], fill=INK)                           # botón
    img = outline(img)
    if off:
        return slash(img)
    d = ImageDraw.Draw(img)
    d.point([(1, 3), (0, 4), (1, 5), (0, 6), (1, 7)], fill=INK)
    d.point([(10, 3), (11, 4), (10, 5), (11, 6), (10, 7)], fill=INK)
    return img


def icon_language():
    """Globo terráqueo: el idioma."""
    img, d = canvas(12, 12)
    d.ellipse([1, 1, 10, 10], fill=WATER)
    d.ellipse([3, 1, 8, 10], outline=rgba("#3E86B5"))      # meridiano
    box(d, 1, 5, 10, 1, rgba("#3E86B5"))                   # ecuador
    box(d, 5, 1, 1, 10, rgba("#3E86B5"))
    d.point([(3, 3), (4, 3), (7, 7), (8, 7), (7, 8)], fill=GREEN)   # tierra
    return outline(img)


# ---------------------------------------------------------------------------
# Partículas y gestos para el game feel (pequeños, en blanco para teñirlos desde el juego)
# ---------------------------------------------------------------------------

def p_spark():
    img, d = canvas(5, 5)
    d.point([(2, 0), (2, 1), (0, 2), (1, 2), (2, 2), (3, 2), (4, 2), (2, 3), (2, 4)], fill=WHITE)
    return img


def p_dust():
    img, d = canvas(4, 4)
    box(d, 1, 0, 2, 4, WHITE)
    box(d, 0, 1, 4, 2, WHITE)
    return img


def p_bubble():
    img, d = canvas(6, 6)
    d.ellipse([0, 0, 5, 5], outline=WHITE)
    d.point([(2, 1)], fill=WHITE)
    return img


def p_pixel():
    img, d = canvas(2, 2, WHITE)
    return img


def emote_heart():
    img, d = canvas(9, 8)
    d.point([(1, 1), (2, 1), (5, 1), (6, 1)], fill=rgba("#FF6B81"))
    box(d, 0, 2, 8, 2, rgba("#FF6B81"))
    box(d, 1, 4, 6, 1, rgba("#FF6B81"))
    box(d, 2, 5, 4, 1, rgba("#FF6B81"))
    d.point([(3, 6), (4, 6)], fill=rgba("#FF6B81"))
    d.point([(1, 2), (2, 2)], fill=rgba("#FFC2CC"))
    return outline(img)


def emote_note():
    """Nota musical: el cliente se va contento."""
    img, d = canvas(8, 10)
    box(d, 4, 1, 1, 6, INK)
    box(d, 5, 1, 2, 1, INK)
    box(d, 6, 2, 1, 1, INK)
    d.ellipse([1, 6, 4, 8], fill=INK)
    return img


def shadow():
    """Sombra ovalada bajo los personajes."""
    img = Image.new("RGBA", (14, 5), CLEAR)
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 13, 4], fill=(40, 24, 14, 80))
    return img


def crown():
    img, d = canvas(12, 9)
    box(d, 2, 4, 8, 3, GOLD)
    d.point([(2, 3), (2, 2), (5, 3), (6, 3), (5, 2), (6, 2), (5, 1), (9, 3), (9, 2)], fill=GOLD)
    d.point([(3, 5), (8, 5)], fill=RED)
    d.point([(5, 5), (6, 5)], fill=GOLD_HI)
    return outline(img)


# ---------------------------------------------------------------------------
# Objetos
# ---------------------------------------------------------------------------

def dough():
    img, d = canvas(12, 10)
    d.ellipse([1, 2, 10, 8], fill=rgba("#F3E2C0"))
    d.ellipse([3, 3, 6, 5], fill=rgba("#FFF6E0"))
    return outline(img)


def dough_fermented():
    img, d = canvas(14, 12)
    d.ellipse([1, 1, 12, 10], fill=rgba("#F7E8C6"))
    d.ellipse([3, 2, 7, 5], fill=rgba("#FFFAEA"))
    d.point([(9, 7), (5, 8)], fill=rgba("#E0CDA0"))
    return outline(img)


def dough_spoiled():
    img, d = canvas(14, 12)
    d.ellipse([1, 2, 12, 10], fill=rgba("#A9AE8A"))
    d.point([(4, 5), (8, 7), (9, 4), (6, 8)], fill=rgba("#6E7354"))
    return outline(img)


def tray():
    img, d = canvas(18, 12)
    box(d, 1, 2, 16, 8, STEEL)
    box(d, 2, 3, 14, 6, STEEL_DARK)
    box(d, 2, 3, 14, 1, STEEL_HI)
    return outline(img)


def tray_buns():
    """Seis bollos en blanco y gris para teñirlos según receta y cocción; va encima de 'tray'."""
    img, d = canvas(18, 12)
    for row in range(2):
        for col in range(3):
            x = 3 + col * 4
            y = 3 + row * 3
            box(d, x, y, 3, 2, WHITE)
            d.point([(x + 2, y + 1)], fill=SHADE)
    return img


def bread():
    """Bollo con la espiral del logo, en blanco y gris para teñirlo con el color de la receta."""
    img, d = canvas(10, 10)
    d.ellipse([1, 1, 8, 8], fill=WHITE)
    d.arc([2, 2, 7, 7], 200, 60, fill=SHADE_DARK)
    d.point([(4, 4), (5, 5)], fill=SHADE_DARK)
    d.point([(3, 3)], fill=WHITE)
    d.arc([1, 1, 8, 8], 20, 150, fill=SHADE)
    return outline(img)


def bag():
    img, d = canvas(12, 13)
    box(d, 2, 3, 8, 9, rgba("#D9A066"))
    box(d, 2, 3, 8, 2, rgba("#C08A52"))
    d.line([4, 1, 4, 3], fill=rgba("#8A5A2B"))
    d.line([7, 1, 7, 3], fill=rgba("#8A5A2B"))
    d.line([4, 1, 7, 1], fill=rgba("#8A5A2B"))
    d.ellipse([4, 6, 7, 9], outline=ORANGE)
    return outline(img)


def smoke():
    img, d = canvas(14, 14)
    d.ellipse([1, 6, 7, 12], fill=rgba("#6B6B6B", 200))
    d.ellipse([5, 2, 12, 9], fill=rgba("#8A8A8A", 200))
    d.ellipse([3, 4, 8, 9], fill=rgba("#A0A0A0", 180))
    return img


def arrow():
    img, d = canvas(14, 16)
    box(d, 5, 1, 4, 8, WHITE)
    d.polygon([(2, 8), (11, 8), (7, 13), (6, 13)], fill=WHITE)
    return outline(img)


def lamp():
    img, d = canvas(12, 12)
    d.line([6, 0, 6, 3], fill=INK)
    d.polygon([(2, 8), (9, 8), (7, 3), (4, 3)], fill=ORANGE)
    box(d, 4, 9, 4, 2, rgba("#FFE9A8"))
    return outline(img)


def sack():
    """Saco de ingrediente en blanco para teñirlo con el color del ingrediente."""
    img, d = canvas(11, 12)
    d.ellipse([1, 3, 9, 10], fill=WHITE)
    box(d, 3, 1, 5, 3, WHITE)
    box(d, 3, 3, 5, 1, SHADE_DARK)
    d.point([(3, 7), (6, 8)], fill=SHADE)
    return outline(img)


def coin():
    img, d = canvas(10, 10)
    d.ellipse([1, 1, 8, 8], fill=GOLD)
    d.ellipse([3, 3, 6, 6], outline=rgba("#C98A1E"))
    d.point([(3, 2), (2, 3)], fill=GOLD_HI)
    return outline(img)


def star(fill):
    img, d = canvas(11, 11)
    points = []
    for i in range(10):
        radius = 4.6 if i % 2 == 0 else 2.0
        angle = -math.pi / 2 + i * math.pi / 5
        points.append((5 + radius * math.cos(angle), 5.3 + radius * math.sin(angle)))
    d.polygon(points, fill=fill)
    return outline(img)


def face(fill, angry):
    img, d = canvas(11, 11)
    d.ellipse([1, 1, 9, 9], fill=fill)
    if angry:
        d.line([3, 3, 4, 4], fill=INK)
        d.line([7, 3, 6, 4], fill=INK)
        d.line([3, 7, 7, 7], fill=INK)
    else:
        d.point([(3, 4), (7, 4)], fill=INK)
        d.line([4, 7, 6, 7], fill=INK)
    return outline(img)


def tray_icon(dirty):
    img, d = canvas(12, 9)
    box(d, 1, 2, 10, 5, STEEL)
    box(d, 2, 3, 8, 3, STEEL_DARK)
    if dirty:
        d.point([(3, 4), (6, 3), (8, 5), (5, 5)], fill=rgba("#6E5A3A"))
    else:
        box(d, 2, 3, 8, 1, STEEL_HI)
    return outline(img)


KATAKANA = {
    "shi": ["X......", ".X....X", ".....X.", "X...X..", ".X.X...", "..X....", "XX....."],
    "yo":  [".......", ".......", ".XXXX..", "....X..", "..XXX..", "....X..", ".XXXX.."],
    "ku":  ["..X....", "..XXXX.", ".X...X.", "X...X..", "...X...", "..X....", ".X....."],
    "pa":  [".....XX", ".X...XX", ".X.X...", ".X..X..", "X...X..", "X....X.", "X....X."],
    "n":   ["X......", ".X....X", ".....X.", "....X..", "...X...", "..X....", "XX....."],
}


def sign():
    """Letrero de madera con ショクパン en katakana."""
    img, d = canvas(52, 13)
    box(d, 0, 0, 52, 13, WOOD_MID, INK)
    box(d, 1, 1, 50, 1, WOOD)
    x = 5
    for key in ("shi", "yo", "ku", "pa", "n"):
        for row, line in enumerate(KATAKANA[key]):
            for col, ch in enumerate(line):
                if ch == "X":
                    d.point([(x + col, 3 + row)], fill=CREAM)
        x += 9
    return img


def noren():
    """Cortina noren de la entrada, con la espiral del logo."""
    img, d = canvas(64, 16)
    box(d, 0, 0, 64, 3, WOOD_DARK, INK)
    for i in range(4):
        x = 1 + i * 16
        box(d, x, 3, 14, 12, NAVY)
        box(d, x, 14, 14, 1, rgba("#243150"))
        d.ellipse([x + 3, 5, x + 10, 12], outline=CREAM)
        d.point([(x + 6, 8), (x + 7, 9)], fill=CREAM)
    return img


# ---------------------------------------------------------------------------
# Panes por receta (16 × 16). El GDD pide panes "más grandes de lo realista, con la forma de
# bollo y la espiral del logo, para distinguir cada receta de un vistazo": todos comparten el
# bollo con espiral y cada receta tiene su color y su detalle (relleno, queso, chorizo...).
# ---------------------------------------------------------------------------

# Cuerpo del bollo: fila -> (desde, hasta), sin contorno (el contorno se agrega al final).
BUN_ROWS = {
    4: [(5, 10)], 5: [(3, 12)], 6: [(2, 13)], 7: [(2, 13)], 8: [(2, 13)], 9: [(2, 13)],
    10: [(2, 13)], 11: [(2, 13)], 12: [(2, 13)], 13: [(3, 12)],
}

# Bollo alargado (Shoripán y Tableño).
ROLL_ROWS = {
    6: [(4, 11)], 7: [(3, 12)], 8: [(3, 12)], 9: [(3, 12)], 10: [(3, 12)], 11: [(3, 12)], 12: [(4, 11)],
}

# Molde familiar: tres lomos arriba, como el shokupan de 450 g.
FAMILIAR_ROWS = {
    2: [(2, 4), (7, 8), (11, 13)], 3: [(1, 5), (6, 9), (10, 14)], 4: [(1, 14)], 5: [(1, 14)], 6: [(1, 14)],
    7: [(1, 14)], 8: [(1, 14)], 9: [(1, 14)], 10: [(1, 14)], 11: [(1, 14)], 12: [(1, 14)], 13: [(2, 13)],
}

SPIRAL = [            # la espiral del logo
    "..ww.",
    ".w..w",
    "w.w.w",
    "w..w.",
    ".ww..",
]

MINI_SPIRAL = [
    ".ww",
    "w.w",
    "ww.",
]

WHITE_BREAD = {"C": rgba("#FFF6DE"), "c": rgba("#F5E1B3"), "d": rgba("#DDBB82"), "h": WHITE}


def paint(px, rows, shade):
    """Pinta el cuerpo fila por fila; shade(y) da el color de cada fila (claro arriba, oscuro abajo)."""
    for y, spans in rows.items():
        for x0, x1 in spans:
            for x in range(x0, x1 + 1):
                px[x, y] = shade(y)


def stamp(px, pattern, ox, oy, colors):
    for dy, line in enumerate(pattern):
        for dx, ch in enumerate(line):
            if ch in colors:
                px[ox + dx, oy + dy] = colors[ch]


def dot(px, colors, ch, points):
    for x, y in points:
        px[x, y] = colors[ch]


def bun_base(colors, rows=None, light_until=5, mid_until=10):
    img = Image.new("RGBA", (16, 16), CLEAR)
    px = img.load()
    paint(px, rows or BUN_ROWS,
          lambda y: colors["C"] if y <= light_until else (colors["c"] if y <= mid_until else colors["d"]))
    return img, px


def bread_shokupan():
    k = {"C": rgba("#F7C873"), "c": rgba("#E9A54A"), "d": rgba("#BD7428"), "w": rgba("#FFF1CF"), "h": WHITE}
    img, px = bun_base(k)
    dot(px, k, "h", [(5, 5), (6, 5), (4, 6)])
    stamp(px, SPIRAL, 5, 7, k)
    return outline(img)


def sando(filling_rows, spiral=True):
    """Pan blanco partido con el relleno a la vista (los sandos)."""
    k = dict(WHITE_BREAD)
    img, px = bun_base(k)
    dot(px, k, "h", [(5, 5), (6, 5), (4, 6)])
    if spiral:
        stamp(px, MINI_SPIRAL, 9, 5, {"w": rgba("#E9B866")})
    for y, (colors, pattern) in filling_rows.items():
        for x in range(1, 15):
            ch = pattern[x] if x < len(pattern) else "."
            if ch in colors:
                px[x, y] = colors[ch]
    return img, px


def bread_tamago():
    y = rgba("#FFD23A")
    Y = rgba("#EDA912")
    e = rgba("#FFF8DC")
    img, px = sando({
        8: ({"y": y, "e": e}, ".yyyeyyyyyeyyyy."),
        9: ({"y": y, "e": e}, ".yeyyyyeyyyyyey."),
        10: ({"Y": Y}, ".YYYYYYYYYYYYYY."),
    })
    return outline(img)


def bread_canela():
    k = {"C": rgba("#D88B4A"), "c": rgba("#B5652A"), "d": rgba("#80401A"), "w": rgba("#5E2A10"), "h": rgba("#F2B27A")}
    img, px = bun_base(k)
    stamp(px, SPIRAL, 5, 7, k)
    icing = {"i": WHITE}
    stamp(px, ["ii..ii..ii", "..ii..ii.."], 3, 5, icing)   # glaseado en zigzag
    dot(px, k, "h", [(5, 4), (6, 4)])
    return outline(img)


def bread_anko():
    k = {"C": rgba("#F2B06A"), "c": rgba("#D98F4A"), "d": rgba("#A3602A"), "a": rgba("#5A2036"),
         "A": rgba("#8A3A55"), "b": rgba("#2B1B10"), "h": WHITE}
    img, px = bun_base(k)
    stamp(px, [".AAA.", "aaaaa", "aaAaa", "aaaaa", ".aaa."], 5, 7, k)   # relleno de anko a la vista
    stamp(px, SPIRAL, 5, 7, {"w": rgba("#2E0F1C")})
    dot(px, k, "b", [(6, 4), (9, 4), (5, 5), (8, 5), (11, 5)])     # ajonjolí
    dot(px, k, "h", [(7, 4), (4, 6)])
    return outline(img)


def bread_queso():
    k = {"C": rgba("#F7C873"), "c": rgba("#E9A54A"), "d": rgba("#BD7428"), "w": rgba("#FFF1CF"),
         "q": rgba("#FFD84D"), "Q": rgba("#E5A21A"), "h": rgba("#FFF6B8")}
    img, px = bun_base(k)
    stamp(px, SPIRAL, 5, 8, k)
    # Queso derretido por encima, con gotas que caen por el frente.
    for y, (x0, x1) in {4: (5, 10), 5: (3, 12), 6: (2, 13)}.items():
        for x in range(x0, x1 + 1):
            px[x, y] = k["q"]
    dot(px, k, "q", [(3, 7), (3, 8), (6, 7), (9, 7), (9, 8), (9, 9), (12, 7)])
    dot(px, k, "Q", [(3, 9), (6, 8), (9, 10), (12, 8), (2, 7), (13, 7)])
    dot(px, k, "h", [(5, 5), (6, 5), (7, 4)])
    return outline(img)


def bread_matcha():
    k = {"C": rgba("#AFD171"), "c": rgba("#7FA84A"), "d": rgba("#557A2E"), "w": rgba("#EDF8CF"), "h": rgba("#F4FFE4")}
    img, px = bun_base(k)
    dot(px, k, "h", [(5, 5), (6, 5), (4, 6)])
    stamp(px, SPIRAL, 5, 7, k)
    return outline(img)


def roll(crust, sausage, sausage_dark, sausage_hi):
    """Bollo alargado con el chorizo asomando por los dos lados y por la abertura de arriba."""
    img, px = bun_base(crust, ROLL_ROWS, light_until=7, mid_until=10)
    s = {"r": sausage, "R": sausage_dark, "h": sausage_hi}
    for x in (1, 2, 13, 14):
        px[x, 8] = s["h"]
        px[x, 9] = s["r"]
        px[x, 10] = s["R"]
    for x in range(5, 11):
        px[x, 7] = s["r"]
    for x in range(6, 10):
        px[x, 6] = s["R"]
    dot(px, s, "h", [(6, 7), (7, 7)])
    stamp(px, MINI_SPIRAL, 7, 9, {"w": crust["w"]})
    return outline(img)


def bread_shoripan():
    crust = {"C": rgba("#F2B865"), "c": rgba("#D9963F"), "d": rgba("#A3672A"), "w": rgba("#FFE9C2")}
    return roll(crust, rgba("#C8443A"), rgba("#8E2B22"), rgba("#F07A6A"))


def bread_tableno():
    crust = {"C": rgba("#D99A5A"), "c": rgba("#B5763A"), "d": rgba("#80501F"), "w": rgba("#F5D9AE")}
    return roll(crust, rgba("#8E2B22"), rgba("#561510"), rgba("#C24A3E"))


def bread_katsu():
    g = rgba("#8CCF5A")
    k = rgba("#C9813A")
    K = rgba("#8A4F1C")
    img, px = sando({
        8: ({"g": g}, ".gggggggggggggg."),
        9: ({"k": k, "K": K}, ".kKkkKkkKkkKkkk."),
        10: ({"k": k, "K": K}, ".kkKkkKkkKkkKkk."),
    })
    return outline(img)


def bread_fruit():
    f = rgba("#FFF2E2")
    p = rgba("#EBC9B4")
    s = rgba("#E8384F")
    S = rgba("#FF8FA3")
    x = rgba("#7CC24F")
    X = rgba("#2E4A1A")
    img, px = sando({
        8: ({"f": f, "s": s, "S": S, "x": x}, ".fSsfffxxfffSsf."),
        9: ({"f": f, "s": s, "x": x, "X": X}, ".fssffxXxffffssf"[:15] + "."),
        10: ({"p": p}, ".pppppppppppppp."),
    })
    return outline(img)


def bread_familiar():
    k = {"C": rgba("#F7C873"), "c": rgba("#E9A54A"), "d": rgba("#BD7428"), "w": rgba("#FFF1CF"), "h": WHITE}
    img, px = bun_base(k, FAMILIAR_ROWS, light_until=5, mid_until=10)
    dot(px, k, "h", [(2, 3), (3, 2), (7, 2), (8, 3), (11, 3), (12, 2)])
    stamp(px, SPIRAL, 5, 7, k)
    # Valles entre los tres lomos.
    dot(px, k, "d", [(5, 3), (10, 3), (5, 4), (10, 4)])
    return outline(img)


BREADS = {
    "bread_shokupan": bread_shokupan,
    "bread_tamago": bread_tamago,
    "bread_canela": bread_canela,
    "bread_anko": bread_anko,
    "bread_queso": bread_queso,
    "bread_matcha": bread_matcha,
    "bread_shoripan": bread_shoripan,
    "bread_katsu": bread_katsu,
    "bread_tableno": bread_tableno,
    "bread_fruit": bread_fruit,
    "bread_familiar": bread_familiar,
}


# Rellenos de la plancha (12 × 8), ya cocidos.
def filling_sausage(base, dark, hi):
    img = Image.new("RGBA", (12, 8), CLEAR)
    px = img.load()
    rows = {2: (3, 8), 3: (2, 9), 4: (1, 10), 5: (2, 9)}
    for y, (x0, x1) in rows.items():
        for x in range(x0, x1 + 1):
            px[x, y] = base if y < 5 else dark
    for x in (3, 4, 5):
        px[x, 3] = hi
    for x in (4, 7):                     # marcas de la plancha
        px[x, 4] = dark
        px[x + 1, 3] = dark
    return outline(img)


def filling_chorizo():
    return filling_sausage(rgba("#C8443A"), rgba("#7E2219"), rgba("#F07A6A"))


def filling_chorizo_tableno():
    return filling_sausage(rgba("#8E2B22"), rgba("#4E120D"), rgba("#C24A3E"))


def filling_chuleta():
    img = Image.new("RGBA", (12, 8), CLEAR)
    px = img.load()
    rows = {1: (3, 9), 2: (2, 10), 3: (1, 10), 4: (1, 10), 5: (2, 10), 6: (3, 8)}
    base, crumb, hi = rgba("#C9813A"), rgba("#8A4F1C"), rgba("#EBB06A")
    for y, (x0, x1) in rows.items():
        for x in range(x0, x1 + 1):
            px[x, y] = crumb if (x + y) % 3 == 0 else base
    for x in (3, 4, 5, 6):
        px[x, 2] = hi
    return outline(img)


# ---------------------------------------------------------------------------
# Interfaz (bordes suaves, fuera del estilo pixel, como pide el GDD para los anillos)
# ---------------------------------------------------------------------------

def smooth(size, draw, scale=8):
    big = Image.new("L", (size * scale, size * scale), 0)
    draw(ImageDraw.Draw(big), scale)
    mask = big.resize((size, size), Image.LANCZOS)
    img = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    img.putalpha(mask)
    return img


def ring(outer, inner, size=64):
    def draw(d, s):
        c = size * s / 2
        d.ellipse([c - outer * s, c - outer * s, c + outer * s, c + outer * s], fill=255)
        d.ellipse([c - inner * s, c - inner * s, c + inner * s, c + inner * s], fill=0)
    return smooth(size, draw)


def circle(size=64):
    def draw(d, s):
        d.ellipse([1 * s, 1 * s, (size - 1) * s, (size - 1) * s], fill=255)
    return smooth(size, draw)


def rounded(size, radius):
    def draw(d, s):
        d.rounded_rectangle([0, 0, size * s - 1, size * s - 1], radius=radius * s, fill=255)
    return smooth(size, draw)


def white():
    return Image.new("RGBA", (4, 4), (255, 255, 255, 255))


# ---------------------------------------------------------------------------

PIXEL = {
    "floor": floor, "wall": wall, "street": street,
    "st_kneading": st_kneading, "st_matcha": st_matcha, "st_board": st_board, "st_fermenter": st_fermenter,
    "st_oven": st_oven, "st_griddle": st_griddle, "st_sink": st_sink, "st_phone": st_phone, "st_trash": st_trash,
    "st_vitrina": st_vitrina, "st_counter": st_counter, "shelf": shelf,
    "filling_chorizo": filling_chorizo, "filling_chuleta": filling_chuleta,
    "filling_chorizo_tableno": filling_chorizo_tableno,
    "p_spark": p_spark, "p_dust": p_dust, "p_bubble": p_bubble, "p_pixel": p_pixel,
    "emote_heart": emote_heart, "emote_note": emote_note, "shadow": shadow,
    "baker": baker, "customer": customer, "crown": crown,
    "dough": dough, "dough_fermented": dough_fermented, "dough_spoiled": dough_spoiled,
    "tray": tray, "tray_buns": tray_buns, "bread": bread, "bag": bag,
    "smoke": smoke, "arrow": arrow, "lamp": lamp, "sack": sack, "coin": coin,
    "star": lambda: star(GOLD), "star_off": lambda: star(rgba("#8E8778")),
    "face_lost": lambda: face(RED, True), "face_empty": lambda: face(rgba("#CFC6B4"), False),
    "tray_clean": lambda: tray_icon(False), "tray_dirty": lambda: tray_icon(True),
    "sign": sign, "noren": noren,
    "grandma_face": grandma_face, "dialog": dialog, "ui_next": ui_next,
    "ui_gear": ui_gear, "icon_music": icon_music, "icon_music_off": lambda: icon_music(True),
    "icon_sound": icon_sound, "icon_sound_off": lambda: icon_sound(True),
    "icon_vibration": icon_vibration, "icon_vibration_off": lambda: icon_vibration(True),
    "icon_language": icon_language,
}

UI = {
    "ring": lambda: ring(29, 21),
    "ring_back": lambda: ring(31, 19),
    "circle": circle,
    "panel": lambda: rounded(32, 9),
    "bubble": lambda: rounded(24, 7),
    "white": white,
}


def generate():
    sprites = {}
    for name, make in PIXEL.items():
        sprites[name] = save(make(), "Pixel", name)
    for name, make in BREADS.items():
        sprites[name] = save(make(), "Pixel", name)
    for view in ("down", "up", "side"):
        for step in range(3):
            name = "baker_%s_%d" % (view, step)
            sprites[name] = save(baker_frame(view, step), "Pixel", name)
            name = "kid_%s_%d" % (view, step)
            sprites[name] = save(kid_frame(view, step), "Pixel", name)
            name = "grandma_%s_%d" % (view, step)
            sprites[name] = save(grandma_frame(view, step), "Pixel", name)
    for view in ("down", "up", "side"):
        for step in range(3):
            body, clothes = customer_layers(view, step)
            name = "customer_%s_%d" % (view, step)
            sprites[name] = save(body, "Pixel", name)
            sprites[name + "_ropa"] = save(clothes, "Pixel", name + "_ropa")
    for name, make in UI.items():
        sprites[name] = save(make(), "UI", name)
    # El sprite viejo de la mesa de moldeado por receta ya no se usa.
    old = os.path.join(OUT, "Pixel", "st_shaping.png")
    if os.path.exists(old):
        os.remove(old)
        if os.path.exists(old + ".meta"):
            os.remove(old + ".meta")
    print("sprites:", len(sprites), "->", OUT)
    return sprites


def walk_sheet(sprites, path, scale=8):
    """Hoja de la caminata: panadero, niño y abuela (abajo, arriba, perfil), clientes teñidos y el retrato."""
    sheet = Image.new("RGBA", (9 * 18 + 2, 4 * 34 + 2), rgba("#F0CC95"))
    for row, who in enumerate(("baker", "kid", "grandma")):
        x = 2
        for view in ("down", "up", "side"):
            for step in range(3):
                sheet.alpha_composite(sprites["%s_%s_%d" % (who, view, step)], (x, 2 + row * 34))
                x += 18
    x = 2
    for view in ("down", "up", "side"):
        for step in range(3):
            frame = sprites["customer_%s_%d" % (view, step)].copy()
            frame.alpha_composite(tint(sprites["customer_%s_%d_ropa" % (view, step)], "#7FB2E5"))
            sheet.alpha_composite(frame, (x, 2 + 3 * 34))
            x += 18
    sheet.resize((sheet.width * scale, sheet.height * scale), Image.NEAREST).save(path)
    print("hoja de caminata:", path)


def bread_sheet(sprites, path, scale=8):
    """Hoja de contacto de los panes, para revisarlos de cerca."""
    names = list(BREADS.keys())
    cols = 6
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * 20, rows * 20), rgba("#FDF6E3"))
    for i, name in enumerate(names):
        sheet.alpha_composite(sprites[name], ((i % cols) * 20 + 2, (i // cols) * 20 + 2))
    sheet.resize((sheet.width * scale, sheet.height * scale), Image.NEAREST).save(path)
    print("hoja de panes:", path)


def tint(img, hex_color):
    r, g, b, _ = rgba(hex_color)
    tinted = img.copy()
    px = tinted.load()
    for y in range(img.size[1]):
        for x in range(img.size[0]):
            pr, pg, pb, pa = px[x, y]
            px[x, y] = (pr * r // 255, pg * g // 255, pb * b // 255, pa)
    return tinted


def preview(sprites, path, scale=3):
    """Vista previa de la pantalla base de 180 × 320 con la distribución de KitchenLayout."""
    screen = Image.new("RGBA", (180, 320), rgba("#2B1A10"))

    def tile(name, x0, y0, x1, y1):
        t = sprites[name]
        for y in range(y0, y1, 16):
            for x in range(x0, x1, 16):
                screen.alpha_composite(t.crop((0, 0, min(16, x1 - x), min(16, y1 - y))), (x, y))

    def put(name, x, y, color=None):
        img = sprites[name] if color is None else tint(sprites[name], color)
        screen.alpha_composite(img, (int(x), int(y)))

    tile("wall", 0, 0, 180, 74)
    tile("floor", 0, 74, 180, 244)
    tile("street", 0, 244, 180, 320)

    # Misma distribución que KitchenLayout.CreateDefault.
    put("sign", 4, 28)
    put("st_kneading", 30, 46)
    put("st_matcha", 58, 46)
    put("shelf", 76, 43)
    for i, bread_name in enumerate(["bread_shokupan", "bread_tamago", "bread_canela", "bread_shoripan"]):
        put("st_board", 76 + 16 * i, 46)
        put(bread_name, 76 + 16 * i, 28)
    put("st_fermenter", 6, 98)
    put("st_sink", 6, 138)
    put("st_phone", 6, 180)
    put("st_griddle", 150, 96)
    put("filling_chorizo", 156, 99)
    put("st_oven", 150, 128)
    put("st_trash", 150, 168)
    put("st_vitrina", 8, 226)
    put("st_counter", 108, 226)
    put("noren", 58, 304)

    for i, bread_name in enumerate(["bread_shokupan", "bread_tamago", "bread_canela", "bread_queso", "bread_matcha"]):
        put(bread_name, 12 + i * 18, 227)

    put("baker", 90 - 8, 150 - 31)
    for i, (x, color) in enumerate([(138, "#BFE3FF"), (102, "#FFD0D0"), (66, "#D8F5C8"), (30, "#F5E1FF")]):
        put("customer", x - 8, 314 - 31, color)
    put("crown", 66 - 6, 314 - 39)

    big = screen.resize((180 * scale, 320 * scale), Image.NEAREST)
    big.save(path)
    print("vista previa:", path)


if __name__ == "__main__":
    made = generate()
    if "--preview" in sys.argv:
        preview(made, sys.argv[sys.argv.index("--preview") + 1])
    if "--sheet" in sys.argv:
        bread_sheet(made, sys.argv[sys.argv.index("--sheet") + 1])
    if "--walk" in sys.argv:
        walk_sheet(made, sys.argv[sys.argv.index("--walk") + 1])
