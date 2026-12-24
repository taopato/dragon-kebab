"""Fill Dragon Kebab Tycoon's App Store listing from store/app-store-metadata.json.

Modes (STORE_MODE): inspect prints what App Store Connect holds; apply writes
names, texts, URLs, categories, age rating, content rights, price (free),
review contact (copied from Roomora's latest version) and iPhone screenshots.
It attaches the build named in the metadata and never submits anything for App Review.
Adapted from the Repair Town Tycoon tool.
Personal contact data is masked in the log.
"""

import hashlib
import json
import os
from pathlib import Path
import sys
import urllib.parse
import urllib.request

import asc

BASE = "https://api.appstoreconnect.apple.com"
asc.API = BASE  # paths below carry their own version, a few resources live under /v2


def call(method, path, payload=None):
    return asc.api(method, path, payload)


def pages(path):
    while path:
        result = call("GET", path)
        yield from result.get("data", [])
        next_url = result.get("links", {}).get("next")
        path = next_url.removeprefix(BASE) if next_url else None


ROOT = Path(__file__).resolve().parents[2]
META = json.loads((ROOT / "store/app-store-metadata.json").read_text(encoding="utf-8"))
VERSION = "1.0.0"
SCREEN_TYPE = "APP_IPHONE_67"
ROOMORA_BUNDLE = "com.taopato.roomora"
CONTACT_FIELDS = ("contactFirstName", "contactLastName", "contactPhone", "contactEmail")
AGE_NONE = (
    "alcoholTobaccoOrDrugUseOrReferences", "contests", "gamblingSimulated", "medicalOrTreatmentInformation",
    "profanityOrCrudeHumor", "sexualContentGraphicAndNudity", "sexualContentOrNudity", "horrorOrFearThemes",
    "matureOrSuggestiveThemes", "violenceRealisticProlongedGraphicOrSadistic",
    "violenceRealistic",
)
AGE_FALSE = ("gambling", "unrestrictedWebAccess", "messagingAndChat", "userGeneratedContent", "parentalControls",
             "ageAssurance", "socialMedia", "socialMediaAgeRestricted", "sharedLocation", "datingAndRelationships",
             "healthOrWellnessTopics", "lootBox")
# Fighting dragons with towers and guards is core gameplay. Chests hold fixed rewards and nothing is sold.
AGE_LEVEL = {"violenceCartoonOrFantasy": "FREQUENT_OR_INTENSE", "gunsOrOtherWeapons": "INFREQUENT_OR_MILD"}
AGE_TRUE = ("advertising",)
NOT_AVAILABLE = {"CHN"}  # mainland China needs a game licence
ERRORS = []


def mask(value):
    text = str(value or "")
    if not text:
        return "(boş)"
    if "@" in text:
        name, _, domain = text.partition("@")
        return name[:1] + "***@" + domain
    return text[:1] + "***" + (text[-2:] if len(text) > 4 else "")


def step(name, func, *args):
    try:
        func(*args)
    except RuntimeError as error:
        print("ERROR", name, error)
        ERRORS.append(name)


def app_by_bundle(bundle):
    found = call("GET", "/v1/apps?" + urllib.parse.urlencode({"filter[bundleId]": bundle}))["data"]
    return found[0] if found else None


def editable_app_info(app_id):
    infos = list(pages(f"/v1/apps/{app_id}/appInfos"))
    for info in infos:
        state = info["attributes"].get("state") or info["attributes"].get("appStoreState")
        if state not in ("READY_FOR_DISTRIBUTION", "READY_FOR_SALE", "REPLACED_WITH_NEW_INFO"):
            return info
    return infos[0] if infos else None


def ios_versions(app_id):
    query = urllib.parse.urlencode({"filter[platform]": "IOS", "limit": "20"})
    return list(pages(f"/v1/apps/{app_id}/appStoreVersions?{query}"))


def review_detail(version_id):
    try:
        return call("GET", f"/v1/appStoreVersions/{version_id}/appStoreReviewDetail").get("data")
    except RuntimeError as error:
        if "HTTP 404 " in str(error):
            return None
        raise


