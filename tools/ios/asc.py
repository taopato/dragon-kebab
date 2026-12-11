"""Minimal App Store Connect API client (ES256 JWT signed with openssl, no extra packages).

Credentials come from the environment, never from arguments:
  ASC_KEY_ID, ASC_ISSUER_ID and either ASC_KEY_P8_BASE64 or ASC_KEY_P8_PATH.
"""

import base64
import json
import os
import subprocess
import tempfile
import time
import urllib.error
import urllib.request

API = "https://api.appstoreconnect.apple.com/v1"


def b64(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def _der_len(data, i):
    first = data[i]
    i += 1
    if first < 128:
        return first, i
    n = first & 127
    return int.from_bytes(data[i:i + n], "big"), i + n


def _raw_sig(der):
    _, i = _der_len(der, 1)
    out = []
    for _ in range(2):
        length, i = _der_len(der, i + 1)
        out.append(int.from_bytes(der[i:i + length], "big"))
        i += length
    return b"".join(v.to_bytes(32, "big") for v in out)


def _key_bytes():
    if os.environ.get("ASC_KEY_P8_BASE64"):
        return base64.b64decode(os.environ["ASC_KEY_P8_BASE64"])
    with open(os.environ["ASC_KEY_P8_PATH"], "rb") as f:
        return f.read()


def token():
    header = {"alg": "ES256", "kid": os.environ["ASC_KEY_ID"], "typ": "JWT"}
    payload = {"iss": os.environ["ASC_ISSUER_ID"], "aud": "appstoreconnect-v1", "exp": int(time.time()) + 900}
    msg = (b64(json.dumps(header, separators=(",", ":")).encode()) + "." +
           b64(json.dumps(payload, separators=(",", ":")).encode())).encode()
    fd, path = tempfile.mkstemp(suffix=".p8")
    try:
        with os.fdopen(fd, "wb") as f:
            f.write(_key_bytes())
        sig = subprocess.run(["openssl", "dgst", "-sha256", "-sign", path], input=msg, capture_output=True, check=True).stdout
    finally:
        os.remove(path)
    return msg.decode() + "." + b64(_raw_sig(sig))


def api(method, path, data=None):
    body = json.dumps(data).encode() if data is not None else None
    req = urllib.request.Request(API + path, data=body, method=method,
                                 headers={"Authorization": "Bearer " + token(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            return json.load(r) if r.status != 204 else {}
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"App Store Connect {method} {path}: HTTP {e.code} {e.read(800).decode('utf-8', 'replace')}") from None
