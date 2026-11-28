# Dibuja el ícono de Salto Arcoíris (sin librerías externas) y lo guarda como PNG.
import math, zlib, struct, sys, os

def hexc(h):
    h = h.lstrip('#'); return (int(h[0:2],16), int(h[2:4],16), int(h[4:6],16))

ARCO = [hexc(c) for c in ["#ff006e","#fb5607","#ffbe0b","#06d6a0","#3a86ff","#8338ec"]]
CIELO = [hexc("#4cc9f0"), hexc("#a0e7ff"), hexc("#ffe66d")]
CUERPO, BRILLO, OSCURO = hexc("#ff006e"), hexc("#ff5c9d"), hexc("#3a0d3f")
AMARILLO, NARANJA, BLANCO = hexc("#ffbe0b"), hexc("#fb5607"), (255,255,255)
SUELO, PASTO = hexc("#7b2cbf"), hexc("#06d6a0")

def lerp(a,b,t): return tuple(a[i]+(b[i]-a[i])*t for i in range(3))
def mezcla(base, col, a):
    # base: (r,g,b,a) premultiplicado simple sobre "over"
    br,bg,bb,ba = base
    na = a + ba*(1-a)
    if na <= 0: return (0,0,0,0)
    return ((col[0]*a + br*ba*(1-a))/na, (col[1]*a + bg*ba*(1-a))/na, (col[2]*a + bb*ba*(1-a))/na, na)

def cob(d): return max(0.0, min(1.0, d + 0.5))   # cobertura con antialias (d = distancia hacia adentro)

# estrella de 5 puntas
def puntas(cx, cy, r):
    p = []
    for i in range(10):
        a = -math.pi/2 + i*math.pi/5
        rr = r if i % 2 == 0 else r*0.44
        p.append((cx + math.cos(a)*rr, cy + math.sin(a)*rr))
    return p

def dist_seg(px,py,ax,ay,bx,by):
    dx,dy = bx-ax, by-ay
    t = max(0,min(1,((px-ax)*dx+(py-ay)*dy)/(dx*dx+dy*dy)))
    return math.hypot(px-ax-t*dx, py-ay-t*dy)

def dentro(px,py,poly):
    d = False; j = len(poly)-1
    for i in range(len(poly)):
        xi,yi = poly[i]; xj,yj = poly[j]
        if (yi>py) != (yj>py) and px < (xj-xi)*(py-yi)/(yj-yi)+xi: d = not d
        j = i
    return d

def sdf_poly(px,py,poly):
    m = min(dist_seg(px,py,*poly[i],*poly[(i+1)%len(poly)]) for i in range(len(poly)))
    return m if dentro(px,py,poly) else -m

def render(N, fondo=True, frente=True, escala=1.0):
    s = N/1024.0
    c = 512*s
    def T(x,y,r=None):   # coordenadas del diseño (0..1024) -> píxeles, con escala para el ícono adaptable
        X = c + (x-512)*s*escala; Y = c + (y-512)*s*escala
        return (X,Y) if r is None else (X,Y,r*s*escala)
    # figuras del frente
    k = 270/0.625
    bx,by,br = T(512, 600, 270)
    cuerpo = (bx,by,br)
    borde = (bx,by,br+16*s*escala)
    brillo = T(512-0.19*k, 600-0.22*k, 0.345*k)
    ojos = [T(512+0.19*k, 600-0.16*k, 0.22*k), T(512-0.125*k, 600-0.16*k, 0.1875*k)]
    pupilas = [T(512+0.25*k, 600-0.125*k, 0.11*k), T(512-0.06*k, 600-0.125*k, 0.095*k)]
    sx,sy,sr = T(805, 250, 135)
    est_borde = puntas(sx,sy,sr); est = puntas(sx,sy,sr*0.78)
    sombra = T(512, 905); srx, sry = 230*s*escala, 38*s*escala
    filas = []
    for y in range(N):
        fila = bytearray()
        py = y + 0.5
        for x in range(N):
            px = x + 0.5
            px_ = (x+0.5)/s; py_ = (y+0.5)/s   # en unidades del diseño (sin escala) para el fondo
            col = (0,0,0,0)
            if fondo:
                t = py_/1024
                base = lerp(CIELO[0], CIELO[1], t/0.6) if t < 0.6 else lerp(CIELO[1], CIELO[2], (t-0.6)/0.4)
                col = (base[0],base[1],base[2],1.0)
                # arcoíris
                d = math.hypot(px_-512, py_-1060)
                for i,cc in enumerate(ARCO):
                    r_ext = 900 - i*62; r_int = r_ext - 62
                    a = cob((r_ext - d)*s) * cob((d - r_int)*s)
                    if a > 0: col = mezcla(col, cc, a*0.95)
                # suelo
                a = cob((840 - math.hypot(px_-512, py_-1730))*s)
                if a > 0: col = mezcla(col, SUELO, a)
                a = cob((840 - math.hypot(px_-512, py_-1730))*s) - cob((818 - math.hypot(px_-512, py_-1730))*s)
                if a > 0: col = mezcla(col, PASTO, a)
            if frente:
                # sombra
                e = ((px-sombra[0])/srx)**2 + ((py-sombra[1])/sry)**2
                if e < 1.2: col = mezcla(col, OSCURO, 0.22*max(0,min(1,(1-e)*4)))
                # cuerpo con borde oscuro
                d = math.hypot(px-borde[0], py-borde[1])
                if d < borde[2]+1:
                    col = mezcla(col, OSCURO, cob(borde[2]-d))
                    col = mezcla(col, CUERPO, cob(cuerpo[2]-d))
                    for (ox,oy,orr),cc in [(brillo,BRILLO)] + [(o,BLANCO) for o in ojos] + [(p,OSCURO) for p in pupilas]:
                        dd = math.hypot(px-ox, py-oy)
                        if dd < orr+1: col = mezcla(col, cc, cob(orr-dd))
                    # destellito en las pupilas
                    for (ox,oy,orr) in pupilas:
                        dd = math.hypot(px-(ox+orr*0.35), py-(oy-orr*0.35))
                        rr = orr*0.32
                        if dd < rr+1: col = mezcla(col, BLANCO, cob(rr-dd))
                # estrella
                if abs(px-sx) < sr+2 and abs(py-sy) < sr+2:
                    a = cob(sdf_poly(px,py,est_borde))
                    if a > 0: col = mezcla(col, NARANJA, a)
                    a = cob(sdf_poly(px,py,est))
                    if a > 0: col = mezcla(col, AMARILLO, a)
            r,g,b,a = col
            fila += bytes((int(r+0.5), int(g+0.5), int(b+0.5), int(a*255+0.5)))
        filas.append(bytes(fila))
    return filas

def guardar_png(ruta, filas, N):
    raw = b''.join(b'\x00' + f for f in filas)
    def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t+d) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    open(ruta, 'wb').write(png)

salida = sys.argv[1]
N = int(sys.argv[2]) if len(sys.argv) > 2 else 1024
os.makedirs(salida, exist_ok=True)
guardar_png(os.path.join(salida, "Icono.png"), render(N), N)
if N >= 1024:
    guardar_png(os.path.join(salida, "IconoFondo.png"), render(N, frente=False), N)
    guardar_png(os.path.join(salida, "IconoFrente.png"), render(N, fondo=False, escala=0.72), N)
print("listo")
