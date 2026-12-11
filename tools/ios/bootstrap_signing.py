"""One-time local setup of iOS signing for Ejderha Kebapcisi (run on Tarik's Windows machine).

Registers the bundle ID, finds the team's Apple Distribution certificate that matches the local private key,
creates an App Store provisioning profile, builds a fresh .p12 and stores everything as GitHub Actions
secrets of taopato/dragon-kebab. No secret value is printed.

Env: ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_P8_PATH, DIST_KEY_PATH (distribution.key), optional REPO.
"""

import base64
import os
import secrets
import subprocess
import tempfile
import urllib.parse

from asc import api

BUNDLE = "com.taopato.dragonkebab"
NAME = "Ejderha Kebapcisi"
TEAM = "YZHYVJAD32"
REPO = os.environ.get("REPO", "taopato/dragon-kebab")
OUT = os.path.join(os.environ["LOCALAPPDATA"], "DragonKebab", "Signing")


def run(args, data=None):
    return subprocess.run(args, input=data, capture_output=True, check=True).stdout


def pubkey_of_key(path):
    return run(["openssl", "pkey", "-in", path, "-pubout"])


def pubkey_of_cert(pem):
    with tempfile.NamedTemporaryFile("wb", suffix=".pem", delete=False) as f:
        f.write(pem)
    try:
        return run(["openssl", "x509", "-in", f.name, "-noout", "-pubkey"])
    finally:
        os.remove(f.name)


def gh_secret(name, value):
    subprocess.run(["gh", "secret", "set", name, "-R", REPO], input=value.encode(), check=True, capture_output=True)
    print("secret set:", name)


def main():
    os.makedirs(OUT, exist_ok=True)
    found = api("GET", "/bundleIds?" + urllib.parse.urlencode({"filter[identifier]": BUNDLE}))
    match = [b for b in found["data"] if b["attributes"]["identifier"] == BUNDLE]
    if match:
        bundle_id = match[0]["id"]
        print("bundle ID exists:", BUNDLE)
    else:
        bundle_id = api("POST", "/bundleIds", {"data": {"type": "bundleIds", "attributes": {
            "identifier": BUNDLE, "name": NAME, "platform": "IOS"}}})["data"]["id"]
        print("bundle ID registered:", BUNDLE)

    local_pub = pubkey_of_key(os.environ["DIST_KEY_PATH"])
    certs = api("GET", "/certificates?" + urllib.parse.urlencode({"limit": 200}))["data"]
    cert = None
    for c in certs:
        if c["attributes"]["certificateType"] not in ("DISTRIBUTION", "IOS_DISTRIBUTION"):
            continue
        der = base64.b64decode(c["attributes"]["certificateContent"])
        with tempfile.NamedTemporaryFile("wb", suffix=".cer", delete=False) as f:
            f.write(der)
        try:
            pem = run(["openssl", "x509", "-inform", "DER", "-in", f.name, "-outform", "PEM"])
        finally:
            os.remove(f.name)
        if pubkey_of_cert(pem) == local_pub:
            cert = (c, pem)
            break
    if cert is None:
        raise SystemExit("No distribution certificate matches the local private key")
    print("distribution certificate:", cert[0]["attributes"]["name"], cert[0]["attributes"].get("expirationDate"))

    profile_name = "Dragon Kebab App Store"
    existing = api("GET", "/profiles?" + urllib.parse.urlencode({"filter[name]": profile_name}))["data"]
    for p in existing:
        api("DELETE", "/profiles/" + p["id"])
        print("old profile removed")
    profile = api("POST", "/profiles", {"data": {"type": "profiles", "attributes": {
        "name": profile_name, "profileType": "IOS_APP_STORE"}, "relationships": {
        "bundleId": {"data": {"type": "bundleIds", "id": bundle_id}},
        "certificates": {"data": [{"type": "certificates", "id": cert[0]["id"]}]}}}})["data"]
    uuid = profile["attributes"]["uuid"]
    with open(os.path.join(OUT, "profile-uuid.txt"), "w") as f:
        f.write(uuid)
    print("profile created:", uuid)

    password = secrets.token_urlsafe(24)
    with tempfile.TemporaryDirectory() as tmp:
        cert_path = os.path.join(tmp, "cert.pem")
        p12_path = os.path.join(tmp, "dist.p12")
        with open(cert_path, "wb") as f:
            f.write(cert[1])
        run(["openssl", "pkcs12", "-export", "-legacy", "-inkey", os.environ["DIST_KEY_PATH"], "-in", cert_path,
             "-out", p12_path, "-passout", "pass:" + password])
        with open(p12_path, "rb") as f:
            p12 = base64.b64encode(f.read()).decode()

    with open(os.environ["ASC_KEY_P8_PATH"], "rb") as f:
        p8 = base64.b64encode(f.read()).decode()
    gh_secret("ASC_KEY_ID", os.environ["ASC_KEY_ID"])
    gh_secret("ASC_ISSUER_ID", os.environ["ASC_ISSUER_ID"])
    gh_secret("ASC_KEY_P8_BASE64", p8)
    gh_secret("IOS_DIST_P12_BASE64", p12)
    gh_secret("IOS_DIST_P12_PASSWORD", password)
    gh_secret("IOS_PROFILE_BASE64", profile["attributes"]["profileContent"])
    subprocess.run(["gh", "variable", "set", "IOS_BUNDLE_ID", "-R", REPO, "-b", BUNDLE], check=True, capture_output=True)
    subprocess.run(["gh", "variable", "set", "APPLE_TEAM_ID", "-R", REPO, "-b", TEAM], check=True, capture_output=True)
    apps = api("GET", "/apps?" + urllib.parse.urlencode({"filter[bundleId]": BUNDLE}))["data"]
    print("App Store Connect app record:", "exists" if apps else "MISSING (create it in App Store Connect)")


if __name__ == "__main__":
    main()