def roomora_contact():
    app = app_by_bundle(ROOMORA_BUNDLE)
    if not app:
        raise RuntimeError("Roomora app not visible to this API key")
    for version in ios_versions(app["id"]):
        detail = review_detail(version["id"])
        if detail and all(detail["attributes"].get(f) for f in CONTACT_FIELDS):
            return {f: detail["attributes"][f] for f in CONTACT_FIELDS}, version["attributes"].get("copyright")
    raise RuntimeError("Roomora has no complete review contact")


def inspect(app):
    attrs = app["attributes"]
    print("App:", attrs.get("name"), "| primaryLocale:", attrs.get("primaryLocale"),
          "| contentRights:", attrs.get("contentRightsDeclaration"))
    info = editable_app_info(app["id"])
    if info:
        print("AppInfo state:", info["attributes"].get("state") or info["attributes"].get("appStoreState"),
              "| ageRating:", info["attributes"].get("appStoreAgeRating"))
        for loc in pages(f"/v1/appInfos/{info['id']}/appInfoLocalizations"):
            a = loc["attributes"]
            print("  info", a["locale"], "| name:", a.get("name"), "| subtitle:", a.get("subtitle"),
                  "| privacy:", a.get("privacyPolicyUrl"))
        try:
            cat = call("GET", f"/v1/appInfos/{info['id']}?include=primaryCategory,primarySubcategoryOne,primarySubcategoryTwo")
            rel = cat["data"].get("relationships", {})
            print("  categories:", {k: (v.get("data") or {}).get("id") for k, v in rel.items() if "ategor" in k})
        except RuntimeError as error:
            print("  categories: ?", error)
        age = call("GET", f"/v1/appInfos/{info['id']}/ageRatingDeclaration")["data"]
        print("  ageRating keys:", json.dumps(age["attributes"], ensure_ascii=False))
    for version in ios_versions(app["id"]):
        a = version["attributes"]
        print("Version", a.get("versionString"), a.get("appStoreState") or a.get("appVersionState"),
              "| copyright:", a.get("copyright"), "| releaseType:", a.get("releaseType"))
        for loc in pages(f"/v1/appStoreVersions/{version['id']}/appStoreVersionLocalizations"):
            la = loc["attributes"]
            sets = list(pages(f"/v1/appStoreVersionLocalizations/{loc['id']}/appScreenshotSets"))
            shots = {s["attributes"]["screenshotDisplayType"]: len(list(pages(f"/v1/appScreenshotSets/{s['id']}/appScreenshots"))) for s in sets}
            print("  loc", la["locale"], "| desc:", len(la.get("description") or ""), "| kw:", len(la.get("keywords") or ""),
                  "| support:", la.get("supportUrl"), "| shots:", shots)
        detail = review_detail(version["id"])
        if detail:
            print("  review:", {f: mask(detail["attributes"].get(f)) for f in CONTACT_FIELDS},
                  "| demoRequired:", detail["attributes"].get("demoAccountRequired"),
                  "| notes:", len(detail["attributes"].get("notes") or ""))
        else:
            print("  review: none")
        try:
            build = call("GET", f"/v1/appStoreVersions/{version['id']}/build").get("data")
            print("  build:", build and build["attributes"].get("version"))
        except RuntimeError as error:
            print("  build: ?", error)
    try:
        schedule = call("GET", f"/v1/apps/{app['id']}/appPriceSchedule").get("data")
        print("Price schedule:", "set" if schedule else "none")
    except RuntimeError as error:
        print("Price schedule:", error)
    try:
        avail = call("GET", f"/v1/apps/{app['id']}/appAvailabilityV2").get("data")
        print("Availability:", avail and avail["attributes"])
    except RuntimeError as error:
        print("Availability:", error)
    contact, copyright_text = roomora_contact()
    print("Roomora review contact:", {k: mask(v) for k, v in contact.items()}, "| copyright:", copyright_text)


