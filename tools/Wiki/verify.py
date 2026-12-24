"""Check a native game export against BDT's pinned registry and prepare a handoff without repacking."""
from pathlib import Path
from zipfile import ZipFile
import argparse
import hashlib
import json
import re
import shutil

from catalog import FEATURES
from stage import MOD, VERSION, ROOT, OUT, LANGS, PACKAGE, RELEASE, HELPERS, dump, read


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check(archive):
    expected = read(OUT / "expected.json")
    chords = read(OUT / "chords.json")
    with ZipFile(archive) as z:
        if z.testzip() or len(set(z.namelist())) != len(z.namelist()):
            raise ValueError("Damaged archive or duplicate paths")

        def entry(path):
            return json.loads(z.read(path + ".json"))

        manifest = entry("manifest")
        # CoI can list the same source for several registries. All rows must describe this release.
        exported = {(m["id"], m["version"], m["role"]) for m in manifest["mods"]}
        if (manifest["source"] != {"id": MOD, "type": "mod"} or exported != {(MOD, VERSION, "exported")}
                or manifest["producer"] != "in-game" or manifest["difficulty"] != "Normal"
                or entry("difficulty")["baseline"] != "Normal"):
            raise ValueError("Unexpected source, version, mod list, producer or difficulty")
        features, settings = (entry("entities/" + MOD + "." + kind)["entities"] for kind in ("feature", "setting"))
        bindings = entry("entities/keyBinding")["entities"]
        locales = {culture: entry("i18n/" + culture)["strings"] for culture in LANGS.values() if culture != "en-US"}

    items = {x["id"]: x for x in features + settings + bindings}
    if set(items) != set(expected["en"]) or len(items) != len(features) + len(settings) + len(bindings):
        raise ValueError(("Unexpected, missing or duplicate IDs", set(items) ^ set(expected["en"])))
    counts = {MOD + ".feature": len(features), MOD + ".setting": len(settings), "keyBinding": len(bindings)}
    if manifest["counts"] != counts or list(counts.values()) != [35, 43, 22]:
        raise ValueError(manifest["counts"])
    links = {}
    for field, targets in (("settings", settings), ("shortcuts", bindings)):
        actual = []
        for feature in features:
            keys = feature.get(field, [])
            if sorted(keys) != sorted(expected["en"][feature["id"]][field]) or len(set(keys)) != len(keys):
                raise ValueError(f"Check {field} for {feature['id']}")
            actual.extend(keys)
        if set(actual) != {s["id"] for s in targets}:
            raise ValueError(f"Orphan or dangling {field}")
        links[field] = len(actual)
    errors = []
    labels = {"UpArrow": "↑", "DownArrow": "↓", "LeftArrow": "←", "RightArrow": "→",
              "PageUp": "Page up", "PageDown": "Page down", "Delete": "Del"}
    for action, keys in chords.items():
        key = MOD + ".Keybinding_Bdt_" + action
        actual = items[key].get("primary", [])
        if sorted(labels.get(k, k) for k in keys) != sorted(actual):
            errors.append(("chord", action, keys, actual))
    checked = 0
    for lang, culture in LANGS.items():
        for key, fields in expected[lang].items():
            record = items[key] if lang == "en" else locales[culture].get(key, {})
            for field, value in fields.items():
                if field in ("settings", "shortcuts"):
                    continue
                # A localized field identical to the English original can be omitted by the exporter.
                actual = record.get(field, record.get("fields", {}).get(field, items[key].get(field)))
                checked += 1
                if not actual or actual != value or re.search(r"\{\d+[^}]*\}", actual):
                    errors.append((lang, key, field, value, actual))
    if errors:
        dump(OUT / "differences.json", errors)
        raise ValueError(f"{len(errors)} mismatches. First: {errors[0]}")
    report = dict(game=manifest["game"], mod=MOD, version=VERSION, counts=counts, links=links,
                  locales=list(LANGS.values()), checkedStrings=checked, sha256=sha(archive),
                  packageSha256=PACKAGE, source=RELEASE, helpers=HELPERS)
    ordered = [items[MOD + ".Feature_" + key] for key, *_ in FEATURES]
    return report, dict(manifest=manifest, features=ordered, settings=settings, bindings=bindings, locales=locales)


