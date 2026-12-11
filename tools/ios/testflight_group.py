"""Waits until Apple processes the uploaded build, then makes sure the internal group
"Ejderha Ic Test" exists, contains the App Store Connect team users and receives all builds."""

import os
import time
import urllib.parse

from asc import api

BUNDLE = os.environ.get("APP_BUNDLE_ID", "com.taopato.dragonkebab")
BUILD = os.environ["BUILD_NUMBER"]
GROUP = "Ejderha Ic Test"


def app_id(bundle):
    data = api("GET", "/apps?" + urllib.parse.urlencode({"filter[bundleId]": bundle}))["data"]
    if len(data) != 1:
        raise RuntimeError("App Store Connect app record missing for " + bundle)
    return data[0]["id"]


def internal_group(app, name=None):
    groups = api("GET", "/betaGroups?" + urllib.parse.urlencode({"filter[app]": app, "limit": 100}))["data"]
    for g in groups:
        if g["attributes"].get("isInternalGroup") and (name is None or g["attributes"]["name"] == name):
            return g
    return None


def main():
    app = app_id(BUNDLE)
    for attempt in range(40):
        builds = api("GET", f"/apps/{app}/builds?limit=50")["data"]
        build = next((b for b in builds if b["attributes"]["version"] == BUILD), None)
        state = build["attributes"].get("processingState") if build else "not listed"
        print("build", BUILD, state, flush=True)
        if state == "VALID":
            break
        if state in ("FAILED", "INVALID"):
            raise RuntimeError("Apple rejected the build")
        time.sleep(60)
    else:
        raise RuntimeError("Processing took too long")

    group = internal_group(app, GROUP)
    if group is None:
        group = api("POST", "/betaGroups", {"data": {"type": "betaGroups", "attributes": {
            "name": GROUP, "isInternalGroup": True, "hasAccessToAllBuilds": True},
            "relationships": {"app": {"data": {"type": "apps", "id": app}}}}})["data"]
        print("internal group created")
    existing = api("GET", f"/betaGroups/{group['id']}/betaTesters?limit=200")["data"]
    if not existing:
        # Internal groups only take App Store Connect users: add every team user as a tester.
        for user in api("GET", "/users?limit=50")["data"]:
            a = user["attributes"]
            try:
                api("POST", "/betaTesters", {"data": {"type": "betaTesters",
                    "attributes": {"email": a["username"], "firstName": a.get("firstName", ""), "lastName": a.get("lastName", "")},
                    "relationships": {"betaGroups": {"data": [{"type": "betaGroups", "id": group["id"]}]}}}})
                print("team user added to the internal group")
            except RuntimeError as e:
                print("::warning::could not add a team user:", str(e)[:200])
    if not group["attributes"].get("hasAccessToAllBuilds"):
        api("POST", f"/builds/{build['id']}/relationships/betaGroups", {"data": [{"type": "betaGroups", "id": group["id"]}]})
    print("TESTFLIGHT READY:", BUILD, GROUP)


if __name__ == "__main__":
    main()