def ensure_app_info(app):
    info = editable_app_info(app["id"])
    if not info:
        raise RuntimeError("No app info")
    existing = {l["attributes"]["locale"]: l for l in pages(f"/v1/appInfos/{info['id']}/appInfoLocalizations")}
    for locale, texts in META["locales"].items():
        attrs = {"name": texts["name"], "subtitle": texts["subtitle"], "privacyPolicyUrl": texts["privacyPolicyUrl"]}
        if locale in existing:
            call("PATCH", f"/v1/appInfoLocalizations/{existing[locale]['id']}",
                 {"data": {"type": "appInfoLocalizations", "id": existing[locale]["id"], "attributes": attrs}})
        else:
            call("POST", "/v1/appInfoLocalizations", {"data": {"type": "appInfoLocalizations",
                 "attributes": dict(attrs, locale=locale),
                 "relationships": {"appInfo": {"data": {"type": "appInfos", "id": info["id"]}}}}})
        print("App info:", locale, texts["name"])
    call("PATCH", f"/v1/appInfos/{info['id']}", {"data": {"type": "appInfos", "id": info["id"], "relationships": {
        "primaryCategory": {"data": {"type": "appCategories", "id": "GAMES"}},
        "primarySubcategoryOne": {"data": {"type": "appCategories", "id": "GAMES_SIMULATION"}},
        "primarySubcategoryTwo": {"data": {"type": "appCategories", "id": "GAMES_STRATEGY"}},
    }}})
    print("Categories: Games > Simulation, Strategy")


def ensure_age_rating(app):
    info = editable_app_info(app["id"])
    age = call("GET", f"/v1/appInfos/{info['id']}/ageRatingDeclaration")["data"]
    current = age["attributes"]
    attrs = {}
    for key in current:
        if key in AGE_LEVEL:
            attrs[key] = AGE_LEVEL[key]
        elif key in AGE_NONE:
            attrs[key] = "NONE"
        elif key in AGE_FALSE:
            attrs[key] = False
        elif key in AGE_TRUE:
            attrs[key] = True
    unknown = [k for k, v in current.items() if k not in attrs and v is None]
    print("Age rating: left empty (overrides/optional):", unknown)
    for _ in range(4):
        try:
            call("PATCH", f"/v1/ageRatingDeclarations/{age['id']}",
                 {"data": {"type": "ageRatingDeclarations", "id": age["id"], "attributes": attrs}})
            break
        except RuntimeError as error:
            bad = next((k for k in attrs if k in str(error)), None)
            if bad is None:
                raise
            attrs[bad] = "NONE" if isinstance(attrs[bad], bool) else (attrs[bad] == "FREQUENT")
            print("Age rating: retry with other type for", bad)
    else:
        raise RuntimeError("Age rating PATCH kept failing")
    print("Age rating answered:", len(attrs), "questions")


def ensure_content_rights(app):
    call("PATCH", f"/v1/apps/{app['id']}", {"data": {"type": "apps", "id": app["id"],
         "attributes": {"contentRightsDeclaration": "USES_THIRD_PARTY_CONTENT"}}})
    print("Content rights: uses licensed third-party content (CC0 art, ad network)")


def ensure_free_price(app):
    try:
        # A new app already has an empty schedule; only a schedule with prices in it counts.
        schedule = call("GET", f"/v1/apps/{app['id']}/appPriceSchedule").get("data")
        if schedule and call("GET", f"/v1/appPriceSchedules/{schedule['id']}/manualPrices?limit=1").get("data"):
            print("Price already set; no overwrite")
            return
    except RuntimeError as error:
        if "HTTP 404 " not in str(error):
            raise
    query = urllib.parse.urlencode({"filter[territory]": "USA", "limit": "200"})
    point = next((p for p in pages(f"/v1/apps/{app['id']}/appPricePoints?{query}")
                  if float(p["attributes"].get("customerPrice") or 1) == 0.0), None)
    if not point:
        raise RuntimeError("No free USA price point")
    ref = "${free}"
    call("POST", "/v1/appPriceSchedules", {"data": {"type": "appPriceSchedules", "relationships": {
        "app": {"data": {"type": "apps", "id": app["id"]}},
        "baseTerritory": {"data": {"type": "territories", "id": "USA"}},
        "manualPrices": {"data": [{"type": "appPrices", "id": ref}]},
    }}, "included": [{"type": "appPrices", "id": ref, "attributes": {"startDate": None},
                      "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": point["id"]}}}}]})
    print("Price: free")


