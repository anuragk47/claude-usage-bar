"""Checks a Sparkle EdDSA signature against a public key, the way the installed app will.

    python3 scripts/check-update-signature.py FILE SIGNATURE_BASE64 PUBLIC_KEY_BASE64

Exits 0 if the signature is valid for FILE, 1 if not. Needs the `cryptography` package.
"""
import base64
import sys

from cryptography.exceptions import InvalidSignature
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PublicKey


def main() -> int:
    path, signature, public_key = sys.argv[1:4]
    key = Ed25519PublicKey.from_public_bytes(base64.b64decode(public_key))
    with open(path, "rb") as f:
        data = f.read()
    try:
        key.verify(base64.b64decode(signature), data)
    except InvalidSignature:
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