def preview(data, path):
    # Preview is separate from the archive and uses the same local-only template as ATD.
    template = ROOT.parent / "AutoForestryDesignations/tools/WikiPreview"
    labels = read(template / "labels.json")
    keys = "Shortcuts|Kortkommandon|Tastenkürzel|Atajos|Raccourcis|Scorciatoie|Atalhos|Горячие клавиши|快捷键".split("|")
    data["labels"] = {}
    for (stem, culture), shortcut in zip(LANGS.items(), keys, strict=True):
        ui = labels[culture]
        ui["title"] = dict(read(OUT / MOD / "translations" / (stem + ".json")))[MOD + ".ModName"]
        ui["shortcuts"] = shortcut
        data["labels"][culture] = ui
    html = (template / "preview.html").read_text(encoding="utf-8")

    def change(a, b):
        nonlocal html
        if html.count(a) != 1:
            raise ValueError(f"Check preview template for {a}")
        html = html.replace(a, b)

    html = html.replace("AFD", "BDT")
    change("'AutoForestryDesignations.Feature_Designations'", "features[0].id")
    change("features, settings, locales, labels", "features, settings, bindings, locales, labels")
    change("s.scope, ui.override + ' · ' + s.towerOverride", "s.scope")
    change("</style>", """article p{white-space:pre-line}nav a{line-height:1.28}
        kbd{display:inline-block;background:#ffedc9;color:#533816;border:1px solid #d5ab61;padding:2px 7px;
        border-radius:4px;margin:2px 2px 2px 0;font:600 14px system-ui} .keys{margin:4px 0}
        </style>""")
    change("ui.settings + ' · ' + settings.length",
           "ui.settings + ' · ' + settings.length, ui.shortcuts + ' · ' + bindings.length")
    change("const list = !feature", "const shortcuts = id === 'shortcuts';\n    const list = !shortcuts && !feature")
    change("link('manifest',", """link('shortcuts', ui.shortcuts + ' (' + bindings.length + ')', shortcuts ? 'active' : '') +
        link('manifest',""")
    change("let html;", """function binding(b, back) {
        const name = item(b).name;
        const chord = b.primary.map(k => '<kbd>' + esc(k) + '</kbd>').join(' + ');
        const pages = back ? features.filter(f => f.shortcuts?.includes(b.id)).map(f => link(f.id, item(f).name)).join('') : '';
        return '<section class="row"><strong>' + esc(name) + '</strong><div class="keys">' + chord +
            '</div><p>' + esc(item(b).description) + '</p>' + pages + '</section>';
    }
    let html;""")
    change("if (f.building) html += heading(ui.building) + esc(ui.buildings[f.building]);",
           "if (f.shortcuts) html += heading(ui.shortcuts) + f.shortcuts.map(k => binding(bindings.find(b => b.id === k), false)).join('');")
    change("} else if (list) {", """} else if (shortcuts) {
        html = heading(ui.reference) + '<h3>' + esc(ui.shortcuts) + '</h3>' +
            bindings.map(b => binding(b, true)).join('') + raw(bindings);
    } else if (list) {""")
    change("    if (settings.some", """    document.querySelector('nav .active')?.scrollIntoView({block:'nearest'});
    if (settings.some""")
    payload = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", r"\u003c")
    change("__BDT_DATA__", payload)
    path.write_text(html, encoding="utf-8")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=Path)
    parser.add_argument("--preview", action="store_true")
    args = parser.parse_args()
    archive = args.archive.resolve()
    if archive.name != f"{MOD}-{VERSION}-wiki.zip":
        raise ValueError("Check the selected export")
    report, data = check(archive)
    log = archive.with_suffix(".log.txt")
    lines = log.read_text(encoding="utf-8-sig").strip()
    if not lines.endswith("Warnings:") or "untranslated composed strings\t0" not in lines:
        raise ValueError("Check export warnings and composed strings")
    dest = OUT / "verified"
    dest.mkdir(exist_ok=True)
    for source in (archive, log):
        target = dest / source.name
        if source != target:
            shutil.copyfile(source, target)
        if sha(source) != sha(target):
            raise ValueError("Handoff file differs from source")
    dump(dest / "verified.json", report)
    print(json.dumps(report, ensure_ascii=False))
    if args.preview:
        preview(data, dest / "BDT-wiki-preview.html")


if __name__ == "__main__":
    main()