def ensure_availability(app):
    try:
        if call("GET", f"/v1/apps/{app['id']}/appAvailabilityV2").get("data"):
            print("Availability already exists")
            return
    except RuntimeError as error:
        if "HTTP 404 " not in str(error):
            raise
    territories = [t["id"] for t in pages("/v1/territories?limit=200")]
    refs = [{"type": "territoryAvailabilities", "id": "${" + t + "}"} for t in territories]
    included = [{"type": "territoryAvailabilities", "id": "${" + t + "}",
                 "attributes": {"available": t not in NOT_AVAILABLE},
                 "relationships": {"territory": {"data": {"type": "territories", "id": t}}}} for t in territories]
    territories = [t for t in territories if t not in NOT_AVAILABLE]
    call("POST", "/v2/appAvailabilities", {"data": {"type": "appAvailabilities",
         "attributes": {"availableInNewTerritories": True},
         "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}},
                           "territoryAvailabilities": {"data": refs}}}, "included": included})
    print("Available in", len(territories), "territories (not in mainland China)")


def editable_version(app):
    for version in ios_versions(app["id"]):
        state = version["attributes"].get("appStoreState") or version["attributes"].get("appVersionState")
        if state in ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED"):
            return version
    created = call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions",
                   "attributes": {"platform": "IOS", "versionString": VERSION},
                   "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})["data"]
    print("Created version", VERSION)
    return created


def ensure_version_texts(app):
    version = editable_version(app)
    call("PATCH", f"/v1/appStoreVersions/{version['id']}", {"data": {"type": "appStoreVersions",
         "id": version["id"], "attributes": {"copyright": META["copyright"], "versionString": VERSION}}})
    print("Version", version["attributes"].get("versionString"), "copyright:", META["copyright"])
    existing = {l["attributes"]["locale"]: l for l in pages(f"/v1/appStoreVersions/{version['id']}/appStoreVersionLocalizations")}
    for locale, texts in META["locales"].items():
        attrs = {k: texts[k] for k in ("description", "keywords", "promotionalText", "supportUrl")}
        if locale in existing:
            call("PATCH", f"/v1/appStoreVersionLocalizations/{existing[locale]['id']}",
                 {"data": {"type": "appStoreVersionLocalizations", "id": existing[locale]["id"], "attributes": attrs}})
        else:
            call("POST", "/v1/appStoreVersionLocalizations", {"data": {"type": "appStoreVersionLocalizations",
                 "attributes": dict(attrs, locale=locale),
                 "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": version["id"]}}}}})
        print("Texts:", locale)


def ensure_review(app):
    version = editable_version(app)
    contact, _ = roomora_contact()
    attrs = dict(contact, demoAccountRequired=False, notes=META["reviewNotes"])
    detail = review_detail(version["id"])
    if detail:
        call("PATCH", f"/v1/appStoreReviewDetails/{detail['id']}",
             {"data": {"type": "appStoreReviewDetails", "id": detail["id"], "attributes": attrs}})
    else:
        call("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": attrs,
             "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": version["id"]}}}}})
    print("Review contact copied from Roomora:", {k: mask(v) for k, v in contact.items()})


def ensure_build(app):
    version = editable_version(app)
    query = urllib.parse.urlencode({"filter[app]": app["id"], "filter[version]": META["build"]})
    build = next(iter(call("GET", "/v1/builds?" + query)["data"]), None)
    if not build or build["attributes"].get("processingState") != "VALID":
        raise RuntimeError("Build not ready: " + META["build"])
    call("PATCH", f"/v1/appStoreVersions/{version['id']}/relationships/build",
         {"data": {"type": "builds", "id": build["id"]}})
    print("Build attached:", META["build"])


