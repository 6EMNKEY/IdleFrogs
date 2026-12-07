#!/usr/bin/env python3
"""
El "Secret Key (for OAuth)" de Sign in with Apple per a Supabase.

Apple no dona un secret fix: és un JWT signat (ES256) amb la clau .p8 de
"Sign in with Apple", que caduca com a molt als 6 mesos. Aquest script el
genera al teu ordinador (la clau no surt d'aquí). Només necessita python3 i
openssl.

    python3 Servidor/generar_secret_apple.py \
        --team ZU5C9CLW7Y \
        --key-id ABCDE12345 \
        --client-id com.nares2410.idlefrogs.login \
        --p8 ~/Baixades/AuthKey_ABCDE12345.p8

Copia el que surt (comença per eyJ) a Supabase → Authentication → Providers →
Apple → Secret Key. Torna-ho a fer abans que caduqui (avisa de la data).
"""
import argparse
import base64
import datetime
import json
import os
import subprocess
import sys
import tempfile
import time

MAXIM_DE_DIES = 180  # Apple: com a molt 15777000 s (~6 mesos)


def b64url(dades: bytes) -> str:
    return base64.urlsafe_b64encode(dades).rstrip(b"=").decode("ascii")


def der_a_crua(der: bytes) -> bytes:
    """La signatura ECDSA d'openssl (DER: SEQUENCE { r, s }) a r||s de 32 bytes cadascun (JWS)."""
    def llargada(i):
        n = der[i]
        if n < 0x80:
            return n, i + 1
        k = n & 0x7F
        return int.from_bytes(der[i + 1:i + 1 + k], "big"), i + 1 + k

    if der[0] != 0x30:
        raise ValueError("la signatura no és DER")
    _, i = llargada(1)
    parts = []
    for _ in range(2):
        if der[i] != 0x02:
            raise ValueError("la signatura no és DER")
        n, i = llargada(i + 1)
        enter = der[i:i + n].lstrip(b"\x00")
        if len(enter) > 32:
            raise ValueError("la clau no és P-256")
        parts.append(enter.rjust(32, b"\x00"))
        i += n
    return parts[0] + parts[1]


def signar(missatge: bytes, p8: str) -> bytes:
    with tempfile.NamedTemporaryFile(delete=False) as f:
        f.write(missatge)
        ruta = f.name
    try:
        der = subprocess.run(["openssl", "dgst", "-sha256", "-sign", p8, ruta],
                             check=True, capture_output=True).stdout
    finally:
        os.unlink(ruta)
    return der_a_crua(der)


def main():
    a = argparse.ArgumentParser(description="Genera el secret de Sign in with Apple per a Supabase.")
    a.add_argument("--team", required=True, help="Team ID (10 caràcters, l'App ID Prefix)")
    a.add_argument("--key-id", required=True, help="Key ID de la clau de Sign in with Apple")
    a.add_argument("--client-id", required=True, help="El Services ID (p. ex. com.nares2410.idlefrogs.login)")
    a.add_argument("--p8", required=True, help="El fitxer .p8 descarregat d'Apple")
    a.add_argument("--dies", type=int, default=MAXIM_DE_DIES, help=f"Quants dies dura (màxim {MAXIM_DE_DIES})")
    args = a.parse_args()

    p8 = os.path.expanduser(args.p8)
    if not os.path.isfile(p8):
        sys.exit(f"No trobo el fitxer {p8}")
    dies = max(1, min(args.dies, MAXIM_DE_DIES))

    ara = int(time.time())
    capcalera = {"alg": "ES256", "kid": args.key_id, "typ": "JWT"}
    contingut = {
        "iss": args.team,
        "iat": ara,
        "exp": ara + dies * 86400,
        "aud": "https://appleid.apple.com",
        "sub": args.client_id,
    }
    def part(d):
        return b64url(json.dumps(d, separators=(",", ":")).encode())

    a_signar = f"{part(capcalera)}.{part(contingut)}"
    jwt = f"{a_signar}.{b64url(signar(a_signar.encode('ascii'), p8))}"

    caduca = datetime.date.fromtimestamp(contingut["exp"]).isoformat()
    print(jwt)
    print(f"\n(Caduca el {caduca}: torna'l a generar abans.)", file=sys.stderr)


if __name__ == "__main__":
    main()