def ensure_primary_locale(app):
    call("PATCH", f"/v1/apps/{app['id']}", {"data": {"type": "apps", "id": app["id"],
         "attributes": {"primaryLocale": META["primaryLocale"]}}})
    print("Primary locale:", META["primaryLocale"])


def upload_screenshot(set_id, path):
    content = path.read_bytes()
    reserved = call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots",
                    "attributes": {"fileName": path.name, "fileSize": len(content)},
                    "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": set_id}}}}})["data"]
    operations = reserved["attributes"].get("uploadOperations") or []
    if not operations:
        raise RuntimeError("Apple returned no upload operation for " + path.name)
    for op in operations:
        chunk = content[op["offset"]:op["offset"] + op["length"]]
        headers = {h["name"]: h["value"] for h in op.get("requestHeaders", [])}
        with urllib.request.urlopen(urllib.request.Request(op["url"], data=chunk, headers=headers,
                                                           method=op["method"]), timeout=120) as response:
            if response.status >= 300:
                raise RuntimeError(f"Upload status {response.status} for {path.name}")
    call("PATCH", f"/v1/appScreenshots/{reserved['id']}", {"data": {"type": "appScreenshots", "id": reserved["id"],
         "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(content).hexdigest()}}})


def ensure_screenshots(app):
    version = editable_version(app)
    locs = {l["attributes"]["locale"]: l for l in pages(f"/v1/appStoreVersions/{version['id']}/appStoreVersionLocalizations")}
    for locale, folder in META["screenshots"].items():
        files = sorted((ROOT / folder).glob("*.jpg"))
        if not files or locale not in locs:
            raise RuntimeError(f"Missing screenshots or localization for {locale}")
        sets = list(pages(f"/v1/appStoreVersionLocalizations/{locs[locale]['id']}/appScreenshotSets"))
        target = next((s for s in sets if s["attributes"]["screenshotDisplayType"] == SCREEN_TYPE), None)
        if target is None:
            target = call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets",
                          "attributes": {"screenshotDisplayType": SCREEN_TYPE},
                          "relationships": {"appStoreVersionLocalization": {"data": {
                              "type": "appStoreVersionLocalizations", "id": locs[locale]["id"]}}}}})["data"]
        current = list(pages(f"/v1/appScreenshotSets/{target['id']}/appScreenshots"))
        names = [c["attributes"].get("fileName") for c in current]
        complete = all((c["attributes"].get("assetDeliveryState") or {}).get("state") in ("COMPLETE", "UPLOAD_COMPLETE")
                       for c in current)
        if names == [f.name for f in files] and complete:
            print("Screenshots already in place:", locale, len(files))
            continue
        for shot in current:
            call("DELETE", f"/v1/appScreenshots/{shot['id']}")
        for path in files:
            upload_screenshot(target["id"], path)
        print("Screenshots uploaded:", locale, len(files))


def main():
    bundle = os.environ["APP_BUNDLE_ID"]
    app = app_by_bundle(bundle)
    if not app:
        raise RuntimeError("Dragon Kebab app not found")
    if os.environ.get("STORE_MODE") != "apply":
        inspect(app)
        return
    step("app info", ensure_app_info, app)
    step("age rating", ensure_age_rating, app)
    step("content rights", ensure_content_rights, app)
    step("price", ensure_free_price, app)
    step("availability", ensure_availability, app)
    step("version texts", ensure_version_texts, app)
    step("review contact", ensure_review, app)
    step("screenshots", ensure_screenshots, app)
    step("build", ensure_build, app)
    step("primary locale", ensure_primary_locale, app)
    print("--- after apply ---")
    inspect(app)
    if ERRORS:
        print("Incomplete:", ", ".join(ERRORS))
        sys.exit(1)


if __name__ == "__main__":
    main()
